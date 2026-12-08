using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MaleSide.Editor
{
    public static partial class PrototypeBuilder
    {
        static readonly Color ShellColor = new(.028f, .055f, .067f, .97f);
        static readonly Color Card = new(.065f, .115f, .133f, 1);
        static readonly Color Border = new(.16f, .28f, .30f, 1);
        static readonly Color TypeColor = new(.92f, .97f, .97f, 1);
        static readonly Color Muted = new(.64f, .79f, .81f, 1);
        static readonly Color Accent = new(.44f, .91f, .76f, 1);
        static readonly Color Warning = new(1, .63f, .39f, 1);
        static TMP_FontAsset font;

        static TMP_FontAsset FontAsset()
        {
            if (font) return font;
            const string path = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (!font) throw new System.InvalidOperationException("Import TextMesh Pro Essential Resources before building.");
            return font;
        }

        static void BuildCanvas(SecurityCamera[] cams, RenderTexture texture, PhaseThreat enemy)
        {
            var eventSystem = Group("EventSystem").AddComponent<EventSystem>();
            var input = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
            input.AssignDefaultActions();
            var canvas = Group("Game Canvas").AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = .25f;
            canvas.gameObject.AddComponent<GraphicRaycaster>();
            var ui = canvas.gameObject.AddComponent<ShiftCanvas>();
            var root = canvas.GetComponent<RectTransform>();
            var audioSettings = canvas.gameObject.AddComponent<AudioSettingsCanvas>();

            var hud = Fill(root, "Office HUD");
            var header = Plate(hud, "Clock Panel", 29, -27, 244, 76, ShellColor, Vector2.up);
            Label(header, "Location", "FLOOR 10   /   SECURITY", 16, 15, 215, 20, 15, Accent);
            var clock = Label(header, "Clock", "09:00", 16, 36, 215, 32, 27);
            var power = Plate(hud, "Power Panel", -29, -27, 195, 56, ShellColor, Vector2.one, Vector2.one);
            var battery = Label(power, "Battery", "Battery 100%", 14, 11, 167, 34, 20, Accent);
            var hint = Plate(hud, "Controls Hint", 0, 24, 570, 43, ShellColor, new Vector2(.5f, 0), new Vector2(.5f, 0));
            var officeHint = Label(hint, "Controls", "E  CCTV     F  FLASHLIGHT     Q  HIDE     ESC  PAUSE", 10, 5,
                550, 33, 16, Muted, TextAlignmentOptions.Center);

            var briefing = Overlay(root, "Side Select", .75f);
            var brief = Center(briefing, "Side Select Panel", 735, 440);
            Label(brief, "Location", "FLOOR 10   /   SECURITY", 36, 32, 640, 24, 18, Accent);
            Label(brief, "Title", "Male Side", 36, 59, 640, 83, 68);
            Persistent(Command(brief, "AUDIO SETTINGS", 545, 31, 153, 43), audioSettings.Open);
            Label(brief, "Objective", "Keep your office clear until 16:00.", 37, 147, 660, 34, 27, Muted);
            Label(brief, "Instructions", "Front door: hide under the desk.  /  Side door: lock the active duct.\nCAM 09: shock the intruder before its final phase.",
                37, 196, 660, 70, 21, Muted);
            Label(brief, "Select Side", "SELECT A SIDE", 37, 289, 660, 28, 18, Accent);
            var sides = new Button[ShiftTuning.FinalSide];
            for (int i = 0; i < sides.Length; i++)
            {
                sides[i] = Command(brief, $"Side {i + 1}", 36 + i * 95, 329, 85, 58);
                UnityEventTools.AddIntPersistentListener(sides[i].onClick, shift.StartSide, i + 1);
            }

            var phone = Overlay(root, "Phone CCTV", .66f);
            var device = Center(phone, "Phone Frame", 1170, 690);
            Label(device, "Title", "CCTV", 24, 18, 155, 41, 32, Accent);
            var cameraName = Label(device, "Feed Name", "CAM 01    /    FLOOR 9", 193, 22, 645, 35, 24);
            Persistent(Command(device, "CLOSE", 1042, 19, 103, 39), office.TogglePhone);
            var screen = Plate(device, "Feed Border", 24, -74, 798, 453, Border, Vector2.up);
            var raw = Rect(screen, "Live Feed", 3, -3, 792, 447, Vector2.up).gameObject.AddComponent<RawImage>();
            raw.texture = texture;
            raw.raycastTarget = false;
            var cameraList = Plate(device, "Camera List", 838, -74, 307, 453, Card, Vector2.up);
            Label(cameraList, "Floor 09", "FLOOR 09", 18, 15, 271, 28, 19, Accent);
            Label(cameraList, "Floor 10", "FLOOR 10", 18, 191, 271, 28, 19, Accent);
            for (int i = 0; i < cams.Length; i++)
            {
                int row = i % 6, y = 51 + row / 3 * 51;
                if (i >= 6)
                {
                    row = i - 6;
                    y = 228 + row / 3 * 51;
                }
                var button = Command(cameraList, $"{cams[i].Number:00}", 18 + row % 3 * 92, y, 84, 43);
                UnityEventTools.AddIntPersistentListener(button.onClick, ui.SelectCamera, i);
            }

            var ventBar = Plate(device, "Vent Controls", 24, -544, 548, 121, Card, Vector2.up);
            Label(ventBar, "Vent Heading", "VENT ROUTES", 17, 11, 500, 26, 18, Accent);
            var a = Command(ventBar, "LOCK DUCT A", 17, 55, 245, 49);
            var b = Command(ventBar, "LOCK DUCT B", 281, 55, 250, 49);
            UnityEventTools.AddIntPersistentListener(a.onClick, locks.Select, 0);
            UnityEventTools.AddIntPersistentListener(b.onClick, locks.Select, 1);
            var shockBox = Plate(device, "CAM 09 Shock", 591, -544, 554, 121, Card, Vector2.up);
            var phase = Label(shockBox, "Phase", "Presence phase 0 / 4", 17, 11, 515, 28, 21, Warning);
            var shock = Command(shockBox, "SHOCK CAM 09", 17, 55, 520, 49, true);
            Persistent(shock, ui.Shock);

            var pause = Overlay(root, "Pause Menu", .77f);
            var paused = Center(pause, "Pause Panel", 504, 391);
            Label(paused, "Title", "Paused", 27, 20, 450, 63, 49);
            Persistent(Command(paused, "Resume shift", 27, 104, 450, 55), shift.TogglePause);
            Persistent(Command(paused, "Restart shift", 27, 171, 450, 55), shift.Restart);
            Persistent(Command(paused, "Audio settings", 27, 238, 450, 55), audioSettings.Open);
            Persistent(Command(paused, "Side select", 27, 305, 450, 55), shift.Briefing);

            var outcome = Overlay(root, "Shift Result", .80f);
            var end = Center(outcome, "Result Panel", 615, 309);
            var result = Label(end, "Title", "Shift complete", 28, 25, 560, 67, 47);
            var reason = Label(end, "Result Detail", "Side 2 is unlocked.", 29, 104, 555, 50, 24, Muted);
            Persistent(Command(end, "Play again", 28, 190, 268, 58), shift.Restart);
            Persistent(Command(end, "Side select", 314, 190, 273, 58), shift.Briefing);

            var pursuit = Fill(root, "Pursuit Alert");
            var alert = Plate(pursuit, "Alert", 0, -33, 468, 60, ShellColor, new Vector2(.5f, 1), new Vector2(.5f, 1));
            Label(alert, "Warning", "CAM 09  /  CONTAINMENT LOST", 10, 8, 448, 44, 22, Warning, TextAlignmentOptions.Center);

            BuildAudioSettings(root, audioSettings);
            Write(office, ("audioSettings", audioSettings));

            Write(ui, ("shift", shift), ("office", office), ("vents", locks), ("phaseEnemy", enemy), ("cameras", cams),
                ("briefing", briefing.gameObject), ("hud", hud.gameObject), ("phone", phone.gameObject),
                ("pause", pause.gameObject), ("outcome", outcome.gameObject), ("pursuit", pursuit.gameObject),
                ("shockPanel", shockBox.gameObject), ("clock", clock), ("battery", battery), ("officeHint", officeHint),
                ("cameraName", cameraName), ("phase", phase), ("ventA", a.GetComponentInChildren<TMP_Text>()),
                ("ventB", b.GetComponentInChildren<TMP_Text>()), ("result", result), ("reason", reason),
                ("shock", shock), ("lockA", a), ("lockB", b), ("sides", sides));
            foreach (var panel in new[] { hud, phone, pause, outcome, pursuit }) panel.gameObject.SetActive(false);
        }

        static void BuildAudioSettings(Transform root, AudioSettingsCanvas settings)
        {
            var overlay = Overlay(root, "Audio Settings", .89f);
            var panel = Center(overlay, "Audio Settings Panel", 570, 351);
            Label(panel, "Title", "Audio settings", 32, 25, 506, 59, 44);
            Label(panel, "Music Label", "Music (BGM)", 33, 108, 390, 30, 24);
            var bgmValue = Label(panel, "Music Value", "80%", 448, 108, 88, 30, 23, Accent, TextAlignmentOptions.Right);
            var bgm = VolumeSlider(panel, "BGM Volume", 147);
            Label(panel, "Effects Label", "Sound effects (SFX)", 33, 192, 390, 30, 24);
            var sfxValue = Label(panel, "Effects Value", "90%", 448, 192, 88, 30, 23, Accent, TextAlignmentOptions.Right);
            var sfx = VolumeSlider(panel, "SFX Volume", 231);
            Persistent(Command(panel, "Back", 33, 284, 503, 43), settings.Close);
            UnityEventTools.AddPersistentListener(bgm.onValueChanged, settings.SetBgm);
            UnityEventTools.AddPersistentListener(sfx.onValueChanged, settings.SetSfx);
            Write(settings, ("audioManager", audioManager), ("panel", overlay.gameObject),
                ("bgm", bgm), ("sfx", sfx), ("bgmValue", bgmValue), ("sfxValue", sfxValue));
            overlay.gameObject.SetActive(false);
        }

        static Slider VolumeSlider(Transform parent, string name, float y)
        {
            var rect = Rect(parent, name, 33, -y, 503, 33, Vector2.up);
            var hitArea = rect.gameObject.AddComponent<Image>();
            hitArea.color = Color.clear;
            var track = Plate(rect, "Track", 8, -13, 487, 8, Border, Vector2.up);
            var fill = Fill(track, "Level Fill");
            var filled = fill.gameObject.AddComponent<Image>();
            filled.color = Accent;
            filled.raycastTarget = false;
            var handles = Fill(rect, "Handle Range");
            handles.offsetMin = new Vector2(8, 0);
            handles.offsetMax = new Vector2(-8, 0);
            var handle = Plate(handles, "Handle", 0, 0, 14, 24, TypeColor,
                new Vector2(0, .5f), new Vector2(.5f, .5f));
            var slider = rect.gameObject.AddComponent<Slider>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.minValue = 0;
            slider.maxValue = 1;
            return slider;
        }

        static void Persistent(Button button, UnityAction action) => UnityEventTools.AddPersistentListener(button.onClick, action);

        static RectTransform Rect(Transform parent, string name, float x, float y, float width, float height,
            Vector2 anchor, Vector2? pivot = null)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot ?? Vector2.up;
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        static RectTransform Fill(Transform parent, string name)
        {
            var rect = Rect(parent, name, 0, 0, 0, 0, Vector2.zero);
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        static RectTransform Overlay(Transform parent, string name, float alpha)
        {
            var rect = Fill(parent, name);
            rect.gameObject.AddComponent<Image>().color = new Color(.015f, .028f, .036f, alpha);
            return rect;
        }

        static RectTransform Plate(Transform parent, string name, float x, float y, float width, float height,
            Color color, Vector2 anchor, Vector2? pivot = null)
        {
            var rect = Rect(parent, name, x, y, width, height, anchor, pivot);
            var back = rect.gameObject.AddComponent<Image>();
            back.raycastTarget = false;
            back.color = color;
            return rect;
        }

        static RectTransform Center(Transform parent, string name, float width, float height) =>
            Plate(parent, name, 0, 0, width, height, ShellColor, Vector2.one * .5f, Vector2.one * .5f);

        static TMP_Text Label(Transform parent, string name, string content, float x, float y, float width,
            float height, float size, Color? color = null, TextAlignmentOptions alignment = TextAlignmentOptions.Left)
        {
            var label = Rect(parent, name, x, -y, width, height, Vector2.up).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = FontAsset();
            label.text = content;
            label.fontSize = size;
            label.color = color ?? TypeColor;
            label.alignment = alignment;
            label.raycastTarget = false;
            return label;
        }

        static Button Command(Transform parent, string text, float x, float y, float width, float height, bool warning = false)
        {
            var rect = Plate(parent, text, x, -y, width, height, Color.white, Vector2.up);
            var graphic = rect.GetComponent<Image>();
            graphic.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = graphic;
            var colors = button.colors;
            colors.normalColor = warning ? new Color(.31f, .16f, .11f) : Border;
            colors.highlightedColor = warning ? new Color(.50f, .22f, .12f) : new Color(.23f, .44f, .44f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = new Color(.18f, .49f, .44f);
            colors.disabledColor = new Color(.075f, .12f, .13f);
            button.colors = colors;
            var label = Label(rect, "Label", text, 4, 2, width - 8, height - 4, 19, warning ? Warning : TypeColor, TextAlignmentOptions.Center);
            label.enableAutoSizing = true;
            label.fontSizeMin = 14;
            label.fontSizeMax = 19;
            return button;
        }
    }
}
