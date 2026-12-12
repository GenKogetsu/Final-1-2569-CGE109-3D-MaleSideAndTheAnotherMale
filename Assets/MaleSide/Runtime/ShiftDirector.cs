using Kogetsu.Library.Attribute;
using Kogetsu.Library.DesignPatternCore;
using NaughtyAttributes;
using UnityEngine;

namespace MaleSide
{
    public enum ShiftStatus { Briefing, Working, Paused, Pursuit, Survived, Lost }

    public sealed class ShiftDirector : MonoBehaviour
    {
        const string SaveKey = "MaleSide.HighestUnlockedSide";
        const float LowBattery = 20;
        [EditOnInspector, SerializeField] ShiftTuning tuning;
        [SerializeField] Threat[] threats;
        [SerializeField] OfficeControls office;
        [SerializeField] VentLocks vents;
        [SerializeField] AudioManager audioManager;
        [SerializeField] bool showDebug;
        [ShowNonSerializedField] float elapsed;
        [ShowNonSerializedField] ShiftStatus status;
        readonly StateMachine<ShiftDirector> machine = new();

        public ShiftTuning Tuning => tuning;
        public AudioManager Audio => audioManager;
        public ShiftStatus Status => status;
        public int HighestUnlocked => Mathf.Clamp(PlayerPrefs.GetInt(SaveKey, 1), 1, ShiftTuning.FinalSide);
        public int Side { get; private set; } = 1;
        public float Battery { get; private set; } = 100;
        public string LossReason { get; private set; }
        public int Minute => Mathf.Min(960, 540 + Mathf.FloorToInt(elapsed * 60 / tuning.secondsPerHour));
        public int Hour => Mathf.Min(15, Minute / 60);
        public string Clock => $"{Minute / 60:00}:{Minute % 60:00}";
        public bool Working => status == ShiftStatus.Working;
        public bool Simulating => Working || status == ShiftStatus.Pursuit;
        public float PowerDrainPerSecond
        {
            get
            {
                if (!Working || Battery <= 0) return 0;
                float drain = tuning.standbyDrain;
                if (office.PhoneOpen) drain += tuning.cctvExtraDrain;
                if (office.FlashlightOn) drain += tuning.flashlightExtraDrain;
                return drain;
            }
        }
        public float PowerUsageMultiplier => tuning.standbyDrain > 0 ? PowerDrainPerSecond / tuning.standbyDrain : 0;

        void Awake() => SetStatus(ShiftStatus.Briefing);
        void Start()
        {
            int side = MainMenuController.ConsumeSide();
            StartSide(side > 0 ? side : 1);
            if (side > 0) audioManager.PlayMenuConfirm();
        }
        public void MainMenu() => MainMenuController.ReturnToMenu();
        void Update() => machine.Update();

        public void StartSide(int side)
        {
            if (status != ShiftStatus.Briefing || side < 1 || side > HighestUnlocked) return;
            Side = side;
            Restart();
        }

        public void Restart()
        {
            if (status == ShiftStatus.Pursuit) return;
            elapsed = 0;
            Battery = 100;
            LossReason = string.Empty;
            audioManager.StopAll();
            office.ResetOffice();
            vents.ResetLocks();
            foreach (var threat in threats) threat.ResetThreat();
            SetStatus(ShiftStatus.Working);
        }

        public void Briefing()
        {
            if (status == ShiftStatus.Pursuit) return;
            MainMenu();
        }

        public void TogglePause()
        {
            if (Working) SetStatus(ShiftStatus.Paused);
            else if (status == ShiftStatus.Paused) SetStatus(ShiftStatus.Working);
        }

        public void BeginPursuit()
        {
            if (!Working) return;
            office.CloseTools();
            SetStatus(ShiftStatus.Pursuit);
        }

        public void EndPursuit()
        {
            if (status == ShiftStatus.Pursuit) SetStatus(ShiftStatus.Working);
        }

        public void Lose(string reason)
        {
            if (!Simulating) return;
            LossReason = reason;
            office.CloseTools();
            SetStatus(ShiftStatus.Lost);
        }

        public bool SpendShock()
        {
            if (!Working || Battery <= 0 || Battery < tuning.shockCost) return false;
            Drain(tuning.shockCost);
            return true;
        }

        void Drain(float amount)
        {
            float previous = Battery;
            Battery = Mathf.Max(0, Battery - amount);
            if (previous > 0 && Battery == 0)
            {
                office.CloseTools();
                audioManager.PlayOffline();
            }
            else if (previous > LowBattery && Battery <= LowBattery) audioManager.PlayLowBattery();
        }

        void Tick(float delta)
        {
            if (Working)
            {
                elapsed += delta;
                vents.Tick(delta);
                Drain(PowerDrainPerSecond * delta);
                if (Minute == 960)
                {
                    PlayerPrefs.SetInt(SaveKey, Mathf.Max(HighestUnlocked, Mathf.Min(Side + 1, ShiftTuning.FinalSide)));
                    PlayerPrefs.Save();
                    office.CloseTools();
                    SetStatus(ShiftStatus.Survived);
                    return;
                }
            }

            foreach (var threat in threats)
            {
                if (!Simulating) break;
                if (Working || threat is PhaseThreat) threat.Simulate(delta);
            }
        }

        void SetStatus(ShiftStatus next)
        {
            status = next;
            var state = new ShiftState(next is ShiftStatus.Working or ShiftStatus.Pursuit);
            state.Initialize(this);
            machine.ChangeState(state);
            audioManager.ApplyState(next);
            foreach (var threat in threats)
                threat.SetAnimationPaused(!Simulating || next == ShiftStatus.Pursuit && threat is not PhaseThreat);
            office.SyncCursor();
            ShiftLog.Info(this, showDebug, nameof(SetStatus), next.ToString());
        }

        sealed class ShiftState : BaseState<ShiftDirector>
        {
            readonly bool simulate;
            public ShiftState(bool simulate) => this.simulate = simulate;

            public override void OnUpdate()
            {
                if (simulate) Context.Tick(Time.deltaTime);
            }
        }
    }

    static class ShiftLog
    {
        public static void Info(Object context, bool enabled, string method, string message)
        {
            if (enabled) Debug.Log($"<color=#69DCCD>[{context.GetType().Name}, {method}]</color> {message}", context);
        }
    }
}
