using UnityEngine;

namespace Soul
{
    public enum WardenState { Recovery, OrbCue, SlamCue, Exposed, Defeated, LungeCue, Lunging, Dropping, Volley, Transforming, SawCue, SawChase, SawBrake, SawDrift, RailCue, RailVolley, RailRecall, CrimsonCue, CrimsonFlight, Collapsing, Reassembling }

    public sealed partial class ThresholdWarden : MonoBehaviour, IBossHudTarget
    {
        public WardenSettings tuning;
        public WardEmitter ward;
        public Renderer core;
        public Transform outerRing;
        public LineRenderer footprint;
        public Material dormant, orbBlue, slamRed, exposedGold;
        public string DisplayName => "THRESHOLD WARDEN";
        public float Health { get; private set; }
        public event System.Action<float> Damaged;
        public float Posture { get; private set; }
        public bool PhaseTwo { get; private set; }
        public WardenOverdrive overdrive;
        public WardenHitReaction hitReaction;
        public float MaxHealth => PhaseTwo || State==WardenState.Transforming ? tuning.unboundHealth : tuning.health;
        public WardenState State { get; private set; }
        public float BoltSpeedScale => PhaseTwo ? tuning.phaseTwoBoltSpeedScale : 1f;
        public bool InExecutionRange => Vector3.Distance(ward.hurtbox.ClosestPoint(PlayerCenter), PlayerCenter) <= tuning.executionReach;
        Vector3 PlayerCenter => ward.player.transform.position + Vector3.up;
        float Pace => PhaseTwo ? tuning.phaseTwoDurationScale : 1f;
        Vector3 chargeSize, ringSize;
        public CoreExecution Execution;
        public OrbCadence cadence;
        public RuptureWave rupture;
        public WardenMechanism mechanism;
        WardenState lastAttack = WardenState.Recovery;
        float timer, cueLength, refillStart;
        int attacksSinceSaw;
        int passesLeft;
        bool longSaw, overloadRolled, overloadActive, sawInProgress;
        float sawReadyAt, exhaustedUntil;
        bool Exhausted => Time.time < exhaustedUntil;
        public float MovementScale => Exhausted ? tuning.exhaustedMoveScale : 1f;

        void FinishSaw()
        {
            if (!sawInProgress) return;
            sawInProgress = false;
            sawReadyAt = Time.time + tuning.sawCooldown;
            overloadRolled = false;
            if (overloadActive) exhaustedUntil = Time.time + tuning.exhaustionDuration;
            overloadActive = false;
        }

        bool ShouldStartSaw(float range)
        {
            if (!PhaseTwo || Exhausted || lastAttack == WardenState.SawCue ||
                attacksSinceSaw < Mathf.Max(1, tuning.attacksBetweenSaws)) return false;
            if (Time.time >= sawReadyAt) return true;
            if (range < tuning.closeRange || overloadRolled) return false;
            overloadRolled = true;
            overloadActive = Random.value < tuning.overloadChance;
            return overloadActive;
        }

        float transitionAge, eligibleAt, sampleAt, regenRate;
        struct Pose
        {
            public Vector3 pos, scale;
            public Quaternion rot;
            public Pose(Transform t) { pos=t.localPosition; scale=t.localScale; rot=t.localRotation; }
        }
        Transform[] assembly;
        Pose[] fallen, risen;

        void BeginStandUp()
        {
            for (int i=0;i<assembly.Length;i++) fallen[i]=new Pose(assembly[i]);
            mechanism.RestoreCollapse();
            for (int i=0;i<assembly.Length;i++) risen[i]=new Pose(assembly[i]);
            BlendStandUp(0f);
            State=WardenState.Reassembling;
            transitionAge=0f;
        }

        void BlendStandUp(float t)
        {
            for (int i=0;i<assembly.Length;i++)
            {
                assembly[i].SetLocalPositionAndRotation(Vector3.Lerp(fallen[i].pos,risen[i].pos,t),
                    Quaternion.Slerp(fallen[i].rot,risen[i].rot,t));
                assembly[i].localScale=Vector3.Lerp(fallen[i].scale,risen[i].scale,t);
            }
        }

