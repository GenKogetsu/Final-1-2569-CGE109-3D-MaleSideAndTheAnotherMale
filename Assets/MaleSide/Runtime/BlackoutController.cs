using NaughtyAttributes;
using UnityEngine;
using UnityEngine.Rendering;

namespace MaleSide
{
    public sealed class BlackoutController : MonoBehaviour
    {
        [Header("Random outage")]
        [SerializeField, Range(0, 1)] float chancePerSide = .65f;
        [SerializeField] Vector2 startSeconds = new(35, 110);
        [Header("Scene lighting")]
        [SerializeField] Light[] buildingLights;
        [SerializeField] Light[] flickerLights;
        [SerializeField] Light[] apparitionLights;
        [SerializeField] Renderer[] luminousFixtures;
        [SerializeField, Range(0, 1)] float flickerIntensity = .35f;
        [ShowNonSerializedField] bool activeOutage;
        [ShowNonSerializedField] float untilOutage;

        bool[] normalEnabled;
        float[] normalIntensity;
        Color ambientColor;
        AmbientMode ambientMode;
        float ambientIntensity, reflectionIntensity;
        MaterialPropertyBlock[][] originalFixtureBlocks;
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        Light flickering;
        float nextFlicker, flickerRemaining;

        public bool ActiveOutage => activeOutage;

        public void ResetForSide()
        {
            Restore();
            untilOutage = Random.value < chancePerSide
                ? Random.Range(Mathf.Min(startSeconds.x, startSeconds.y), Mathf.Max(startSeconds.x, startSeconds.y))
                : float.PositiveInfinity;
        }

        public void Tick(float delta)
        {
            if (!activeOutage)
            {
                untilOutage -= delta;
                if (untilOutage <= 0) StartOutage();
                return;
            }

            if (flickering)
            {
                flickerRemaining -= delta;
                if (flickerRemaining > 0) return;
                flickering.enabled = false;
                flickering = null;
                nextFlicker = Random.Range(2f, 5f);
                return;
            }

            nextFlicker -= delta;
            if (nextFlicker > 0 || flickerLights == null || flickerLights.Length == 0) return;
            flickering = flickerLights[Random.Range(0, flickerLights.Length)];
            nextFlicker = Random.Range(2f, 5f);
            if (!flickering) return;
            int index = System.Array.IndexOf(buildingLights, flickering);
            if (index < 0 || !normalEnabled[index]) { flickering = null; return; }
            flickering.intensity = normalIntensity[index] * flickerIntensity;
            flickering.enabled = true;
            flickerRemaining = Random.Range(.12f, .32f);
        }

        void StartOutage()
        {
            if (activeOutage) return;
            activeOutage = true;
            untilOutage = float.PositiveInfinity;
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
            originalFixtureBlocks = new MaterialPropertyBlock[luminousFixtures.Length][];
            for (int i = 0; i < luminousFixtures.Length; i++)
            {
                var fixture = luminousFixtures[i];
                if (!fixture) continue;
                var materials = fixture.sharedMaterials;
                originalFixtureBlocks[i] = new MaterialPropertyBlock[materials.Length];
                for (int j = 0; j < materials.Length; j++)
                {
                    if (!materials[j] || !materials[j].IsKeywordEnabled("_EMISSION")) continue;
                    var original = new MaterialPropertyBlock();
                    fixture.GetPropertyBlock(original, j);
                    originalFixtureBlocks[i][j] = original;
                    var dark = new MaterialPropertyBlock();
                    fixture.GetPropertyBlock(dark, j);
                    dark.SetColor(EmissionColor, Color.black);
                    fixture.SetPropertyBlock(dark, j);
                }
            }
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
                {
                    var fixture = luminousFixtures[i];
                    var blocks = originalFixtureBlocks[i];
                    if (!fixture || blocks == null) continue;
                    for (int j = 0; j < blocks.Length; j++)
                        if (blocks[j] != null) fixture.SetPropertyBlock(blocks[j], j);
                }
            originalFixtureBlocks = null;
            RenderSettings.ambientMode = ambientMode;
            RenderSettings.ambientLight = ambientColor;
            RenderSettings.ambientIntensity = ambientIntensity;
            RenderSettings.reflectionIntensity = reflectionIntensity;
            flickering = null;
            activeOutage = false;
            untilOutage = float.PositiveInfinity;
        }

        void OnDisable() => Restore();
    }
}
