using UnityEngine;
using UnityEngine.InputSystem;
namespace Soul
{
    public enum GuardResult { Hit, Blocked, Reflected }
    [DefaultExecutionOrder(-20)]
    public sealed partial class CoreBlade : MonoBehaviour
    {
        public CoreMotor motor;
        public CoreVitals vitals;
        public ResonanceImpact impact;
        public CoreTelekinesis shield;
        public LineRenderer edge;
        public WardEmitter opponent;
        public GearConstruct[] courtyardGears;
        ResonanceSettings Tuning => impact.settings;
        float parryUntil = -1f, nextGuard;
        bool guarding, perfect;
        CharacterController body;
        public CharacterController Body => body;
        Quaternion sweep;
        int swing;
        public event System.Action<int> HitCountChanged;
        public int LandedHits { get; private set; }
        float comboTime, swingStart, duration, readyAt, chainDeadline, bufferUntil = -1f;
        bool active, contacted;
        public bool Swinging => active;
        float lastProgress;
        float Reach => Tuning.slashReach*(swing==5 ? Tuning.slamReachScale : 1f);

        void Awake()
        {
            body = GetComponent<CharacterController>();
            PrepareVisuals();
        }

        void OnEnable() { motor.DodgeStarted += BeginRoll; motor.DodgeFinished += EndRoll; }
        void OnDisable()
        {
            motor.DodgeStarted -= BeginRoll;
            motor.DodgeFinished -= EndRoll;
            EndRoll();
            ResetCombo();
            guarding = false;
            parryUntil = -1;
        }

        void ResetCombo()
        {
            swing = 0;
            if (LandedHits != 0)
            {
                LandedHits = 0;
                HitCountChanged?.Invoke(0);
            }
            readyAt = comboTime;
            bufferUntil = -1;
            active = false;
            RestoreVisuals();
        }

        void Update()
        {
            if (TimeManager.GameplaySuspended) return;
            if (motor.Drinking || motor.ScriptedMotion || vitals.Health<=0)
            {
                ResetCombo();
                guarding = false;
                parryUntil = -1;
                return;
            }
            var key = Keyboard.current;
            bool click = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame &&
                Cursor.lockState==CursorLockMode.Locked;
            if (!impact.clock.HitStopped) comboTime += Time.unscaledDeltaTime;
            if (swing!=0 && !active && comboTime>chainDeadline) ResetCombo();
            if (click && !guarding && !motor.Dodging) bufferUntil = comboTime + Tuning.inputBuffer;
            if (impact.clock.HitStopped) return;

            float now = TimeManager.GameTime;
            if (guarding && (key==null || !key.fKey.isPressed))
            {
                guarding = false;
                nextGuard = perfect ? now : now+Tuning.guardRecovery;
                perfect = false;
            }
            if (key!=null && key.fKey.wasPressedThisFrame && now>=nextGuard && !active)
            {
                ResetCombo();
                guarding = true;
                perfect = false;
                parryUntil = now + Tuning.parryWindow;
            }
            if (opponent && opponent.boss && opponent.boss.Execution && opponent.boss.Execution.TryInput())
            {
                ResetCombo();
                return;
            }
            if (!active && !guarding && !motor.Dodging && comboTime>=readyAt && comboTime<=bufferUntil &&
                !(key!=null && key.spaceKey.wasPressedThisFrame))
            {
                bufferUntil = -1;
                if (vitals.SpendStamina(Tuning.slashCost)) BeginSwing();
            }
            if (active) AdvanceSwing();
            else DrawGuard(guarding);
        }

        void BeginSwing()
        {
            swing = swing%5+1;
            active = true;
            contacted = false;
            lastProgress = 0;
            swingStart = comboTime;
            duration = Tuning.slashDuration*(swing==3 ? Tuning.spinDurationScale :
                swing==4 ? Tuning.crossDurationScale : swing==5 ? Tuning.slamDurationScale : 1f);
            readyAt = swingStart+duration+Tuning.slashRecovery*(swing==5 ? Tuning.slamRecoveryScale : Tuning.comboRecoveryScale);
            chainDeadline = Mathf.Max(readyAt+Tuning.inputBuffer,swingStart+Tuning.comboGap);
            sweep = Quaternion.Euler(0,motor.view.transform.eulerAngles.y,0);
            if (impact.synth) impact.synth.Play(CombatSound.Swing);
        }

