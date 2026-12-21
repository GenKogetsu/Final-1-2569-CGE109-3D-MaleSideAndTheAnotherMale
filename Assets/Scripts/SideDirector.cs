using Kogetsu.Library.Attribute;
using Kogetsu.Library.DesignPatternCore;
using NaughtyAttributes;
using UnityEngine;

namespace MaleSide
{
    public readonly struct PlayerKilledEvent : IEvent
    {
        public Threat Threat { get; }
        public string Reason { get; }

        public PlayerKilledEvent(Threat threat, string reason)
        {
            Threat = threat;
            Reason = reason;
        }
    }
    public enum SideStatus { Briefing, Working, Paused, Pursuit, Survived, Lost, Jumpscare, LeavingDesk }

    public sealed class SideDirector : MonoBehaviour
    {
        const string SaveKey = "MaleSide.HighestUnlockedSide";
        internal const int LowBatteryPercent = 15, CriticalBatteryPercent = 5;
        [EditOnInspector, SerializeField] SideTuning tuning;
        [SerializeField] Threat[] threats;
        [SerializeField] OfficeControls office;
        [SerializeField] VentLocks vents;
        [SerializeField] AudioManager audioManager;
        [SerializeField] BlackoutController blackout;
        [SerializeField] AchievementToast achievementToast;
        [SerializeField] bool showDebug;
        [ShowNonSerializedField] float elapsed;
        [ShowNonSerializedField] SideStatus status;
        readonly StateMachine<SideDirector> machine = new();
        Threat jumpscareThreat;
        float jumpscareRemaining;

        public SideTuning Tuning => tuning;
        public Vector3 PlayerPosition => office.PlayerPosition;
        public AudioManager Audio => audioManager;
        public SideStatus Status => status;
        public Threat JumpscareThreat => status == SideStatus.Jumpscare ? jumpscareThreat : null;
        public int HighestUnlocked => Mathf.Clamp(PlayerPrefs.GetInt(SaveKey, 1), 1, SideTuning.FinalSide);
        public int Side { get; private set; } = 1;
        public float Battery { get; private set; }
        public int BatteryPercent => Mathf.CeilToInt(100 * Mathf.Clamp01(Battery / tuning.batteryCapacity));
        public string LossReason { get; private set; }
        public int Minute => Mathf.Min(960, 540 + Mathf.FloorToInt(elapsed * 60 / tuning.secondsPerHour));
        public int Hour => Mathf.Min(15, Minute / 60);
        public string Clock => $"{Minute / 60:00}:{Minute % 60:00}";
        public bool BlackoutActive => blackout && blackout.ActiveOutage;
        public RouteNode PickBreakerDetour(RouteNode current)
        {
            if (!Working || !blackout || !blackout.CanStartOutage || !blackout.Breaker || current == blackout.Breaker) return null;
            return Random.value < tuning.BreakerDetourChance(Side) ? blackout.Breaker : null;
        }
        internal void CompleteBreakerDetour(RouteNode node)
        {
            if (Working && blackout && node && node == blackout.Breaker) blackout.StartOutage();
        }
        public bool Working => status == SideStatus.Working;
        public bool Simulating => Working || status == SideStatus.Pursuit;
        bool AttackInProgress => status is SideStatus.LeavingDesk or SideStatus.Jumpscare;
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

        void Awake()
        {
            Battery = tuning.batteryCapacity;
            SetStatus(SideStatus.Briefing);
        }

        void Start()
        {
            int side = MainMenuController.ConsumeSide();
            StartSide(side > 0 ? side : 1);
            if (side > 0) audioManager.PlayMenuConfirm();
        }
        public void MainMenu() => MainMenuController.ReturnToMenu();
        void Update()
        {
            if (status == SideStatus.LeavingDesk)
            {
                if (office.TickDeskExit(Time.deltaTime)) StartKill();
                return;
            }
            if (status == SideStatus.Jumpscare)
            {
                jumpscareRemaining -= Time.deltaTime;
                if (jumpscareRemaining <= 0 && (!jumpscareThreat || jumpscareThreat.JumpscareFinished || jumpscareRemaining <= -.5f))
                    FinishLoss();
                return;
            }
            machine.Update();
        }

#if UNITY_EDITOR
        float speedBeforeJumpscare;
        internal System.Collections.Generic.IReadOnlyList<Threat> DebugThreats => threats;

        internal void DebugStartSide(int side)
        {
            if (side < 1 || side > SideTuning.FinalSide) return;
            if (side > HighestUnlocked)
            {
                PlayerPrefs.SetInt(SaveKey, side);
                PlayerPrefs.Save();
            }
            if (status == SideStatus.Pursuit || AttackInProgress) SetStatus(SideStatus.Working);
            Side = side;
            Restart();
        }

        internal void DebugAttack(Threat threat)
        {
            if (!Working) DebugStartSide(Side);
            threat.DebugAttack(office.DebugAttackPosition);
        }

        internal void DebugPower(bool outage)
        {
            if (!blackout || !Simulating) return;
            if (!outage) blackout.UpdateReset(true, float.MaxValue);
            else if (!blackout.ActiveOutage)
            {
                blackout.ResetForSide();
                blackout.StartOutage();
            }
        }
#endif

        public void StartSide(int side)
        {
            if (status != SideStatus.Briefing || side < 1 || side > HighestUnlocked) return;
            Side = side;
            Restart();
        }