        void RegenPosture(float dt)
        {
            float max=PhaseTwo ? tuning.phaseTwoPosture : tuning.posture;
            if (Posture>=max || Time.time<eligibleAt) return;
            if (Time.time>=sampleAt)
            {
                regenRate=Mathf.Max(0f,Random.Range(tuning.postureRegenPerSecond.x,tuning.postureRegenPerSecond.y));
                sampleAt=Time.time+1f;
            }
            Posture=Mathf.Min(max,Posture+regenRate*dt);
        }

        void Awake()
        {
            assembly = new Transform[3+outerRing.childCount];
            assembly[0]=mechanism.housing;
            assembly[1]=ward.rotor.transform;
            assembly[2]=outerRing;
            for (int i=3;i<assembly.Length;i++) assembly[i]=outerRing.GetChild(i-3);
            fallen=new Pose[assembly.Length];
            risen=new Pose[assembly.Length];
            PrepareSpecialAttacks();
            Health = tuning.health;
            Posture = PhaseTwo ? tuning.phaseTwoPosture : tuning.posture;
            chargeSize = core.transform.localScale;
            ringSize = outerRing.localScale;
            timer = tuning.openingDelay;
        }

        void Update()
        {
            if (TimeManager.GameplaySuspended) return;
            if (State == WardenState.Defeated || ward.player.vitals.Health <= 0f) return;
            if (State == WardenState.Transforming)
            {
                float fillProgress = (TimeManager.GameTime-refillStart)/tuning.transformationTime;
                Health = tuning.unboundHealth*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.35f,.96f,fillProgress));
                if (overdrive.Charge())
                {
                    Health=tuning.unboundHealth;
                    PhaseTwo = true;
                    overdrive.Discharge();
                    Rearm();
                    timer = Mathf.Max(timer,ward.player.motor.view.framing.tuning.shotExit);
                }
                return;
            }
            float dt = Time.deltaTime;
            if (State == WardenState.Collapsing)
            {
                transitionAge += Time.unscaledDeltaTime;
                mechanism.UpdateCollapse(Time.unscaledDeltaTime);
                if (transitionAge >= .4f) State = WardenState.Exposed;
                return;
            }
            if (State == WardenState.Reassembling)
            {
                transitionAge += Time.unscaledDeltaTime;
                BlendStandUp(Mathf.SmoothStep(0,1,transitionAge/.7f));
                if (transitionAge >= .7f) Rearm();
                return;
            }
            if (State != WardenState.Exposed) RegenPosture(dt);
            if (UpdateSpecialAttack(dt)) return;
            if (State == WardenState.SawCue || State == WardenState.SawChase || State == WardenState.SawBrake || State == WardenState.SawDrift)
            {
                UpdateSaw(dt);
                return;
            }
            if (State == WardenState.Exposed)
            {
                if (Execution.Active) return;
                mechanism.UpdateCollapse(dt);
                if ((timer -= dt) <= 0f) Rearm();
                return;
            }

            if (State == WardenState.Recovery)
            {
                float range=mechanism.Range;
                float bias=0f;
                if(lastAttack==WardenState.OrbCue && range>tuning.closeRange && range<tuning.farRange) bias=1f;
                if(lastAttack==WardenState.SlamCue && range<tuning.closeRange+1f) bias=-1f;
                mechanism.Glide(bias,dt);
                timer-=dt;
                if(timer<=0f) ChooseAttack();
                return;
            }

