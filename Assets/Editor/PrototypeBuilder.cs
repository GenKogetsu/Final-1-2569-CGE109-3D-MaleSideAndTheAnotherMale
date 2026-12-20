using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MaleSide;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MaleSide.Editor
{
    [AutoStaticsCleanup]
    public static partial class PrototypeBuilder
    {
        const string PrototypeMaterials = "Assets/Material/Prototype";
        const string KenneyAssets = "Assets/Modle/Character/Kenney";
        const string KenneyAnimations = KenneyAssets + "/Animations";
        const string GameplaySettings = "Assets/Settings/Gameplay";
        const string InputAssets = "Assets/Settings/Input";
        const string RenderTextures = "Assets/UI/RenderTextures";
        const string ScenePath = "Assets/Scenes/Male Side - Prototype.unity";
        static Material floor, wall, wood, metal, ink, teal, amber;
        static Transform level, routes;
        static SideDirector sideDirector;
        static OfficeControls office;
        static AudioManager audioManager;
        static AudioMixerGroup effects, music;
        static VentLocks locks;
        static Vector3 P(float x, float y, float z) => new(x, y, z);

        [MenuItem("Male Side/Build Prototype Scene")]
        public static string Build() => BuildScene(false);

        static string BuildScene(bool replaceExisting)
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before building.");
            if (!replaceExisting && File.Exists(ScenePath))
                throw new InvalidOperationException("The editable prototype scene already exists.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save existing scene changes first.");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            floor = MaterialAsset("Concrete", new Color(.20f, .25f, .28f));
            wall = MaterialAsset("Wall Paint", new Color(.54f, .60f, .62f));
            wood = MaterialAsset("Laminate", new Color(.35f, .21f, .13f));
            metal = MaterialAsset("Brushed Steel", new Color(.24f, .33f, .35f), .4f);
            ink = MaterialAsset("Graphite", new Color(.035f, .05f, .06f));
            teal = MaterialAsset("Exit Teal", new Color(.08f, .54f, .47f), 0, .28f);
            amber = MaterialAsset("Warning Amber", new Color(.92f, .43f, .13f), 0, .24f);

            level = Group("Building").transform;
            routes = Group("Enemy Navigation").transform;
            BuildFloors();

            var systems = Group("Side Systems").transform;
            sideDirector = Group("Side Director", systems).AddComponent<SideDirector>();
            var tuning = Asset<SideTuning>(GameplaySettings + "/Side Tuning.asset");
            audioManager = Group("AudioManager", systems).AddComponent<AudioManager>();
            SetupMixer();
            BuildSoundscape();
            office = BuildOfficeControls(systems);
            locks = Group("Vent Locks", systems).AddComponent<VentLocks>();
            Write(locks, ("sideDirector", sideDirector), ("office", office), ("audioManager", audioManager),
                ("lockDuration", 2f),
                ("latch", Sound("Duct latch", level, P(10.8f, 5, -4), "Duct Latch.wav", .70f)));

            var texture = AssetDatabase.LoadAssetAtPath<RenderTexture>(RenderTextures + "/CCTV Feed.renderTexture");
            if (!texture)
            {
                texture = new RenderTexture(960, 540, 24) { name = "CCTV Feed", antiAliasing = 1 };
                AssetDatabase.CreateAsset(texture, RenderTextures + "/CCTV Feed.renderTexture");
            }
            var cameras = BuildCameras(texture);
            var threats = BuildEnemies();
            Write(sideDirector, ("tuning", tuning), ("office", office), ("vents", locks), ("threats", threats),
                ("audioManager", audioManager));
            BuildCanvas(cameras, texture, (PhaseThreat)threats[3]);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Could not save prototype scene.");
            var buildScenes = EditorBuildSettings.scenes.ToList();
            if (!buildScenes.Any(entry => entry.path == ScenePath))
            {
                buildScenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = buildScenes.ToArray();
            }
            AssetDatabase.SaveAssets();
            return ScenePath;
        }

        static OfficeControls BuildOfficeControls(Transform systems)
        {
            var rig = Group("Fixed First Person", systems).transform;
            var seated = Mark("Seated", rig, P(7, 5.56f, -5.18f));
            var hidden = Mark("Under Desk", rig, P(7, 4.41f, -4.50f));
            var camera = Mark("Main Camera", rig, seated.position).gameObject;
            camera.tag = "MainCamera";
            camera.AddComponent<Camera>().fieldOfView = 65;
            camera.AddComponent<AudioListener>();
            var torch = Group("Phone Flashlight", camera.transform).AddComponent<Light>();
            torch.type = LightType.Spot;
            torch.spotAngle = 66;
            torch.range = 14;
            torch.intensity = 6;
            torch.color = new Color(.78f, .88f, 1);
            torch.enabled = false;
            var control = rig.gameObject.AddComponent<OfficeControls>();
            var bindings = CreateBindings();
            Write(control, ("sideDirector", sideDirector), ("eye", camera.transform), ("seated", seated), ("underDesk", hidden),
                ("flashlight", torch), ("look", bindings[0]), ("phone", bindings[1]), ("hide", bindings[2]),
                ("torch", bindings[3]), ("pause", bindings[4]));
            return control;
        }

        static InputActionReference[] CreateBindings()
        {
            const string path = InputAssets + "/Office Controls.inputactions";
            var asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(path);
            if (!asset)
            {
                var transient = ScriptableObject.CreateInstance<InputActionAsset>();
                transient.name = "Office Controls";
                var map = new InputActionMap("Office");
                transient.AddActionMap(map);
                map.AddAction("Look", InputActionType.Value, "<Mouse>/delta", expectedControlLayout: "Vector2");
                map.AddAction("Phone", InputActionType.Button, "<Keyboard>/e").AddBinding("<Mouse>/rightButton");
                map.AddAction("Hide", InputActionType.Button, "<Keyboard>/q").AddBinding("<Mouse>/forwardButton");
                map.AddAction("Flashlight", InputActionType.Button, "<Keyboard>/f").AddBinding("<Mouse>/leftButton");
                map.AddAction("Pause", InputActionType.Button, "<Keyboard>/escape");
                File.WriteAllText(path, transient.ToJson());
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(path);
                Object.DestroyImmediate(transient);
            }

            return new[] { "Look", "Phone", "Hide", "Flashlight", "Pause" }.Select(name =>
            {
                string referencePath = InputAssets + "/Input " + name + ".asset";
                var reference = AssetDatabase.LoadAssetAtPath<InputActionReference>(referencePath);
                if (reference) return reference;
                reference = InputActionReference.Create(asset.FindAction(name, true));
                AssetDatabase.CreateAsset(reference, referencePath);
                return reference;
            }).ToArray();
        }

        static SecurityCamera[] BuildCameras(RenderTexture texture)
        {
            var parent = Group("CCTV Cameras", level).transform;
            return new[]
            {
                Cam(1, 9, P(1.8f, 2.65f, -1.7f), P(-.6f, .8f, .8f)),
                Cam(2, 9, P(6.9f, 2.65f, -3.8f), P(6.5f, .8f, 3)),
                Cam(3, 9, P(10.6f, 2.65f, 3.9f), P(-1, .9f, 6.5f)),
                Cam(4, 9, P(-10.4f, 2.65f, -6.8f), P(-9, 1.2f, -.8f)),
                Cam(5, 9, P(-5.7f, 2.65f, 7.8f), P(-2.4f, .9f, 3)),
                Cam(6, 9, P(3.4f, 2.65f, -8.5f), P(1, .9f, -4)),
                Cam(7, 10, P(-10.45f, 6.65f, 5.7f), P(-9, 4.6f, 2.5f)),
                Cam(8, 10, P(-5.6f, 6.65f, 7.8f), P(-1.5f, 5, 4)),
                Cam(9, 10, P(1.55f, 6.75f, 9.45f), P(1.28f, 4.76f, 5.72f)),
                Cam(10, 10, P(-2.7f, 6.65f, 2.6f), P(1.8f, 4.8f, 2.6f)),
                Cam(11, 10, P(10.55f, 6.65f, 1.65f), P(6.4f, 5, -.7f)),
                Cam(12, 10, P(11.55f, 6.65f, -2.1f), P(11.35f, 4.5f, -5)),
                Cam(13, 10, P(2.2f, 6.65f, -6.6f), P(.6f, 5, -3)),
                Cam(14, 10, P(10.5f, 6.65f, -6.6f), P(7, 4.8f, -4.6f))
            };

            SecurityCamera Cam(int index, int floorNumber, Vector3 location, Vector3 target)
            {
                var rig = Mark($"CAM {index:00}  /  Floor {floorNumber}", parent, location);
                rig.rotation = Quaternion.LookRotation(target - location);
                var camera = Group("Feed", rig).AddComponent<Camera>();
                camera.enabled = false;
                camera.fieldOfView = index == 7 ? 72 : 62;
                camera.nearClipPlane = .08f;
                camera.farClipPlane = 40;
                camera.targetTexture = texture;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(.02f, .05f, .07f);
                var security = rig.gameObject.AddComponent<SecurityCamera>();
                Write(security, ("number", index), ("floor", floorNumber), ("feed", camera),
                    ("sweep", index == 9 ? 12f : 20f), ("sweepSeconds", 8f + index * .37f));
                return security;
            }
        }

        static void SetupMixer()
        {
            const string source = "Assets/Resources/KogetsuLibrary-main/Runtime/Systems/Audio/BasicAudioMixer.mixer";
            const string destination = "Assets/Audio/Side Mixer.mixer";
            if (!File.Exists(destination)) AssetDatabase.CopyAsset(source, destination);
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(destination);
            effects = mixer.FindMatchingGroups("SFX").First(group => group.name == "SFX");
            music = mixer.FindMatchingGroups("BMG").First(group => group.name == "BMG");
        }

        static void BuildSoundscape()
        {
            var ambience = Group("Office Soundscape", level).transform;
            var origin = P(7, 6, -5);
            var menu = Sound("Menu Score", ambience, origin, "Menu Score.wav", .85f, spatialBlend: 0, bgm: true);
            var officeLoop = Sound("Office Drone", ambience, origin, "Office Drone.wav", .46f, spatialBlend: 0, bgm: true);
            var sting = Sound("Game Over Sting", ambience, origin, "Loss Sting.wav", .68f, spatialBlend: 0);
            Write(audioManager, ("bgmGroup", music), ("sfxGroup", effects), ("menuMusic", menu),
                ("officeAmbience", officeLoop), ("lossSting", sting), ("menuConfirm", Clip("Menu Confirm.wav")),
                ("sideComplete", Clip("Side Complete.wav")), ("phoneRaise", Clip("Phone Raise.wav")),
                ("phoneLower", Clip("Phone Lower.wav")), ("cameraSwitch", Clip("Camera Switch.wav")),
                ("cctvFeed", Clip("CCTV Feed.wav")), ("flashlightOn", Clip("Flashlight On.wav")),
                ("flashlightOff", Clip("Flashlight Off.wav")), ("hideUnderDesk", Clip("Hide Under Desk.wav")),
                ("leaveDesk", Clip("Leave Desk.wav")), ("batteryLow", Clip("Battery Low.wav")),
                ("batteryCritical", Clip("Battery Critical.wav")), ("phoneOffline", Clip("Phone Offline.wav")),
                ("powerDenied", Clip("Power Denied.wav")), ("ductMotor", Clip("Duct Motor.wav")));
        }

        static AudioClip Clip(string name)
        {
            string path = "Assets/Audio/Day Side/" + name;
            var audioClip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (!audioClip) throw new FileNotFoundException("Missing authored audio clip", path);
            return audioClip;
        }

        static AudioSource Sound(string name, Transform parent, Vector3 position, string clip, float volume,
            float spatialBlend = 1, bool bgm = false)
        {
            var emitter = Mark(name, parent, position).gameObject.AddComponent<AudioSource>();
            emitter.playOnAwake = false;
            emitter.outputAudioMixerGroup = bgm ? music : effects;
            emitter.clip = Clip(clip);
            emitter.loop = bgm;
            emitter.spatialBlend = spatialBlend;
            emitter.rolloffMode = AudioRolloffMode.Linear;
            emitter.minDistance = 4;
            emitter.maxDistance = 19;
            emitter.dopplerLevel = 0;
            emitter.volume = volume;
            return emitter;
        }

        static GameObject Group(string name, Transform parent = null)
        {
            var obj = new GameObject(name);
            if (parent) obj.transform.SetParent(parent, false);
            return obj;
        }

        static Transform Mark(string name, Transform parent, Vector3 position)
        {
            var mark = Group(name, parent).transform;
            mark.position = position;
            return mark;
        }

        static T Asset<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static Material MaterialAsset(string name, Color color, float smooth = .15f, float emissive = 0)
        {
            string path = PrototypeMaterials + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
            material.SetFloat("_Smoothness", smooth);
            if (emissive > 0)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * emissive);
            }
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static void Write(Object target, params (string name, object value)[] fields)
        {
            var serialized = new SerializedObject(target);
            foreach (var (name, value) in fields)
            {
                var prop = serialized.FindProperty(name) ?? throw new ArgumentException($"{target.name}: missing field {name}");
                switch (value)
                {
                    case Object obj: prop.objectReferenceValue = obj; break;
                    case int i: prop.intValue = i; break;
                    case float f: prop.floatValue = f; break;
                    case string s: prop.stringValue = s; break;
                    case Object[] array:
                        prop.arraySize = array.Length;
                        for (int i = 0; i < array.Length; i++)
                            prop.GetArrayElementAtIndex(i).objectReferenceValue = array[i];
                        break;
                    default: throw new ArgumentException($"Unsupported value for {name}.");
                }
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
