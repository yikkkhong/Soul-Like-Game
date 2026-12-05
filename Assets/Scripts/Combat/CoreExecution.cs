using UnityEngine;
using UnityEngine.InputSystem;

namespace Soul
{
    [DefaultExecutionOrder(120)] // Apply the execution dolly after CombatFraming.
    public sealed class CoreExecution : MonoBehaviour
    {
        public ThresholdWarden boss;
        public LineRenderer lance;
        public LineRenderer[] arcs, waves;
        public ParticleSystem motes;
        const float LockTime = .75f, FreezeTime = .18f, RecoilTime = .67f;
        enum Beat { Ready, Pierce, Freeze, Rupture }
        Beat beat;
        CoreMotor motor;
        CharacterController body;
        Vector3 start, contact, corePoint, away, bossStart, landing;
        float elapsed, particleCredit;
        public bool Active => beat != Beat.Ready;

        void Awake()
        {
            motor = GetComponent<CoreMotor>();
            body = GetComponent<CharacterController>();
        }

        void Start()
        {
            var sight = Object.FindAnyObjectByType<CoreExecutionSight>(FindObjectsInactive.Include);
            if (sight && sight.boss == boss && sight.executePrompt)
                sight.executePrompt.GetComponent<UnityEngine.UI.Text>().text = "[LMB / E] EXECUTE";
        }

        void LateUpdate()
        {
            if (!Active || TimeManager.GameplaySuspended) return;
            float push = beat == Beat.Pierce ? Mathf.SmoothStep(0,1,elapsed/LockTime) :
                beat == Beat.Freeze ? 1f : 1f-Mathf.SmoothStep(0,1,elapsed/RecoilTime);
            var shot = motor.view.transform;
            shot.position = Vector3.MoveTowards(shot.position, corePoint, push*.55f);
        }

        public bool TryInput()
        {
            bool execute = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
            bool slash = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && Cursor.lockState == CursorLockMode.Locked;
            if (Active || motor.Dodging || boss.State != WardenState.Exposed || !boss.InExecutionRange ||
                (!execute && !slash)) return false;
            start = transform.position;
            bossStart = boss.transform.position;
            corePoint = boss.core.transform.position;
            away = Vector3.ProjectOnPlane(start - bossStart, Vector3.up).normalized;
            if (away.sqrMagnitude < .01f) away = -transform.forward;
            // Keep the player silhouette outside the core while the lance penetrates it.
            contact = corePoint + away * 1.3f;
            contact.y = start.y;
            landing = bossStart + away * boss.tuning.recoilDistance;
            landing.y = start.y;
            Physics.IgnoreCollision(body, boss.ward.hurtbox, true);
            transform.rotation = Quaternion.LookRotation(-away);
            motor.ScriptedMotion = true;
            motor.view.framing.Strike(boss.ward.hurtbox, LockTime + FreezeTime + RecoilTime);
            motor.synth.Play(CombatSound.ExecutionCharge);
            motor.clock.SetExecutionSlow(true);
            beat = Beat.Pierce;
            elapsed = particleCredit = 0f;
            lance.enabled = true;
            return true;
        }

        void Update()
        {
            if (!Active || TimeManager.GameplaySuspended || motor.clock.HitStopped) return;
            float dt = Time.unscaledDeltaTime;
            if (beat == Beat.Freeze)
            {
                beat = Beat.Rupture;
                elapsed = 0f;
                boss.CompleteExecution();
                lance.enabled = false;
                foreach (var arc in arcs) arc.enabled = false;
                foreach (var wave in waves) { wave.transform.position = corePoint; wave.enabled = true; }
                for (int i=0; i<52; i++) Emit(corePoint, Random.onUnitSphere*Random.Range(3f,10f), .38f);
            }
            elapsed += dt;
            if (beat == Beat.Pierce)
            {
                float thrust = Mathf.SmoothStep(0, 1, elapsed/.29f);
                body.Move(Vector3.Lerp(start, contact, thrust)-transform.position);
                Vector3 hilt = transform.position + Vector3.up + transform.right*.24f;
                Vector3 tip = Vector3.Lerp(hilt-away*.35f, corePoint-away*.65f, thrust);
                lance.SetPosition(0,hilt);
                lance.SetPosition(1,tip);
                if (thrust >= 1f)
                {
                    if (Vector3.Distance(transform.position,contact)>body.radius) { motor.view.framing.CancelStrike(); Finish(); return; }
                    Charge(dt);
                }
                if (elapsed >= LockTime)
                {
                    beat = Beat.Freeze;
                    motor.clock.SetExecutionSlow(false);
                    motor.clock.ContactPause(FreezeTime);
                }
                return;
            }
            float t = Mathf.Clamp01(elapsed/RecoilTime);
            float ease = 1f - (1f-t)*(1f-t);
            body.Move(Vector3.Lerp(contact,landing,ease)-transform.position);
            boss.mechanism.ExecutionPush(bossStart-away*(.75f*ease));
            for (int i=0; i<waves.Length; i++)
            {
                float growth = Mathf.Clamp01((t-i*.08f)*1.5f);
                waves[i].transform.localScale = Vector3.one*Mathf.Lerp(.15f,5.8f-i*.65f,1f-(1f-growth)*(1f-growth));
                waves[i].widthMultiplier = (1f-growth)*.22f;
            }
            if (t >= 1f) Finish();
        }

        void Charge(float dt)
        {
            for (int i=0; i<arcs.Length; i++)
            {
                var arc = arcs[i];
                arc.enabled = true;
                float spin = i*2.1f + elapsed*17f;
                Vector3 radial = (transform.right*Mathf.Cos(spin) + Vector3.up*Mathf.Sin(spin))*.97f;
                for (int j=0; j<arc.positionCount; j++)
                {
                    float t = (float)j/(arc.positionCount-1);
                    Vector3 jitter = Random.insideUnitSphere * (.18f*Mathf.Sin(t*Mathf.PI));
                    arc.SetPosition(j, corePoint + radial*t + jitter);
                }
            }
            particleCredit += dt*Mathf.Lerp(90f,190f,elapsed/LockTime);
            while (particleCredit >= 1f)
            {
                particleCredit--;
                Vector3 offset = Random.onUnitSphere*1.35f;
                Emit(corePoint+offset,-offset/.18f,.18f);
            }
        }

        void Emit(Vector3 position, Vector3 velocity, float life)
        {
            motes.Emit(new ParticleSystem.EmitParams { position=position, velocity=velocity,
                startLifetime=life, startSize=Random.Range(.04f,.12f) },1);
        }

        void Finish()
        {
            bool detonated = beat == Beat.Rupture;
            motor.clock.SetExecutionSlow(false);
            beat = Beat.Ready;
            lance.enabled = false;
            foreach (var arc in arcs) arc.enabled = false;
            foreach (var wave in waves) wave.enabled = false;
            if (boss.ward.hurtbox.enabled) Physics.IgnoreCollision(body,boss.ward.hurtbox,false);
            motor.ScriptedMotion = false;
            if (detonated) boss.EndExecutionRecovery();
        }

        void OnDisable() { if (Active && motor) Finish(); }
    }
}
