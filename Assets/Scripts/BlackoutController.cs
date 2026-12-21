using System.Collections.Generic;
using NaughtyAttributes;
using UnityEngine;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;

namespace MaleSide
{
    public sealed class BlackoutController : MonoBehaviour
    {
        [Header("CAM 07 breaker")]
        [SerializeField] RouteNode breaker;
        [SerializeField, Min(.1f)] float resetSeconds = 4;
        [SerializeField, Min(0)] float cooldownSeconds = 45;
        [SerializeField, Min(.1f)] float transitionSeconds = 1;
        static readonly int BlackoutBlend = Shader.PropertyToID("_BlackoutBlend");
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly Color DarkColor = new(.025f, .025f, .025f);
        float cooldownRemaining, transition;
        public float Blend { get; private set; }
        internal bool CanStartOutage => !activeOutage && transition == 0 && cooldownRemaining <= 0;
        public float Progress { get; private set; }
        [Header("Scene lighting")]
        [SerializeField] Light[] buildingLights;
        [SerializeField] Light[] flickerLights;
        [SerializeField] Light[] apparitionLights;
        [SerializeField] Renderer[] luminousFixtures;
        [SerializeField, Range(0, 1)] float flickerIntensity = .35f;
        [ShowNonSerializedField] bool activeOutage;

        // Run a single small batch inline. Only the main thread touches Unity objects.
        [BurstCompile]
        struct BlendLights : IJob
        {
            [Unity.Collections.ReadOnly] public NativeArray<float> Original;
            [WriteOnly] public NativeArray<float> Output;
            public int BuildingCount;
            public float Blend;

            public void Execute()
            {
                for (int i = 0; i < Original.Length; i++)
                    Output[i] = Original[i] * (i < BuildingCount ? 1 - Blend : Blend);
            }
        }

        Light[] lights;
        bool[] normalEnabled;
        NativeArray<float> normalIntensity, blendedIntensity;
        Color ambientColor;
        float ambientIntensity, reflectionIntensity;
        readonly Dictionary<Material, Material> fixtureMaterials = new();
        Material[] originalMaterials;
        int flickerIndex = -1;
        Light flickering;
        float nextFlicker, flickerRemaining;

        public bool ActiveOutage => activeOutage;
        public RouteNode Breaker => breaker;

        void Awake()
        {
            lights = new Light[buildingLights.Length + apparitionLights.Length];
            buildingLights.CopyTo(lights, 0);
            apparitionLights.CopyTo(lights, buildingLights.Length);
            normalEnabled = new bool[lights.Length];
            normalIntensity = new NativeArray<float>(lights.Length, Allocator.Persistent);
            blendedIntensity = new NativeArray<float>(lights.Length, Allocator.Persistent);
            CalculateLights(0);
            Shader.SetGlobalFloat(BlackoutBlend, 0);
            originalMaterials = new Material[luminousFixtures.Length];
            // Share one runtime copy per LED material without editing the project asset.
            for (int i = 0; i < luminousFixtures.Length; i++)
            {
                var fixture = luminousFixtures[i];
                if (!fixture || !fixture.sharedMaterial) continue;
                var source = fixture.sharedMaterial;
                originalMaterials[i] = source;
                if (!fixtureMaterials.TryGetValue(source, out var copy))
                {
                    copy = new Material(source);
                    fixtureMaterials.Add(source, copy);
                }
                fixture.sharedMaterial = copy;
            }
        }

        public void ResetForSide()
        {
            Restore();
            cooldownRemaining = 0;
            Progress = 0;
        }

        public void UpdateReset(bool holding, float delta)
        {
            if (!activeOutage) return;
            Progress = Mathf.MoveTowards(Progress, holding ? 1f : 0f, delta / resetSeconds);
            if (Progress >= 1)
            {
                EndFlicker();
                activeOutage = false;
                cooldownRemaining = cooldownSeconds;
            }
        }