        void AdvanceSwing()
        {
            float p = Mathf.Clamp01((comboTime-swingStart)/duration);
            float travel = swing==4 ? Tuning.crossStep : swing==5 ? Tuning.slamStep : Tuning.comboStep;
            float Step(float t) => Mathf.SmoothStep(0,1,Mathf.Clamp01(t/.65f));
            body.Move(sweep*Vector3.forward*(travel*(Step(p)-Step(lastProgress))));
            PoseSwing(p);
            float start = swing==5 ? .45f : .12f;
            if (!contacted && p>=start && lastProgress<=.9f) TryContact(lastProgress,p);
            lastProgress=p;
            if (p>=1) { active=false; RestoreVisuals(); }
        }

        void TryContact(float previous,float progress)
        {
            if (courtyardGears != null)
                foreach (var gear in courtyardGears)
                    if (gear && gear.Targetable && ContactTarget(gear.hull, gear, previous, progress)) return;
            if (opponent && opponent.hurtbox && opponent.hurtbox.enabled) ContactTarget(opponent.hurtbox, null, previous, progress);
        }

        bool ContactTarget(Collider target, GearConstruct gear, float previous, float progress)
        {
            Vector3 origin=transform.position+Vector3.up;
            Vector3 point=target.ClosestPoint(origin);
            Vector3 delta=point-origin;
            if (delta.magnitude>Reach) return false;
            float angle=Vector3.SignedAngle(sweep*Vector3.forward,Vector3.ProjectOnPlane(delta,Vector3.up),Vector3.up);
            if (swing==3)
            {
                // Opposing edges sweep both halves of the circle, including at low frame rates.
                float a=360*Mathf.Clamp01((previous-.12f)/.78f), b=360*Mathf.Clamp01((progress-.12f)/.78f);
                float offset=Mathf.Repeat(angle-a+20f,180f);
                if (offset>b-a+40f) return false;
            }
            else if (Mathf.Abs(angle)>Tuning.slashArc*.5f) return false;
            if (Physics.Linecast(origin,point,out var hit) && hit.collider!=target) return false;
            bool slam=swing==5;
            if (gear) gear.Strike((slam ? 20f : 10f) * Tuning.meleeDamageMultiplier, Tuning.slashPoise*(slam ? Tuning.slamPostureScale : 1f));
            else if (!opponent || !opponent.Hit(Tuning.slashPoise*(slam ? Tuning.slamPostureScale : 1f),
                slam ? WardStrike.HeavySlash : WardStrike.Slash,point,delta.normalized)) return false;
            contacted=true;
            LandedHits++;
            HitCountChanged?.Invoke(LandedHits);
            if (!gear && opponent && LandedHits%3==0 && opponent.drops) opponent.drops.Scatter();
            impact.BladeContact(point,slam);
            return true;
        }

        public GuardResult Receive(Vector3 point) => Receive(point,Tuning.shotDamage);

        public GuardResult Receive(Vector3 point,float damage) => Receive(point, damage, opponent ? opponent.transform.position : transform.position, true);

        public GuardResult Receive(Vector3 point,float damage, Vector3 source, bool scatter)
        {
            if (TimeManager.GameTime <= parryUntil)
            {
                perfect = true;
                parryUntil = -1f;
                nextGuard = TimeManager.GameTime;
                impact.Reward(CombatReward.Parry,point);
                if(scatter && opponent && opponent.drops) opponent.drops.Scatter();
                return GuardResult.Reflected;
            }
            if (shield.Absorb()) return GuardResult.Blocked;
            if (guarding && vitals.SpendStamina(Tuning.blockCost)) return GuardResult.Blocked;
            vitals.TryDamage(damage,source);
            return GuardResult.Hit;
        }
    }
}