        public void Restart()
        {
            if (status == SideStatus.Pursuit || AttackInProgress) return;
            elapsed = 0;
            Battery = tuning.batteryCapacity;
            LossReason = string.Empty;
            jumpscareThreat = null;
            audioManager.StopAll();
            office.ResetOffice();
            vents.ResetLocks();
            foreach (var threat in threats) threat.ResetThreat();
            if (blackout) blackout.ResetForSide();
            SetStatus(SideStatus.Working);
        }

        public void Briefing()
        {
            if (status == SideStatus.Pursuit || AttackInProgress) return;
            MainMenu();
        }

        public void TogglePause()
        {
            if (Working) SetStatus(SideStatus.Paused);
            else if (status == SideStatus.Paused) SetStatus(SideStatus.Working);
        }

        public void BeginPursuit()
        {
            if (!Working) return;
            office.CloseTools();
            SetStatus(SideStatus.Pursuit);
        }

        public void EndPursuit()
        {
            if (status == SideStatus.Pursuit) SetStatus(SideStatus.Working);
        }

        public void BeginJumpscare(Threat threat, float duration, string reason)
        {
            if (!Simulating) return;
            jumpscareThreat = threat;
            jumpscareRemaining = duration;
            LossReason = reason;
            office.CloseTools();
            if (office.NeedsDeskExit)
            {
                SetStatus(SideStatus.LeavingDesk);
                office.BeginDeskExit();
                return;
            }
            StartKill();
        }

        public void Lose(Threat threat, string reason) => BeginJumpscare(threat, 0, reason);

        void StartKill()
        {
            office.PrepareForJumpscare();
            bool animate = jumpscareThreat && jumpscareRemaining > 0;
            if (animate)
            {
                SetStatus(SideStatus.Jumpscare);
                jumpscareThreat.PlayJumpscare();
            }
            if (achievementToast) achievementToast.RecordDeath();
            EventBus.Instance.Publish(new PlayerKilledEvent(jumpscareThreat, LossReason));
            if (!animate) FinishLoss();
        }

        void FinishLoss()
        {
            SetStatus(SideStatus.Lost);
            EventBus.Instance.Publish(new GameoverEvent());
        }

        public bool SpendShock()
        {
            if (!Working || Battery <= 0 || Battery < tuning.shockCost) return false;
            Drain(tuning.shockCost);
            return true;
        }

        void Drain(float amount)
        {
            int previous = BatteryPercent;
            Battery = Mathf.Max(0, Battery - amount);
            int current = BatteryPercent;
            if (current == previous) return;
            if (current == 0)
            {
                office.CloseTools();
                audioManager.PlayOffline();
            }
            else if (previous > CriticalBatteryPercent && current <= CriticalBatteryPercent) audioManager.PlayCriticalBattery();
            else if (previous > LowBatteryPercent && current <= LowBatteryPercent) audioManager.PlayLowBattery();
        }

        void Tick(float delta)
        {
            if (blackout) blackout.Tick(delta);
            if (Working)
            {
                elapsed += delta;
                vents.Tick(delta);
                Drain(PowerDrainPerSecond * delta);
                if (Minute == 960)
                {
                    PlayerPrefs.SetInt(SaveKey, Mathf.Max(HighestUnlocked, Mathf.Min(Side + 1, SideTuning.FinalSide)));
                    PlayerPrefs.Save();
                    office.CloseTools();
                    SetStatus(SideStatus.Survived);
                    return;
                }
            }

            foreach (var threat in threats)
            {
                if (!Simulating) break;
                if (Working || threat is PhaseThreat) threat.Simulate(delta);
            }
        }

        void SetStatus(SideStatus next)
        {
#if UNITY_EDITOR
            bool attacking = next is SideStatus.LeavingDesk or SideStatus.Jumpscare;
            if (attacking && Time.timeScale > 1)
            {
                speedBeforeJumpscare = Time.timeScale;
                Time.timeScale = 1;
            }
            else if (!attacking && AttackInProgress && speedBeforeJumpscare > 1)
            {
                if (Time.timeScale == 1) Time.timeScale = speedBeforeJumpscare;
                speedBeforeJumpscare = 0;
            }
#endif
            status = next;
            if (blackout && next is SideStatus.Briefing or SideStatus.Survived or SideStatus.Lost)
                blackout.Restore();
            var state = new SideState(next is SideStatus.Working or SideStatus.Pursuit);
            state.Initialize(this);
            machine.ChangeState(state);
            audioManager.ApplyState(next);
            foreach (var threat in threats)
                threat.SetAnimationPaused(next == SideStatus.Jumpscare ? threat != jumpscareThreat :
                    !Simulating || next == SideStatus.Pursuit && threat is not PhaseThreat);
            office.SyncCursor();
            SideLog.Info(this, showDebug, nameof(SetStatus), next.ToString());
        }

        sealed class SideState : BaseState<SideDirector>
        {
            readonly bool simulate;
            public SideState(bool simulate) => this.simulate = simulate;

            public override void OnUpdate()
            {
                if (simulate) Context.Tick(Time.deltaTime);
            }
        }
    }

    static class SideLog
    {
        public static void Info(Object context, bool enabled, string method, string message)
        {
            if (enabled) Debug.Log($"<color=#69DCCD>[{context.GetType().Name}, {method}]</color> {message}", context);
        }
    }
}