        public void Tick(float delta)
        {
            if (!activeOutage) cooldownRemaining = Mathf.Max(0, cooldownRemaining - delta);
            float target = activeOutage ? 1 : 0;
            if (transition != target)
            {
                transition = Mathf.MoveTowards(transition, target, delta / transitionSeconds);
                ApplyBlend(Mathf.SmoothStep(0, 1, transition));
                return;
            }
            if (!activeOutage) return;

            if (flickering)
            {
                flickerRemaining -= delta;
                if (flickerRemaining > 0) return;
                EndFlicker();
                nextFlicker = Random.value < .45f ? Random.Range(.06f, .18f) : Random.Range(.4f, 1.8f);
                return;
            }

            nextFlicker -= delta;
            if (nextFlicker > 0 || flickerLights == null || flickerLights.Length == 0) return;
            flickering = flickerLights[Random.Range(0, flickerLights.Length)];
            nextFlicker = .2f;
            if (!flickering) return;
            int index = System.Array.IndexOf(buildingLights, flickering);
            if (index < 0 || !normalEnabled[index]) { flickering = null; return; }
            flickering.intensity = normalIntensity[index] * flickerIntensity;
            flickerIndex = index;
            if (index < originalMaterials.Length && originalMaterials[index] && luminousFixtures[index])
                luminousFixtures[index].sharedMaterial = originalMaterials[index];
            flickerRemaining = Random.Range(.12f, .32f);
        }

        internal void StartOutage()
        {
            if (!CanStartOutage) return;
            activeOutage = true;
            Progress = 0;
            ambientColor = RenderSettings.ambientLight;
            ambientIntensity = RenderSettings.ambientIntensity;
            reflectionIntensity = RenderSettings.reflectionIntensity;
            for (int i = 0; i < lights.Length; i++)
            {
                var light = lights[i];
                if (!light) continue;
                normalEnabled[i] = light.enabled;
                normalIntensity[i] = light.intensity;
            }
            nextFlicker = Random.Range(.5f, 2f);
        }

        void CalculateLights(float blend)
        {
            new BlendLights
            {
                Original = normalIntensity,
                Output = blendedIntensity,
                BuildingCount = buildingLights.Length,
                Blend = blend
            }.Run();
        }

        void ApplyBlend(float blend)
        {
            Blend = blend;
            Shader.SetGlobalFloat(BlackoutBlend, blend);
            CalculateLights(blend);
            for (int i = 0; i < lights.Length; i++)
            {
                var light = lights[i];
                if (!light) continue;
                // Keep the main light and shadow casters registered even at zero power.
                // Removing the whole set on the last frame changes URP lighting variants.
                light.intensity = blend == 0 ? normalIntensity[i] : blendedIntensity[i];
                if (i >= buildingLights.Length)
                {
                    bool visible = blend > 0 || normalEnabled[i];
                    if (light.enabled != visible) light.enabled = visible;
                }
            }

            // GamePlay uses flat ambient lighting. Keep the same lighting mode throughout.
            RenderSettings.ambientLight = Color.Lerp(ambientColor, Color.black, blend);
            RenderSettings.ambientIntensity = ambientIntensity * (1 - blend);
            RenderSettings.reflectionIntensity = reflectionIntensity * (1 - blend);
            foreach (var pair in fixtureMaterials)
            {
                pair.Value.SetColor(EmissionColor, Color.Lerp(pair.Key.GetColor(EmissionColor), Color.black, blend));
                pair.Value.SetColor(BaseColor, Color.Lerp(pair.Key.GetColor(BaseColor), DarkColor, blend));
            }
        }

        void EndFlicker()
        {
            if (flickering) flickering.intensity = 0;
            if (flickerIndex >= 0 && flickerIndex < originalMaterials.Length &&
                originalMaterials[flickerIndex] && luminousFixtures[flickerIndex])
                luminousFixtures[flickerIndex].sharedMaterial = fixtureMaterials[originalMaterials[flickerIndex]];
            flickerIndex = -1;
            flickering = null;
        }

        public void Restore()
        {
            if (!activeOutage && transition == 0) return;
            EndFlicker();
            activeOutage = false;
            transition = 0;
            ApplyBlend(0);
        }

        void OnDisable() => Restore();

        void OnDestroy()
        {
            if (normalIntensity.IsCreated) normalIntensity.Dispose();
            if (blendedIntensity.IsCreated) blendedIntensity.Dispose();
            if (originalMaterials == null) return;
            for (int i = 0; i < originalMaterials.Length; i++)
                if (luminousFixtures[i] && originalMaterials[i])
                    luminousFixtures[i].sharedMaterial = originalMaterials[i];
            foreach (var pair in fixtureMaterials) Destroy(pair.Value);
        }
    }
}
