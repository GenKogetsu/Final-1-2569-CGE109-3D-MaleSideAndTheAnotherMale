using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace MaleSide.Editor
{
    public static partial class PrototypeBuilder
    {
        static Threat[] BuildEnemies()
        {
            var roster = Group("Enemies", level).transform;
            var c1 = Node("CAM 01 · desks", P(1.35f, 0, 2.35f));
            var c2 = Node("CAM 02 · east corridor", P(6.1f, 0, -1.4f));
            var c3 = Node("CAM 03 · northeast", P(9.2f, 0, 6.4f));
            var c4 = Node("CAM 04 · stair entrance", P(-9, 0, -5.55f));
            var c5 = Node("CAM 05 · north hall", P(-4.1f, 0, 5.35f));
            var c6 = Node("CAM 06 · south office", P(2, 0, -6.1f));
            var c7 = Node("CAM 07 · upper landing", P(-8.75f, 4, 4.4f), .13f);
            var c8 = Node("CAM 08 · upper lobby", P(-4.85f, 4, 4.1f));
            var c10 = Node("CAM 10 · central hall", P(-.8f, 4, 3.55f));
            var c11 = Node("CAM 11 · north approach", P(6.8f, 4, 1.2f));
            var c13 = Node("CAM 13 · copy room", P(.2f, 4, -3.75f));
            var frontDoor = Node("Office front threshold", P(7, 4, -.60f), .04f);
            var frontEntry = Mark("Front Door Inside", routes, P(7, 4, -2.6f));

            Link(c1, c4, .71f, P(-5.6f, 0, 2.35f), P(-5.6f, 0, -2.15f), P(-9, 0, -2.15f));
            Link(c1, c5, .29f, P(-5.6f, 0, 2.35f), P(-5.6f, 0, 5.35f));
            Link(c2, c1, .70f, P(6.15f, 0, 3.25f), P(3.35f, 0, 3.25f), P(3.35f, 0, 4.48f),
                P(-3.5f, 0, 4.48f), P(-3.5f, 0, 2.35f));
            Link(c2, c6, .30f, P(6.15f, 0, -4.1f), P(3.5f, 0, -4.1f), P(3.05f, 0, -6.1f));
            Link(c3, c2, 1, P(8.1f, 0, 6.4f), P(7.8f, 0, 4.35f), P(4.9f, 0, 4.35f), P(4.9f, 0, 2.8f));
            Link(c5, c4, .77f, P(-6.4f, 0, 5.35f), P(-6.4f, 0, -2.15f), P(-9, 0, -2.15f));
            Link(c5, c1, .23f, P(-3.55f, 0, 4.50f), P(-3.55f, 0, 2.35f));
            Link(c6, c4, .75f, P(-5.7f, 0, -6.1f), P(-5.7f, 0, -2.15f), P(-9, 0, -2.15f));
            Link(c6, c2, .25f, P(3.5f, 0, -4.35f), P(6.15f, 0, -4.35f));
            var treads = Enumerable.Range(0, 20).Select(i => P(-9, (i + 1) * .20f, -4.8f + .41f * i)).ToArray();
            Link(c4, c7, 1, treads);
            Link(c7, c8, 1, P(-8.75f, 4, 4.45f));
            Link(c8, c10, .68f, P(-3.9f, 4, 3.7f));
            Link(c8, c13, .32f, P(-4.40f, 4, -.45f), P(-4.40f, 4, -1.85f), P(.2f, 4, -1.85f));
            Link(c13, c10, 1, P(3.2f, 4, -3.75f), P(3.2f, 4, 2.7f), P(-.8f, 4, 2.7f));
            Link(c10, c11, .78f, P(4.3f, 4, 3.35f), P(6.85f, 4, 2.45f));
            Link(c10, c8, .22f, P(-3.25f, 4, 3.55f));
            Link(c11, frontDoor, 1);
            foreach (var node in new[] { c1, c2, c3, c4, c5, c6, c7, c8, c10, c11, c13, frontDoor })
                EditorUtility.SetDirty(node);

            var controller = BuildAnimator();
            var first = Spawn<FrontThreat>("01 · The Visitor", roster, controller, "survivorMaleB", false, 6.9f, 1.65f);
            var second = Spawn<FrontThreat>("02 · The Impostor", roster, controller, "survivorFemaleA", false, 8.7f, 1.47f);
            Front(first, c5, "The visitor", 8, "Visitor Knock.wav", "Visitor Step.wav");
            Front(second, c3, "The impostor", 22, "Impostor Knock.wav", "Impostor Step.wav");
            var vent = Spawn<VentThreat>("03 · The Crawler", roster, BuildAnimator(true), "zombieA", true, 8.7f, 1.36f);
            var ventRoot = Group("Side Vent Routes", routes).transform;
            var ventOrigin = Mark("Duct Junction", ventRoot, P(11.45f, 5.92f, 1.7f));
            var gateA = Mark("Duct A Gate", ventRoot, P(11.20f, 5.32f, -2.8f));
            var gateB = Mark("Duct B Gate", ventRoot, P(11.69f, 5.28f, -5.70f));
            var sideEntry = Mark("Side Door Inside", ventRoot, P(9.8f, 4, -4));
            Write(vent, ("origin", ventOrigin), ("gateA", gateA), ("gateB", gateB), ("officeEntry", sideEntry),
                ("ductA", Marks(ventRoot, "Duct A", P(11.20f, 5.92f, -.1f), P(11.20f, 5.92f, -2.58f))),
                ("ductB", Marks(ventRoot, "Duct B", P(11.69f, 5.92f, -.1f), P(11.69f, 5.92f, -5.40f))),
                ("exitA", Marks(ventRoot, "A Exit", P(11.44f, 4, -3.9f))),
                ("exitB", Marks(ventRoot, "B Exit", P(11.58f, 4, -5.65f), P(11.58f, 4, -4))),
                ("vents", locks), ("cueA", Sound("Duct A · double tin knock", level, gateA.position, "Duct A Clanks.wav", .91f)),
                ("cueB", Sound("Duct B · sustained grate scrape", level, gateB.position, "Duct B Scrape.wav", .87f)));
            vent.transform.position = ventOrigin.position;

            var phaseRoute = Group("CAM 09 Presence Route", routes).transform;
            var stages = Marks(phaseRoute, "Phase", P(-.75f, 4, 6.3f), P(.5f, 4, 6.05f),
                P(1.65f, 4, 5.85f), P(3.55f, 4, 5.55f));
            var signalController = AssetDatabase.LoadAssetAtPath<AnimatorController>(KenneyAnimations + "/Signal/The Signal.controller");
            var phase = Spawn<PhaseThreat>("04 · The Signal", roster, signalController ? signalController : controller, "zombieC", false, 11.7f, 1.62f);
            phase.transform.position = stages[0].position;
            Write(phase, ("phaseStops", stages), ("target", Mark("Pursuit Target", phaseRoute, P(7, 4, -4.0f))),
                ("rushCorners", Marks(phaseRoute, "Rush", P(6.95f, 4, 2.6f), P(7, 4, -.55f), P(7, 4, -2))),
                ("buildup", Sound("Signal Whisper", phase.transform, stages[0].position, "Signal Whisper.wav", .53f, .42f)),
                ("rush", Sound("Signal Rush", phase.transform, stages[0].position, "Signal Rush.wav", 1f, 0)),
                ("shock", Sound("Phone Shock", level, P(7, 5.1f, -4.5f), "Phone Shock.wav", .64f, 0)));
            return new Threat[] { first, second, vent, phase };

            void Front(FrontThreat threat, RouteNode origin, string title, float delay, string knock,
                string step)
            {
                threat.transform.position = origin.transform.position;
                Write(threat, ("origin", origin), ("officeEntry", frontEntry), ("office", office),
                    ("intruderName", title), ("firstDelay", delay),
                    ("steps", Sound("Footsteps", threat.transform, threat.transform.position, step, .63f)),
                    ("warning", Sound("Front Door · " + title, level, frontDoor.transform.position, knock, .93f)));
            }
        }

        static RouteNode Node(string name, Vector3 position, float spread = .28f)
        {
            var obj = Mark(name, routes, position);
            var node = obj.gameObject.AddComponent<RouteNode>();
            Write(node, ("stops", Marks(obj, "Stop", position + P(-spread, 0, 0), position, position + P(spread, 0, .13f))));
            return node;
        }

        static void Link(RouteNode origin, RouteNode destination, float weight, params Vector3[] corners)
        {
            var serialized = new SerializedObject(origin);
            var links = serialized.FindProperty("links");
            int index = links.arraySize;
            links.arraySize++;
            var item = links.GetArrayElementAtIndex(index);
            item.FindPropertyRelative("destination").objectReferenceValue = destination;
            item.FindPropertyRelative("weight").floatValue = weight;
            item.FindPropertyRelative("appliedWeight").floatValue = weight;
            // Restore the intended pair after OnValidate normalized the first link in isolation.
            if (index == 1)
            {
                links.GetArrayElementAtIndex(0).FindPropertyRelative("weight").floatValue = 1 - weight;
                links.GetArrayElementAtIndex(0).FindPropertyRelative("appliedWeight").floatValue = 1 - weight;
            }
            var cornerList = item.FindPropertyRelative("corners");
            var points = Marks(origin.transform, "Via " + destination.name, corners);
            cornerList.arraySize = points.Length;
            for (int i = 0; i < points.Length; i++) cornerList.GetArrayElementAtIndex(i).objectReferenceValue = points[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static Transform[] Marks(Transform root, string label, params Vector3[] positions) =>
            positions.Select((p, i) => Mark($"{label} {i + 1:00}", root, p)).ToArray();

        static T Spawn<T>(string name, Transform roster, AnimatorController controller, string skin,
            bool crawl, float interval, float speed) where T : Threat
        {
            const string modelPath = KenneyAssets + "/characterMedium.fbx";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            var root = Group(name, roster);
            var avatar = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
            avatar.name = "Swap Model Here";
            avatar.transform.localPosition = crawl ? P(0, .17f, -.28f) : Vector3.zero;
            avatar.transform.localRotation = crawl ? Quaternion.Euler(62, 0, 0) : Quaternion.identity;
            avatar.transform.localScale = Vector3.one * (crawl ? .73f : 1f);
            var animator = avatar.GetComponent<Animator>() ?? avatar.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var material = MaterialAsset(skin, Color.white);
            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(KenneyAssets + "/" + skin + ".png");
            EditorUtility.SetDirty(material);
            foreach (var renderer in avatar.GetComponentsInChildren<SkinnedMeshRenderer>())
                renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();
            var enemy = root.AddComponent<T>();
            Write(enemy, ("sideDirector", sideDirector), ("audioManager", audioManager), ("animator", animator),
                ("baseInterval", interval), ("baseSpeed", speed));
            return enemy;
        }

        static AnimatorController BuildAnimator(bool crawl = false)
        {
            string path = KenneyAnimations + (crawl ? "/Crawler.controller" : "/Doppelganger.controller");
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (!AssetDatabase.LoadAssetAtPath<AnimationClip>(KenneyAnimations + "/Run.anim"))
            {
                RigModel("characterMedium", false);
                RigModel("idle", true);
                RigModel("run", true);
            }
            var idle = LoopClip("idle", "Idle");
            var run = LoopClip("run", "Run");
            var motion = MakeMotionClip(idle, run, crawl);
            if (!existing)
            {
                existing = AnimatorController.CreateAnimatorControllerAtPath(path);
                existing.AddParameter("Motion", AnimatorControllerParameterType.Float);
                existing.layers[0].stateMachine.defaultState = existing.CreateBlendTreeInController("Locomotion", out _);
            }
            var tree = (BlendTree)existing.layers[0].stateMachine.defaultState.motion;
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Motion";
            tree.useAutomaticThresholds = false;
            tree.children = System.Array.Empty<ChildMotion>();
            tree.AddChild(idle, 0);
            tree.AddChild(motion, .5f);
            tree.AddChild(crawl ? motion : run, 1);
            var children = tree.children;
            children[1].timeScale = 1;
            children[2].timeScale = 1.25f;
            tree.children = children;
            EditorUtility.SetDirty(tree);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        static AnimationClip MakeMotionClip(AnimationClip idle, AnimationClip run, bool crawl)
        {
            var label = crawl ? "Crawl" : "Walk";
            var path = KenneyAnimations + "/" + label + ".anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip) return clip;
            clip = UnityEngine.Object.Instantiate(run);
            clip.name = label;
            foreach (var binding in AnimationUtility.GetCurveBindings(run))
            {
                var runCurve = AnimationUtility.GetEditorCurve(run, binding);
                float rest = AnimationUtility.GetEditorCurve(idle, binding)?.Evaluate(0) ?? 0;
                if (binding.propertyName.StartsWith("RootQ", StringComparison.Ordinal))
                    rest = runCurve.Evaluate(0);
                bool goal = binding.propertyName.Contains("FootT.") || binding.propertyName.Contains("HandT.");
                var keys = runCurve.keys;
                for (int i = 0; i < keys.Length; i++)
                {
                    var key = keys[i];
                    key.time *= crawl ? 1.75f : 1.5f;
                    float scale = goal ? .7f : .61f;
                    key.value = Mathf.LerpUnclamped(rest, key.value, scale);
                    if (crawl)
                    {
                        if (binding.propertyName.EndsWith("Arm Front-Back", StringComparison.Ordinal)) key.value += .46f;
                        if (binding.propertyName.EndsWith("Arm Down-Up", StringComparison.Ordinal)) key.value += .20f;
                        if (binding.propertyName.EndsWith("Forearm Stretch", StringComparison.Ordinal)) key.value -= .28f;
                        if (binding.propertyName.EndsWith("Lower Leg Stretch", StringComparison.Ordinal)) key.value -= .24f;
                        if (binding.propertyName == "Head Nod Down-Up") key.value -= .20f;
                    }
                    key.inTangent *= scale / 1.65f;
                    key.outTangent *= scale / 1.65f;
                    keys[i] = key;
                }
                AnimationUtility.SetEditorCurve(clip, binding, new AnimationCurve(keys));
            }
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.stopTime = run.length * (crawl ? 1.75f : 1.5f);
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        static void RigModel(string file, bool withAnimation)
        {
            string path = KenneyAssets + "/" + file + ".fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.importAnimation = withAnimation;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.SaveAndReimport();
        }

        static AnimationClip LoopClip(string source, string name)
        {
            string output = KenneyAnimations + "/" + name + ".anim";
            var target = AssetDatabase.LoadAssetAtPath<AnimationClip>(output);
            if (target) return target;
            string input = KenneyAssets + "/" + source + ".fbx";
            var original = AssetDatabase.LoadAllAssetsAtPath(input).OfType<AnimationClip>()
                .Where(clip => !clip.name.StartsWith("__preview__", StringComparison.Ordinal))
                .OrderByDescending(clip => clip.length).First();
            target = UnityEngine.Object.Instantiate(original);
            target.name = name;
            var config = AnimationUtility.GetAnimationClipSettings(target);
            config.loopTime = true;
            config.loopBlend = true;
            config.loopBlendOrientation = true;
            config.loopBlendPositionY = true;
            config.loopBlendPositionXZ = true;
            AnimationUtility.SetAnimationClipSettings(target, config);
            AssetDatabase.CreateAsset(target, output);
            return target;
        }
    }
}
