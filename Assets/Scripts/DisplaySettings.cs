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
        int[] limits;
        static readonly FullScreenMode[] Modes = { FullScreenMode.ExclusiveFullScreen, FullScreenMode.Windowed, FullScreenMode.FullScreenWindow };
        static readonly string[] ModeNames = { "FULLSCREEN", "WINDOWED", "BORDERLESS" };
        static readonly string[] Levels = { "NATIVE AA", "QUALITY", "BALANCED", "PERFORMANCE", "ULTRA PERFORMANCE" };
        readonly List<string> ids = new() { "unity.auto" };
        readonly List<string> names = new() { "OFF" };
        [SerializeField] Button[] rows = new Button[4];
        [SerializeField] TMP_Text[] values = new TMP_Text[4];
        Vector2Int[] sizes;
        [SerializeField] RectTransform main;
        [UnityEngine.Serialization.FormerlySerializedAs("apply"), SerializeField] Button applySetting;
        RectTransform root;
        [SerializeField] SettingsDropdown resolutionDropdown;
        [SerializeField] SettingsDropdown fpsDropdown;
        [SerializeField] GameObject backConfirmation;
        [SerializeField] Button saveAndBack, discardAndBack, cancelBack;
        bool pending;
        internal bool HasPendingChanges => pending || (HasOtherPendingChanges?.Invoke() ?? false);
        internal System.Func<bool> HasOtherPendingChanges;
        internal System.Action ApplyOtherSettings, RevertOtherSettings;
        [SerializeField] Button[] previous = new Button[4];
        Vector3 originalScale;
        float fit;
        int mode, size, limit, method, level;
        bool sync;
        UniversalRenderPipelineAsset asset;
        UniversalRenderPipeline pipeline;

        internal void Initialize()
        {
                        var resolutions = resolutionDropdown.Initialize(index => { size = index; pending = true; });
            var frameRates = fpsDropdown.Initialize(index => { limit = index; pending = true; });
            sizes = resolutions.Select(ParseResolution).ToArray();
            limits = frameRates.Select(text => int.TryParse(text, out int fps) && fps > 0 ? fps : -1).ToArray();
            root = (RectTransform)main.parent;
            originalScale = main.localScale;
            for (int i = 0; i < rows.Length; i++)
            {
                int index = i;
                rows[i].onClick.AddListener(() => Change(index, 1));
                previous[i].onClick.AddListener(() => Change(index, -1));
            }
            saveAndBack.onClick.AddListener(() => { ApplySetting(true); ApplyOtherSettings?.Invoke(); backConfirmation.SetActive(false); CloseRequested?.Invoke(); });
            discardAndBack.onClick.AddListener(() => { RevertPending(); RevertOtherSettings?.Invoke(); backConfirmation.SetActive(false); CloseRequested?.Invoke(); });
            cancelBack.onClick.AddListener(() => backConfirmation.SetActive(false));
            backConfirmation.SetActive(false);
            applySetting.onClick.AddListener(() => { ApplySetting(true); ApplyOtherSettings?.Invoke(); });
            Read();
            ApplySetting(false);
        }

        internal System.Action CloseRequested;
        internal bool ConfirmBack()
        {
            if (resolutionDropdown.Dismiss() || fpsDropdown.Dismiss()) return true;
            if (!HasPendingChanges) return false;
            backConfirmation.SetActive(true);
            return true;
        }

        void Layout()
        {
            float scale = Mathf.Min(1, root.rect.width / (main.rect.width + 80), root.rect.height / 720f);
            if (scale <= 0 || Mathf.Approximately(fit, scale)) return;
            fit = scale;
            main.localScale = originalScale * fit;
        }

        // The canvas keeps saved graphics settings active even while this panel is hidden.
        internal void Tick()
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

        static Vector2Int ParseResolution(string text)
        {
            var parts = text.Split('x', 'X', '×');
            if (parts.Length == 2 && int.TryParse(parts[0], out int width) &&
                int.TryParse(parts[1], out int height) && width > 0 && height > 0)
                return new Vector2Int(width, height);
            return new Vector2Int(Screen.currentResolution.width, Screen.currentResolution.height);
        }

        void Read()
        {
            var desktop = Screen.currentResolution;
            var native = new Vector2Int(desktop.width, desktop.height);

            mode = Mathf.Clamp(PlayerPrefs.GetInt(Key+"Mode", System.Array.IndexOf(Modes, Screen.fullScreenMode)),0,2);
            var saved = new Vector2Int(PlayerPrefs.GetInt(Key+"Width",native.x),PlayerPrefs.GetInt(Key+"Height",native.y));
            size = System.Array.IndexOf(sizes,saved);
            if (size < 0) size = Mathf.Max(0, System.Array.IndexOf(sizes,native));
            resolutionDropdown.ShowValue(size);
            sync = PlayerPrefs.GetInt(Key+"Sync",QualitySettings.vSyncCount) > 0;
            limit = Mathf.Max(0,System.Array.IndexOf(limits,PlayerPrefs.GetInt(Key+"Limit",-1)));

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
            pending = true;
            switch (row)
            {
                case 0: mode = Cycle(mode,d,3); break;
                case 1: sync = !sync; break;
                case 2: method = Cycle(method,d,ids.Count); level = Mathf.Max(level,MinLevel); break;
                case 3: level = MinLevel + Cycle(level-MinLevel,d,5-MinLevel); break;
            }
            Refresh();
        }

        void Refresh()
        {
            values[0].text = ModeNames[mode];
            values[1].text = sync ? "ON" : "OFF";
            values[2].text = names[method];
#if ENABLE_NVIDIA
            if (ids[method] == "nvidia.dlss4")
            {
                var preset = ChoosePreset(DlssLevels[level]);
                values[2].text = preset switch
                {
                    UnityEngine.NVIDIA.DLSSPreset.Preset_M or UnityEngine.NVIDIA.DLSSPreset.Preset_L => "DLSS 4.5",
                    UnityEngine.NVIDIA.DLSSPreset.Preset_K => "DLSS 4",
                    _ => "DLSS"
                };
            }
#endif
            values[3].text = method == 0 ? "-" : level != 0 ? Levels[level] :
                ids[method].StartsWith("nvidia") ? "DLAA" : ids[method]=="amd.fsr1" ? "NATIVE" : Levels[0];
            fpsDropdown.ShowValue(limit, sync ? "V-SYNC" : null);
            rows[2].interactable = previous[2].interactable = ids.Count > 1;
            rows[3].interactable = previous[3].interactable = method != 0;
        }

        void ApplySetting(bool save)
        {
            var resolution = sizes[size];
            if (!save && !PlayerPrefs.HasKey(Key+"Mode")) return;
            ApplyUpscaler();
            if (save)
            {
                pending = false;
                PlayerPrefs.SetInt(Key+"Mode",mode);
                PlayerPrefs.SetInt(Key+"Width",resolution.x);
                PlayerPrefs.SetInt(Key+"Height",resolution.y);
                PlayerPrefs.SetInt(Key+"Sync",sync ? 1 : 0);
                PlayerPrefs.SetInt(Key+"Limit",limits[limit]);
                PlayerPrefs.SetString(Key+"Upscaler",ids[method]);
                PlayerPrefs.SetInt(Key+"Level",level);
                PlayerPrefs.Save();
            }
#if !UNITY_EDITOR
            if (Screen.width != resolution.x || Screen.height != resolution.y || Screen.fullScreenMode != Modes[mode])
                Screen.SetResolution(resolution.x,resolution.y,Modes[mode]);
#endif
            QualitySettings.vSyncCount = sync ? 1 : 0;
            Application.targetFrameRate = sync ? -1 : limits[limit];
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
            pending = false;
        }
    }
}
