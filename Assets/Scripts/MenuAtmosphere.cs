using Kogetsu.Library.DesignPatternCore;
using UnityEngine;

namespace MaleSide
{
    public sealed class MenuAtmosphere : MonoBehaviour
    {
        [SerializeField] GameObject[] cast;
        [SerializeField] Renderer signal;
        [SerializeField, Min(1)] float idleSeconds = 7;
        [SerializeField, Min(.25f)] float transitionSeconds = .62f;
        [Header("Office lights")]
        [SerializeField] Light[] ceilingLights;
        [SerializeField, Range(0, 1)] float flickerIntensity = .16f;

        static readonly int Mode = Shader.PropertyToID("_Mode");
        static readonly int Progress = Shader.PropertyToID("_Progress");
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        readonly StateMachine<MenuAtmosphere> machine = new();
        readonly Idle idle = new();
        readonly Transition transition = new();
        readonly ShuffleBag effects = new(8);
        ShuffleBag actors;
        MaterialPropertyBlock properties;
        MaterialPropertyBlock dim;
        Renderer[] fixtures;
        float[] intensities;
        float nextFlicker, flickerRemaining;
        int flickering = -1;
        int current;

        void Awake()
        {
            properties = new MaterialPropertyBlock();
            dim = new MaterialPropertyBlock();
            dim.SetColor(Emission, Color.black);
            dim.SetColor("_BaseColor", new Color(.055f, .06f, .075f));
            fixtures = new Renderer[ceilingLights.Length];
            intensities = new float[ceilingLights.Length];
            for (int i = 0; i < ceilingLights.Length; i++)
            {
                fixtures[i] = ceilingLights[i].transform.parent.GetComponentInChildren<Renderer>();
                intensities[i] = ceilingLights[i].intensity;
            }
            nextFlicker = Random.Range(1f, 3f);
            actors = new ShuffleBag(cast.Length);
            idle.Initialize(this);
            transition.Initialize(this);
            current = actors.Next();
            for (int i = 0; i < cast.Length; i++) cast[i].SetActive(i == current);
            machine.ChangeState(idle);
        }

        void Update()
        {
            machine.Update();
            if (flickering >= 0)
            {
                flickerRemaining -= Time.unscaledDeltaTime;
                if (flickerRemaining <= 0) RestoreLight();
                return;
            }
            nextFlicker -= Time.unscaledDeltaTime;
            if (nextFlicker <= 0 && ceilingLights.Length > 0)
                Flicker(Random.Range(0, ceilingLights.Length));
        }

        void Flicker(int index)
        {
            RestoreLight();
            flickering = index;
            ceilingLights[index].intensity = intensities[index] * flickerIntensity;
            if (fixtures[index]) fixtures[index].SetPropertyBlock(dim);
            flickerRemaining = Random.Range(.08f, .19f);
            nextFlicker = Random.Range(2.4f, 5.4f);
        }

        void RestoreLight()
        {
            if (flickering < 0) return;
            if (ceilingLights[flickering]) ceilingLights[flickering].intensity = intensities[flickering];
            if (fixtures[flickering]) fixtures[flickering].SetPropertyBlock(null);
            flickering = -1;
        }

        void OnDisable()
        {
            RestoreLight();
            if (signal) signal.enabled = false;
        }

        sealed class Idle : BaseState<MenuAtmosphere>
        {
            float elapsed;
            public override void OnEnter()
            {
                Context.signal.enabled = false;
                elapsed = 0;
            }

            public override void OnUpdate()
            {
                elapsed += Time.unscaledDeltaTime;
                if (elapsed >= Context.idleSeconds && Context.cast.Length > 1)
                    Context.machine.ChangeState(Context.transition);
            }
        }

        sealed class Transition : BaseState<MenuAtmosphere>
        {
            float progress;
            public override void OnEnter()
            {
                progress = 0;
                Context.properties.SetFloat(Mode, Context.effects.Next());
                Draw();
                Context.signal.enabled = true;
                if (Context.ceilingLights.Length > 0) Context.Flicker(0);
            }

            public override void OnUpdate()
            {
                // Always render the covered midpoint, even if a frame stalls.
                float step = Time.unscaledDeltaTime / Context.transitionSeconds;
                if (progress < .5f)
                {
                    progress = Mathf.Min(progress + step, .5f);
                    if (progress == .5f)
                    {
                        Context.cast[Context.current].SetActive(false);
                        Context.current = Context.actors.Next();
                        Context.cast[Context.current].SetActive(true);
                    }
                }
                else progress += step;

                if (progress >= 1) Context.machine.ChangeState(Context.idle);
                else Draw();
            }

            void Draw()
            {
                Context.properties.SetFloat(Progress, progress);
                Context.signal.SetPropertyBlock(Context.properties);
            }
        }

        sealed class ShuffleBag
        {
            readonly int[] order;
            int remaining;

            public ShuffleBag(int count)
            {
                order = new int[count];
                remaining = count;
                for (int i = 0; i < count; i++) order[i] = i;
            }

            public int Next()
            {
                // The last draw stays at index zero. Exclude it on the next refill.
                int first = remaining == 0 && order.Length > 1 ? 1 : 0;
                if (remaining == 0) remaining = order.Length;
                int pick = Random.Range(first, remaining);
                int result = order[pick];
                order[pick] = order[--remaining];
                order[remaining] = result;
                return result;
            }
        }
    }
}

