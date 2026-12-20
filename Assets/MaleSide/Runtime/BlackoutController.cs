using System.Collections.Generic;
using NaughtyAttributes;
using UnityEngine;
using UnityEngine.Rendering;

namespace MaleSide
{
    public sealed class BlackoutController : MonoBehaviour
    {
        [Header("CAM 07 breaker")]
        [SerializeField] RouteNode breaker;
        [SerializeField, Min(.1f)] float resetSeconds = 4;
        public float Progress { get; private set; }
        [Header("Scene lighting")]
        [SerializeField] Light[] buildingLights;
        [SerializeField] Light[] flickerLights;
        [SerializeField] Light[] apparitionLights;
        [SerializeField] Renderer[] luminousFixtures;
        [SerializeField, Range(0, 1)] float flickerIntensity = .35f;
        [ShowNonSerializedField] bool activeOutage;

        bool[] normalEnabled;
        float[] normalIntensity;
        Color ambientColor;
        AmbientMode ambientMode;
        float ambientIntensity, reflectionIntensity;
        MaterialPropertyBlock[] originalFixtureBlocks;
        MaterialPropertyBlock dark;
        Light flickering;
        float nextFlicker, flickerRemaining;
        readonly HashSet<Threat> atBreaker = new();

        public bool ActiveOutage => activeOutage;
        public RouteNode Breaker => breaker;

        public void ResetForSide()
        {
            Restore();
            atBreaker.Clear();
            Progress = 0;
        }

        public void CheckSabotage(Threat ghost)
        {
            if (!breaker) return;
            // Require a new approach after a reset, even if a ghost waits beside the breaker.
            float distanceSquared = (ghost.transform.position - breaker.transform.position).sqrMagnitude;
            if (distanceSquared > 1.5f * 1.5f) atBreaker.Remove(ghost);
            else if (distanceSquared <= 1f && atBreaker.Add(ghost) && !activeOutage) StartOutage();
        }

        public void HoldReset(float delta)
        {
            if (!activeOutage) return;
            Progress = Mathf.Clamp01(Progress + delta / resetSeconds);
            if (Progress >= 1) Restore();
        }

        public void Tick(float delta)
        {
            if (!activeOutage) return;

            if (flickering)
            {
                flickerRemaining -= delta;
                if (flickerRemaining > 0) return;
                flickering.enabled = false;
                SetFixture(System.Array.IndexOf(buildingLights, flickering), false);
                flickering = null;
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
            flickering.enabled = true;
            SetFixture(index, true);
            flickerRemaining = Random.Range(.12f, .32f);
        }

        void StartOutage()
        {
            if (activeOutage) return;
            activeOutage = true;
            Progress = 0;
            ambientColor = RenderSettings.ambientLight;
            ambientMode = RenderSettings.ambientMode;
            ambientIntensity = RenderSettings.ambientIntensity;
            reflectionIntensity = RenderSettings.reflectionIntensity;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;
            RenderSettings.ambientIntensity = 0;
            RenderSettings.reflectionIntensity = 0;

            normalEnabled = new bool[buildingLights.Length];
            normalIntensity = new float[buildingLights.Length];
            for (int i = 0; i < buildingLights.Length; i++)
            {
                var light = buildingLights[i];
                if (!light) continue;
                normalEnabled[i] = light.enabled;
                normalIntensity[i] = light.intensity;
                light.enabled = false;
            }
            foreach (var light in apparitionLights)
                if (light) light.enabled = true;
            DarkenFixtures();
            nextFlicker = Random.Range(.5f, 2f);
        }

        void DarkenFixtures()
        {
            if (luminousFixtures == null) return;
            dark ??= new MaterialPropertyBlock();
            dark.SetColor("_EmissionColor", Color.black);
            dark.SetColor("_BaseColor", new Color(.025f, .025f, .025f));
            originalFixtureBlocks = new MaterialPropertyBlock[luminousFixtures.Length];
            for (int i = 0; i < luminousFixtures.Length; i++)
            {
                var fixture = luminousFixtures[i];
                if (!fixture) continue;
                var original = new MaterialPropertyBlock();
                fixture.GetPropertyBlock(original);
                originalFixtureBlocks[i] = original.isEmpty ? null : original;
                SetFixture(i, false);
            }
        }

        void SetFixture(int index, bool lit)
        {
            if (originalFixtureBlocks == null || index < 0 || index >= originalFixtureBlocks.Length) return;
            var fixture = luminousFixtures[index];
            if (fixture) fixture.SetPropertyBlock(lit ? originalFixtureBlocks[index] : dark);
        }

        public void Restore()
        {
            if (!activeOutage) return;
            for (int i = 0; i < buildingLights.Length; i++)
            {
                var light = buildingLights[i];
                if (!light) continue;
                light.intensity = normalIntensity[i];
                light.enabled = normalEnabled[i];
            }
            foreach (var light in apparitionLights)
                if (light) light.enabled = false;
            if (originalFixtureBlocks != null)
                for (int i = 0; i < originalFixtureBlocks.Length; i++)
                    SetFixture(i, true);
            originalFixtureBlocks = null;
            RenderSettings.ambientMode = ambientMode;
            RenderSettings.ambientLight = ambientColor;
            RenderSettings.ambientIntensity = ambientIntensity;
            RenderSettings.reflectionIntensity = reflectionIntensity;
            flickering = null;
            activeOutage = false;
        }

        void OnDisable() => Restore();
    }
}
