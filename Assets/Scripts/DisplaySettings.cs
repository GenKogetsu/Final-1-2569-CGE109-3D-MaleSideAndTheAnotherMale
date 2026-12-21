using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace MaleSide
{
    public sealed class DisplaySettings : MonoBehaviour
    {
        const string Key = "MaleSide.Display.";
        static readonly int[] Limits = { -1, 30, 45, 60, 75, 90, 120, 144, 165, 180, 240, 360 };
        static readonly FullScreenMode[] Modes = { FullScreenMode.ExclusiveFullScreen, FullScreenMode.Windowed, FullScreenMode.FullScreenWindow };
        static readonly string[] ModeNames = { "FULLSCREEN", "WINDOWED", "BORDERLESS" };
        static readonly string[] Levels = { "NATIVE AA", "QUALITY", "BALANCED", "PERFORMANCE", "ULTRA PERFORMANCE" };
        readonly List<string> ids = new() { "unity.auto" };
        readonly List<string> names = new() { "OFF" };
        readonly Button[] rows = new Button[6];
        readonly TMP_Text[] values = new TMP_Text[6];
        Vector2Int[] sizes;
        RectTransform main, root;
        float fit;
        TMP_FontAsset font;
        int mode, size, limit, method, level;
        bool sync;
        UniversalRenderPipelineAsset asset;
        UniversalRenderPipeline pipeline;

        public void Init(Button back)
        {
            main = (RectTransform)back.transform.parent;
            root = (RectTransform)main.parent;
            font = back.GetComponentInChildren<TMP_Text>(true).font;
            // The original controls are anchored to the left edge of the settings panel.
            var page = new GameObject("Display Settings", typeof(RectTransform)).GetComponent<RectTransform>();
            page.SetParent(main, false);
            page.sizeDelta = main.sizeDelta;
            page.anchorMin = page.anchorMax = page.pivot = new Vector2(1, .5f);
            main.sizeDelta += Vector2.right * page.sizeDelta.x;
            var rule = (RectTransform)main.Find("Rule");
            rule.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, main.rect.width);
            var header = Instantiate(main.Find("Camera Header").GetComponent<TMP_Text>(), page, false);
            header.name = "Display Header";
            header.text = "DISPLAY";
            Layout();
            string[] labels = { "DISPLAY MODE", "RESOLUTION", "V-SYNC", "FPS LIMIT", "UPSCALER", "QUALITY" };
            for (int i = 0; i < rows.Length; i++)
            {
                int index = i;
                float y = 180 - i * 75;
                TextAt(page, labels[i], -155, y, 195, 18).alignment = TextAlignmentOptions.Left;
                rows[i] = MakeButton(page, ">", 228, y, 46, 44);
                var prev = MakeButton(page, "<", -38, y, 46, 44);
                values[i] = TextAt(page, "", 95, y, 210, 17);
                values[i].color = new Color32(226,143,130,255);
                rows[i].onClick.AddListener(() => Change(index, 1));
                prev.onClick.AddListener(() => Change(index, -1));
                previous[i] = prev;
            }
            var apply = Instantiate(back, page, false);
            apply.name = "Apply Display";
            apply.GetComponentInChildren<TMP_Text>(true).text = "APPLY DISPLAY";
            apply.onClick = new Button.ButtonClickedEvent();
            apply.onClick.AddListener(() => Apply(true));
        }

        void Layout()
        {
            float scale = Mathf.Min(1, root.rect.width / 1220f, root.rect.height / 720f);
            if (scale <= 0 || Mathf.Approximately(fit, scale)) return;
            fit = scale;
            main.localScale = Vector3.one * fit;
        }

        readonly Button[] previous = new Button[6];

        TMP_Text TextAt(RectTransform parent, string text, float x, float y, float width, float points)
        {
            var t = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            t.rectTransform.SetParent(parent, false);
            t.rectTransform.anchoredPosition = new Vector2(x,y);
            t.rectTransform.sizeDelta = new Vector2(width, 42);
            t.font = font;
            t.text = text;
            t.color = new Color32(236,230,218,255);
            t.fontSize = t.fontSizeMax = points;
            t.fontSizeMin = 12;
            t.enableAutoSizing = true;
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false;
            return t;
        }

        Button MakeButton(RectTransform parent, string title, float x, float y, float width, float height)
        {
            var r = new GameObject(title, typeof(RectTransform), typeof(Image), typeof(Button)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.sizeDelta = new Vector2(width,height);
            r.anchoredPosition = new Vector2(x,y);
            var b = r.GetComponent<Button>();
            b.targetGraphic = r.GetComponent<Image>();
            var colors = b.colors;
            colors.normalColor = new Color(.42f,.105f,.13f);
            colors.highlightedColor = colors.selectedColor = new Color(.78f,.18f,.12f);
            colors.pressedColor = new Color(.58f,.12f,.14f);
            colors.disabledColor = new Color(.15f,.09f,.1f);
            b.colors = colors;
            TextAt(r,title,0,0,width-6,20);
            return b;
        }

        void Start()
        {
            Read();
            Apply(false);
        }

        // URP creates its runtime upscalers when the first camera starts rendering.
        void Update()
        {
            Layout();
            var current = RenderPipelineManager.currentPipeline as UniversalRenderPipeline;
            if (current == null || pipeline == current) return;
            ids.RemoveRange(1, ids.Count - 1);
            names.RemoveRange(1, names.Count - 1);
            asset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            pipeline = current;
            if (asset != null && pipeline != null)
            {
                AddSupported("nvidia.dlss4", "DLSS");
                for (int i = 4; i >= 1; --i)
                    if (AddSupported("amd.fsr" + i, "FSR " + i)) break;
            }
            Read();
            if (PlayerPrefs.HasKey(Key+"Mode")) ApplyUpscaler();
        }

        bool Supported(string id)
        {
            if (pipeline == null || !asset || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return false;
            if (!pipeline.availableUpscalerIds.Contains(id) || !UpscalerRegistry.s_RegisteredUpscalers.TryGetValue(id, out var entry)) return false;
            if (entry.OptionsType != null && !asset.GetUpscalerOptions(id)) return false;
            if (id == "unity.auto") return true;
            if (id == "nvidia.dlss4")
            {
#if ENABLE_NVIDIA
                if (SystemInfo.graphicsDeviceVendorID != 0x10de || !UnityEngine.NVIDIA.NVUnityPlugin.IsLoaded()) return false;
                // Query the active device and driver for this graphics API, not just the GPU model.
                var device = UnityEngine.NVIDIA.GraphicsDevice.CreateGraphicsDevice();
                return device != null && device.IsFeatureAvailable(UnityEngine.NVIDIA.GraphicsDeviceFeature.DLSS);
#else
                return false;
#endif
            }
            return ((IUpscaler)System.Activator.CreateInstance(entry.UpscalerType)).isSupportedOnDevice;
        }

        bool AddSupported(string id, string title)
        {
            if (!Supported(id)) return false;
            ids.Add(id);
            names.Add(title);
            return true;
        }

        void Read()
        {
            var desktop = Screen.currentResolution;
            var native = new Vector2Int(desktop.width, desktop.height);
            sizes = Screen.resolutions.Select(r => new Vector2Int(r.width,r.height)).Append(native)
                .Distinct().OrderBy(r => r.x).ThenBy(r => r.y).ToArray();
            mode = Mathf.Clamp(PlayerPrefs.GetInt(Key+"Mode", System.Array.IndexOf(Modes, Screen.fullScreenMode)),0,2);
            var saved = new Vector2Int(PlayerPrefs.GetInt(Key+"Width",native.x),PlayerPrefs.GetInt(Key+"Height",native.y));
            size = System.Array.IndexOf(sizes,saved);
            if (size < 0) size = System.Array.IndexOf(sizes,native);
            sync = PlayerPrefs.GetInt(Key+"Sync",QualitySettings.vSyncCount) > 0;
            limit = Mathf.Max(0,System.Array.IndexOf(Limits,PlayerPrefs.GetInt(Key+"Limit",-1)));
            string wanted = PlayerPrefs.GetString(Key+"Upscaler","unity.auto");
            method = ids.IndexOf(wanted);
            if (method < 0) method = wanted.StartsWith("amd.") ? Mathf.Max(0,ids.FindIndex(id => id.StartsWith("amd."))) : 0;
            level = Mathf.Clamp(PlayerPrefs.GetInt(Key+"Level",1), MinLevel,4);
            Refresh();
        }

        int MinLevel => ids[method] == "amd.fsr2" ? 1 : 0;
        static int Cycle(int i, int d, int count) => (i+d+count)%count;
        void Change(int row, int d)
        {
            switch (row)
            {
                case 0: mode = Cycle(mode,d,3); break;
                case 1: size = Cycle(size,d,sizes.Length); break;
                case 2: sync = !sync; break;
                case 3: limit = Cycle(limit,d,Limits.Length); break;
                case 4: method = Cycle(method,d,ids.Count); level = Mathf.Max(level,MinLevel); break;
                case 5: level = MinLevel + Cycle(level-MinLevel,d,5-MinLevel); break;
            }
            Refresh();
        }

        void Refresh()
        {
            values[0].text = ModeNames[mode];
            values[1].text = $"{sizes[size].x} x {sizes[size].y}";
            values[2].text = sync ? "ON" : "OFF";
            values[3].text = sync ? "V-SYNC" : limit == 0 ? "UNLIMITED" : Limits[limit].ToString();
            values[4].text = names[method];
#if ENABLE_NVIDIA
            if (ids[method] == "nvidia.dlss4")
            {
                var preset = ChoosePreset(DlssLevels[level]);
                values[4].text = preset switch
                {
                    UnityEngine.NVIDIA.DLSSPreset.Preset_M or UnityEngine.NVIDIA.DLSSPreset.Preset_L => "DLSS 4.5",
                    UnityEngine.NVIDIA.DLSSPreset.Preset_K => "DLSS 4",
                    _ => "DLSS"
                };
            }
#endif
            values[5].text = method == 0 ? "-" : level != 0 ? Levels[level] :
                ids[method].StartsWith("nvidia") ? "DLAA" : ids[method]=="amd.fsr1" ? "NATIVE" : Levels[0];
            rows[3].interactable = previous[3].interactable = !sync;
            rows[4].interactable = previous[4].interactable = ids.Count > 1;
            rows[5].interactable = previous[5].interactable = method != 0;
        }

        void Apply(bool save)
        {
            var resolution = sizes[size];
            if (!save && !PlayerPrefs.HasKey(Key+"Mode")) return;
            ApplyUpscaler();
            if (save)
            {
                PlayerPrefs.SetInt(Key+"Mode",mode);
                PlayerPrefs.SetInt(Key+"Width",resolution.x);
                PlayerPrefs.SetInt(Key+"Height",resolution.y);
                PlayerPrefs.SetInt(Key+"Sync",sync ? 1 : 0);
                PlayerPrefs.SetInt(Key+"Limit",Limits[limit]);
                PlayerPrefs.SetString(Key+"Upscaler",ids[method]);
                PlayerPrefs.SetInt(Key+"Level",level);
                PlayerPrefs.Save();
            }
#if !UNITY_EDITOR
            if (Screen.width != resolution.x || Screen.height != resolution.y || Screen.fullScreenMode != Modes[mode])
                Screen.SetResolution(resolution.x,resolution.y,Modes[mode]);
#endif
            QualitySettings.vSyncCount = sync ? 1 : 0;
            Application.targetFrameRate = sync ? -1 : Limits[limit];
        }

        void ApplyUpscaler()
        {
            if (pipeline == null || !asset || pipeline != RenderPipelineManager.currentPipeline) return;
            string id = ids[method];
            // URP has one active upscaler. Replace it atomically and persist only the accepted ID.
            if (!Supported(id) || !pipeline.SetUpscaler(id))
            {
                method = 0;
                id = ids[0];
                pipeline.SetUpscaler(id);
                Refresh();
            }
            var options = asset.GetUpscalerOptions(id);
#if ENABLE_NVIDIA
            if (options is DLSSOptions dlss) SetDlssQuality(dlss, level);
#endif
#if ENABLE_AMD
            if (options is FSR4Options f4) f4.fsr4QualityMode = System.Enum.Parse<UnityEngine.AMD.FSR4Quality>(FsrLevels[level]);
            if (options is FSR3Options f3) f3.fsr3QualityMode = System.Enum.Parse<UnityEngine.AMD.FSR3Quality>(FsrLevels[level]);
            if (options is FSR2Options f2) f2.fsr2QualityMode = System.Enum.Parse<UnityEngine.AMD.FSR2Quality>(FsrLevels[level]);
#endif
            asset.renderScale = id=="amd.fsr1" ? new float[]{1,.667f,.588f,.5f,.333f}[level] : 1;
        }

        static readonly string[] FsrLevels = { "NativeAA","Quality","Balanced","Performance","UltraPerformance" };
#if ENABLE_NVIDIA
        static readonly UnityEngine.NVIDIA.DLSSQuality[] DlssLevels = {
            UnityEngine.NVIDIA.DLSSQuality.DLAA, UnityEngine.NVIDIA.DLSSQuality.MaximumQuality,
            UnityEngine.NVIDIA.DLSSQuality.Balanced, UnityEngine.NVIDIA.DLSSQuality.MaximumPerformance,
            UnityEngine.NVIDIA.DLSSQuality.UltraPerformance };

        static UnityEngine.NVIDIA.DLSSPreset ChoosePreset(UnityEngine.NVIDIA.DLSSQuality quality)
        {
            uint mask = UnityEngine.NVIDIA.GraphicsDevice.GetAvailableDLSSPresetsForQuality(quality);
            var preferred = quality == UnityEngine.NVIDIA.DLSSQuality.UltraPerformance
                ? UnityEngine.NVIDIA.DLSSPreset.Preset_L : UnityEngine.NVIDIA.DLSSPreset.Preset_M;
            if ((mask & (uint)preferred) != 0) return preferred;
            if ((mask & (uint)UnityEngine.NVIDIA.DLSSPreset.Preset_K) != 0)
                return UnityEngine.NVIDIA.DLSSPreset.Preset_K;
            return UnityEngine.NVIDIA.DLSSPreset.Preset_Default;
        }

        static void SetDlssQuality(DLSSOptions options, int index)
        {
            options.dlssQualityMode = DlssLevels[index];
            var preset = ChoosePreset(options.dlssQualityMode);
            switch (index)
            {
                case 0: options.dlssRenderPresetDLAA = preset; break;
                case 1: options.dlssRenderPresetQuality = preset; break;
                case 2: options.dlssRenderPresetBalanced = preset; break;
                case 3: options.dlssRenderPresetPerformance = preset; break;
                case 4: options.dlssRenderPresetUltraPerformance = preset; break;
            }
        }
#endif
        public void RevertPending()
        {
            if (sizes != null) Read();
        }
    }
}
