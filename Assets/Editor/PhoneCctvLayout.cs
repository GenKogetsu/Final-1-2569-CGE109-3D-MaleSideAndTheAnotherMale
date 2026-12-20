using System;
using MaleSide;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MaleSide.Editor
{
    public static class PhoneCctvLayout
    {
        const string ScenePath = "Assets/Scenes/GamePlay.unity";
        const string ModelPath = "Assets/Modle/PainModel1/Telephone/Telephone.fbx";
        const string PreviewPath = "Assets/UI/RenderTextures/Telephone Preview.renderTexture";
        const int PreviewLayer = 30;

        [MenuItem("Male Side/Use Telephone for CCTV")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath) throw new InvalidOperationException("Open GamePlay.unity first.");
            var presentation = UnityEngine.Object.FindAnyObjectByType<PhonePresentation>(FindObjectsInactive.Include);
            if (!presentation) throw new InvalidOperationException("Phone CCTV canvas is missing.");
            var phone = presentation.transform.Find("Phone CCTV") as RectTransform;
            var frame = phone ? phone.Find("Phone Frame") as RectTransform : null;
            if (!frame) throw new InvalidOperationException("Phone Frame is missing.");

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (!model) throw new InvalidOperationException("Telephone.fbx is missing.");
            var texture = AssetDatabase.LoadAssetAtPath<RenderTexture>(PreviewPath);
            if (!texture)
            {
                texture = new RenderTexture(1480, 800, 24) { name = "Telephone Preview" };
                AssetDatabase.CreateAsset(texture, PreviewPath);
            }

            var rig = GameObject.Find("CCTV Telephone Preview Rig");
            if (!rig)
            {
                rig = new GameObject("CCTV Telephone Preview Rig");
                rig.transform.position = new Vector3(10000, 10000, 10000);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, rig.transform);
                instance.name = "Telephone Screen Model";
                instance.transform.localPosition = Vector3.zero;
                instance.transform.localRotation = Quaternion.Euler(0, 90, 0);
                instance.transform.localScale = Vector3.one * 550;
                SetLayer(instance.transform, PreviewLayer);

                var cameraObject = new GameObject("Telephone Preview Camera");
                cameraObject.transform.SetParent(rig.transform, false);
                cameraObject.transform.localPosition = Vector3.up * 10;
                cameraObject.transform.localRotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
                var camera = cameraObject.AddComponent<Camera>();
                camera.orthographic = true;
                camera.orthographicSize = 1.55f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.clear;
                camera.cullingMask = 1 << PreviewLayer;
                camera.nearClipPlane = .1f;
                camera.farClipPlane = 20;
                camera.targetTexture = texture;

                var lightObject = new GameObject("Telephone Preview Light");
                lightObject.transform.SetParent(rig.transform, false);
                lightObject.transform.localRotation = Quaternion.Euler(50, -35, 0);
                var light = lightObject.AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 2;
                light.cullingMask = 1 << PreviewLayer;
            }
            var phoneModel = rig.transform.Find("Telephone Screen Model");
            if (!phoneModel) throw new InvalidOperationException("Telephone preview model is missing.");
            phoneModel.localScale = Vector3.one * 550;

            var shell = frame.Find("Telephone Model") as RectTransform;
            if (!shell)
            {
                var shellObject = new GameObject("Telephone Model", typeof(RectTransform), typeof(RawImage));
                shell = shellObject.GetComponent<RectTransform>();
                shell.SetParent(frame, false);
                shell.SetAsFirstSibling();
            }
            Place(shell, 0, 0, 1480, 800);
            var shellImage = shell.GetComponent<RawImage>();
            shellImage.texture = texture;
            shellImage.color = Color.white;
            shellImage.raycastTarget = false;

            var backdrop = phone.GetComponent<Image>();
            if (backdrop)
            {
                var color = backdrop.color;
                color.a = .1f;
                backdrop.color = color;
                backdrop.raycastTarget = false;
            }
            var frameImage = frame.GetComponent<Image>();
            if (frameImage)
            {
                var color = frameImage.color;
                color.a = .38f;
                frameImage.color = color;
                frameImage.raycastTarget = false;
            }

            var border = Required(frame, "Feed Border");
            var feed = Required(border, "Live Feed");
            border.SetSiblingIndex(1);
            Place(border, 180, -142, 1190, 520);
            Place(feed, 5, -5, 1180, 510);
            var feedImage = feed.GetComponent<RawImage>();
            feedImage.uvRect = new Rect(0, .116f, 1, .768f);
            feedImage.raycastTarget = false;
            var feedGroup = feed.GetComponent<CanvasGroup>();
            if (feedGroup) feedGroup.alpha = 1;

            Place(Required(frame, "Title"), 205, -160, 150, 40);
            Place(Required(frame, "Feed Name"), 355, -160, 580, 36);
            var power = Required(frame, "Phone Power Usage");
            Place(power, 940, -157, 384, 62);
            power.localScale = Vector3.one * .72f;
            Place(Required(frame, "CLOSE"), 1250, -157, 105, 40);
            var map = Required(frame, "Facility Room Map");
            Place(map, 905, -205, 704, 686);
            map.localScale = Vector3.one * .65f;
            var mapImage = map.GetComponent<Image>();
            if (mapImage)
            {
                var color = mapImage.color;
                color.a = .78f;
                mapImage.color = color;
            }
            var vents = Required(frame, "Vent Controls");
            Place(vents, 205, -570, 700, 121);
            vents.localScale = Vector3.one * .50f;
            var shock = Required(frame, "Storage Room 1 Shock");
            Place(shock, 565, -570, 700, 126);
            shock.localScale = Vector3.one * .46f;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        static RectTransform Required(Transform parent, string name)
        {
            var child = parent.Find(name) as RectTransform;
            if (!child) throw new InvalidOperationException($"{name} is missing under {parent.name}.");
            return child;
        }

        static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, y);
        }

        static void SetLayer(Transform root, int layer)
        {
            root.gameObject.layer = layer;
            foreach (Transform child in root) SetLayer(child, layer);
        }
    }
}
