using UnityEngine;

namespace Soul
{
    public sealed class WardenOverdrive : MonoBehaviour
    {
        public ThresholdWarden boss;
        public BossAudioController music;
        public LineRenderer pulse;
        float started, waveStart, radius, pushed;
        bool expanding;
        Vector3 direction;
        CharacterController body;
        CoreBlade Player => boss.ward.player;
        WardenSettings T => boss.tuning;

        void Awake() => body=Player.GetComponent<CharacterController>();

        public void Begin()
        {
            started=TimeManager.GameTime;
            boss.cadence.Cancel();
            boss.rupture.Cancel();
            Player.edge.enabled=false;
            Player.enabled=Player.shield.enabled=Player.motor.enabled=false;
            boss.mechanism.Ignite();
            boss.core.sharedMaterial=boss.exposedGold;
            Player.motor.view.framing.FrameTransformation(boss.ward.hurtbox,T.overdriveLift,T.formationScale,T.transformationTime);
            music.FadeForOverdrive(T.transformationTime);
            if (Player.impact.synth) Player.impact.synth.Play(CombatSound.PowerUp);
        }

        public bool Charge()
        {
            Player.edge.enabled=false;
            float t=Mathf.Clamp01((TimeManager.GameTime-started)/T.transformationTime);
            boss.mechanism.TransformArmor(t,Time.unscaledDeltaTime);
            return t>=1f;
        }

        public void Discharge()
        {
            Player.motor.view.framing.ReleaseTransformation();
            Player.enabled=Player.shield.enabled=Player.motor.enabled=true;
            var center=boss.transform.position;
            center.y=.10f;
            pulse.transform.position=center;
            direction=Vector3.ProjectOnPlane(body.transform.position-center,Vector3.up);
            radius=Mathf.Max(boss.tuning.slamRadius,direction.magnitude+T.shoveDistance+1f);
            direction=direction.sqrMagnitude>.001f ? direction.normalized : -body.transform.forward;
            waveStart=TimeManager.GameTime;
            pushed=0;
            pulse.enabled=expanding=true;
            music.SwitchToPhaseTwo();
            AdvancePulse();
        }

        void Update() {
            if (TimeManager.GameplaySuspended) return; if(expanding) AdvancePulse(); }

        void AdvancePulse()
        {
            float t=Mathf.Clamp01((TimeManager.GameTime-waveStart+Time.unscaledDeltaTime)/T.shockDuration);
            float extent=1f-(1f-t)*(1f-t);
            float distance=T.shoveDistance*extent;
            body.Move(direction*(distance-pushed));
            pushed=distance;
            pulse.transform.localScale=Vector3.one*Mathf.Lerp(.24f,radius,extent);
            pulse.widthMultiplier=.22f*(1f-t);
            if(t>=1f) pulse.enabled=expanding=false;
        }
    }
}