            mechanism.Pose(State,dt);
            if(State==WardenState.Volley) { if(!cadence.Busy) Recover(); return; }
            if(State==WardenState.Lunging)
            {
                if(mechanism.Dash(dt))
                {
                    if(PhaseTwo) Telegraph(mechanism.Range<=tuning.closeRange ? WardenState.SlamCue : WardenState.OrbCue);
                    else Recover();
                }
                return;
            }
            if(State==WardenState.Dropping)
            {
                if(mechanism.Drop(dt)) { rupture.Release(); ward.drops.Scatter(); Recover(); }
                return;
            }
            timer-=dt;
            float progress=Mathf.Clamp01(1f-timer/cueLength);
            float charge = State==WardenState.LungeCue && progress>.8f ? 1.3f : progress*.8f;
            core.transform.localScale=chargeSize*(1f+charge);
            if(State==WardenState.SlamCue) mechanism.Rise(progress);
            if(timer>0f) return;
            if(State==WardenState.OrbCue) { State=WardenState.Volley; cadence.Begin(); }
            else State=State==WardenState.SlamCue?WardenState.Dropping:WardenState.Lunging;
        }

        void ChooseAttack()
        {
            float range = mechanism.Range;
            if (ShouldStartSaw(range))
            {
                sawInProgress = true;
                attacksSinceSaw = 0;
                passesLeft = longSaw ? 3 : 2;
                longSaw = !longSaw;
                State = lastAttack = WardenState.SawCue;
                timer = tuning.sawWindup;
                core.sharedMaterial = slamRed;
                mechanism.BeginSaw();
                var synth = ward.player.impact.synth;
                if (synth) synth.PlayTurbine(tuning.sawWindup);
                return;
            }
            if (TryStartRail(range)) return;
            WardenState next;
            if(range<=tuning.closeRange && lastAttack!=WardenState.SlamCue) next=WardenState.SlamCue;
            else if(range>=tuning.farRange && lastAttack!=WardenState.LungeCue) next=WardenState.LungeCue;
            else if(lastAttack!=WardenState.OrbCue && range>=tuning.closeRange) next=WardenState.OrbCue;
            else return; // Keep repositioning until a different attack is in range.
            Telegraph(next);
        }

        void Telegraph(WardenState next)
        {
            if (PhaseTwo) attacksSinceSaw++;
            State=lastAttack=next;
            float windup=next==WardenState.SlamCue?tuning.slamCue:next==WardenState.LungeCue?tuning.lungeTell:tuning.orbCue;
            float minimum = next==WardenState.SlamCue ? tuning.minimumSlamCue : tuning.minimumCue;
            timer=cueLength=PhaseTwo ? Mathf.Max(minimum,windup*Pace) : windup;
            core.sharedMaterial=next==WardenState.SlamCue?slamRed:next==WardenState.LungeCue?exposedGold:orbBlue;
            mechanism.Begin(next);
            if(next==WardenState.SlamCue) rupture.Warn();
        }

        void UpdateSaw(float dt)
        {
            timer = Mathf.Max(0f, timer - dt);
            if (State == WardenState.SawCue)
            {
                float progress = 1f - timer/tuning.sawWindup;
                mechanism.PoseSaw(Mathf.Clamp01(2f*progress), Mathf.SmoothStep(65f,tuning.sawSpinDegrees,progress), dt);
                mechanism.EmitSawSparks(dt * progress);
                if (timer > 0f) return;
                State = WardenState.SawChase;
                timer = tuning.sawDuration;
            }
            else if (State == WardenState.SawChase)
            {
                float ramp = Mathf.SmoothStep(0,1,(tuning.sawDuration-timer)/tuning.sawRamp);
                mechanism.PoseSaw(1f, tuning.sawSpinDegrees, dt);
                bool overshot = mechanism.ChaseSaw(dt, ramp);
                if (!overshot && timer > 0f) return;
                passesLeft--;
                State = WardenState.SawDrift;
                timer = tuning.sawDriftTime;
                if (ward.player.impact.synth) ward.player.impact.synth.Play(CombatSound.SawScreech);
            }
            else if (State == WardenState.SawDrift)
            {
                float progress = 1f - timer/tuning.sawDriftTime;
                bool relaunch = passesLeft > 0;
                mechanism.DriftSaw(dt,progress,relaunch);
                if (timer > 0f) return;
                State = relaunch ? WardenState.SawChase : WardenState.SawBrake;
                timer = relaunch ? tuning.sawDuration : tuning.sawRecovery;
                if (!relaunch)
                {
                    FinishSaw();
                    core.sharedMaterial = exposedGold;
                }
            }
            else
            {
                if (timer > 0f) return;
                Recover();
                timer = 0f;
            }
        }

        public void ReceiveStrike(float postureDamage, WardStrike strike,Vector3? point=null, Vector3? incoming=null)
        {
            if (State == WardenState.Collapsing || State == WardenState.Reassembling || Execution.Active || State == WardenState.Defeated || State == WardenState.Transforming) return;
            float damage = strike == WardStrike.Reflection ? tuning.reflectionDamage :
                strike == WardStrike.Debris ? tuning.debrisDamage : tuning.slashDamage;
            if (strike == WardStrike.Slash || strike == WardStrike.HeavySlash)
                damage *= ward.player.impact.settings.meleeDamageMultiplier;
            if (strike == WardStrike.HeavySlash) damage *= ward.player.impact.settings.slamDamageScale;
            if (damage>0 || postureDamage>0) eligibleAt = sampleAt = Time.time+tuning.postureRegenDelay;
            if (damage>0)
            {
                var origin=ward.player.transform.position+Vector3.up;
                hitReaction.Hit(point ?? ward.hurtbox.ClosestPoint(origin),incoming ?? (transform.position-origin).normalized);
            }
            if (ApplyDamage(damage)) return;
            if (Health <= 0f) { ward.player.impact.Reward(CombatReward.Finisher,core.transform.position); Defeat(); return; }
            if (State == WardenState.Exposed) return;
            Posture = Mathf.Max(0f, Posture - postureDamage * (Exhausted ? tuning.exhaustedPostureScale : 1f));
            if (Posture > 0f) return;
            cadence.Cancel();
            rupture.Cancel();
            footprint.enabled = false;
            mechanism.ResetSignal();
            FinishSaw();
            DockBlades();
            State = WardenState.Collapsing;
            transitionAge = 0f;
            timer = tuning.exposedTime;
            core.sharedMaterial = exposedGold;
            core.transform.localScale = chargeSize * 1.12f;
            mechanism.BeginCollapse();
            if (ward.player.impact.synth) ward.player.impact.synth.Play(CombatSound.PowerDown);
        }

        void Recover()
        {
            railRolled = false;
            DockBlades();
            mechanism.ResetSignal();
            State = WardenState.Recovery;
            timer = tuning.recovery * (PhaseTwo ? tuning.recoveryMultiplier : 1f) * (Exhausted ? tuning.exhaustedRecoveryScale : 1f);
            core.transform.localScale = chargeSize;
            core.sharedMaterial = PhaseTwo ? exposedGold : dormant;
        }

        public void CompleteExecution()
        {
            if (State != WardenState.Exposed) return;
            ward.player.impact.Reward(CombatReward.Finisher,core.transform.position,false);
            float executionDamage=MaxHealth*tuning.executionFraction;
            if(executionDamage>0) hitReaction.Hit(core.transform.position,ward.player.transform.forward);
            SetHealthAfterDamage(executionDamage);
        }

        public void EndExecutionRecovery()
        {
            if (State != WardenState.Exposed) return;
            if (ApplyDamage(0f)) return;
            if (Health <= 0f) Defeat(); else BeginStandUp();
        }

        // Overflow from the first life never spills into the second.
        void SetHealthAfterDamage(float amount)
        {
            float next = Mathf.Max(0f,Health-amount);
            if (next < Health) Damaged?.Invoke(Health-next);
            Health = next;
        }

        bool ApplyDamage(float amount)
        {
            SetHealthAfterDamage(amount);
            if (!PhaseTwo && Health <= 0f)
            {
                Health = 0;
                mechanism.RestoreCollapse();
                refillStart=TimeManager.GameTime;
                State = WardenState.Transforming;
                DockBlades();
                overdrive.Begin();
                return true;
            }
            return false;
        }

        void Rearm()
        {
            mechanism.RestoreCollapse();
            Posture = PhaseTwo ? tuning.phaseTwoPosture : tuning.posture;
            outerRing.localScale = ringSize*(PhaseTwo ? tuning.formationScale : 1f);
            Recover();
        }

        void Defeat()
        {
            DockBlades();
            mechanism.RestoreCollapse();
            mechanism.ResetSignal();
            State = WardenState.Defeated;
            Posture = 0f;
            footprint.enabled = false;
            cadence.Cancel();
            rupture.Cancel();
            ward.hurtbox.enabled = false;
            ward.player.motor.view.ReleaseTarget();
            ward.rotor.gameObject.SetActive(false);
            outerRing.gameObject.SetActive(false);
            core.enabled = false;
        }
    }
}
