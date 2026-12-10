using UnityEngine;
namespace Soul
{
    public sealed partial class WardenMechanism : MonoBehaviour
    {
        public ThresholdWarden boss;
        public Transform housing;
        public Renderer[] lamps;
        Material[] resting;
        Quaternion[] mountRest;
        Quaternion innerRest, outerRest;
        Vector3 innerSize, outerSize;
        Vector3 travelHeading, destination;
        float floorY, side = 1, spin;
        bool contacted;
        WardenSettings T => boss.tuning;
        Transform Outer => boss.outerRing;
        Transform Inner => boss.ward.rotor.transform;
        Vector3 Player => boss.ward.player.transform.position;
        Vector3 Flat(Vector3 v) { v.y=0; return v; }
        public float Range => Flat(Player-transform.position).magnitude;

        void Awake()
        {
            housingRest = housing.localPosition;
            innerPosition = Inner.localPosition;
            outerPosition = Outer.localPosition;
            mountPositions = new Vector3[Outer.childCount];
            for (int i=0; i<mountPositions.Length; i++) mountPositions[i] = Outer.GetChild(i).localPosition;
            floorY=transform.position.y;
            innerRest=Inner.localRotation; outerRest=Outer.localRotation;
            innerSize=Inner.localScale; outerSize=Outer.localScale;
            resting=new Material[lamps.Length];
            for(int i=0;i<lamps.Length;i++) resting[i]=lamps[i].sharedMaterial;
            mountRest=new Quaternion[Outer.childCount];
            for(int i=0;i<mountRest.Length;i++) mountRest[i]=Outer.GetChild(i).localRotation;
        }

        void Start()
        {
            BuildSmoke();
            unbound = housing.gameObject.AddComponent<UnboundArmor>();
            unbound.Build(boss);
        }

        internal UnboundArmor Armor => unbound;

        public void ExecutionPush(Vector3 position) => transform.position = ClampArena(position);

        Vector3 ClampArena(Vector3 pos)
        {
            pos.x=Mathf.Clamp(pos.x,-T.arenaHalfSize.x,T.arenaHalfSize.x);
            pos.z=Mathf.Clamp(pos.z,-T.arenaHalfSize.y,T.arenaHalfSize.y);
            return pos;
        }

        public void Glide(float radialBias,float dt)
        {
            Vector3 toward=Flat(Player-transform.position).normalized;
            Vector3 lateral=Vector3.Cross(Vector3.up,toward)*side;
            Vector3 step=lateral*T.glideSpeed + toward*(radialBias*T.approachSpeed);
            Vector3 next=transform.position+step*dt*boss.MovementScale*(boss.PhaseTwo ? T.glideMultiplier : 1f);
            if ((ClampArena(next)-next).sqrMagnitude>.000001f) side=-side;
            transform.position=ClampArena(next);
            Pose(WardenState.Recovery,dt);
        }

        public void Begin(WardenState attack)
        {
            side=-side;
            travelHeading=Flat(Player-transform.position).normalized;
            destination=ClampArena(transform.position+travelHeading*Mathf.Min(T.lungeReach,Mathf.Max(0,Range-1.25f)));
            contacted=false;
            Material signal=attack==WardenState.SlamCue?boss.slamRed:attack==WardenState.LungeCue?boss.exposedGold:boss.ward.player.impact.cyan;
            for(int i=0;i<lamps.Length;i++) lamps[i].sharedMaterial=signal;
            if(attack==WardenState.LungeCue && boss.ward.player.impact.synth)
                boss.ward.player.impact.synth.Play(CombatSound.Ignition);
        }

        public void Pose(WardenState state,float dt)
        {
            bool dash=state==WardenState.LungeCue || state==WardenState.Lunging;
            bool flat=state==WardenState.SlamCue || state==WardenState.Dropping;
            Vector3 direction=dash?travelHeading:Flat(Player-transform.position).normalized;
            float blend=1-Mathf.Exp(-T.poseResponse*dt);
            if(direction.sqrMagnitude>.001f)
            {
                Quaternion aim=Quaternion.LookRotation(-direction)*Quaternion.Euler(dash?-T.chargeTilt:0,0,state==WardenState.Recovery?side*T.glideBank:0);
                housing.rotation=Quaternion.Slerp(housing.rotation,aim,blend);
            }
            if(!flat) spin=Mathf.Repeat(spin+T.innerSpin*(boss.PhaseTwo?T.phaseTwoSpinScale:1)*dt,360f);
            Inner.localRotation=Quaternion.Slerp(Inner.localRotation,Quaternion.Euler(flat?90:0,0,0)*Quaternion.AngleAxis(spin,Vector3.forward)*innerRest,blend);
            // Integrate the outer angle independently to keep it continuous across inner revolutions.
            if(!flat) outerSpin=Mathf.Repeat(outerSpin+T.outerSpin*(boss.PhaseTwo?T.phaseTwoSpinScale:1)*dt,360f);
            Quaternion tilt=flat?Quaternion.Euler(90,0,0):state==WardenState.Recovery?outerRest:Quaternion.identity;
            Outer.localRotation=Quaternion.Slerp(Outer.localRotation,tilt*Quaternion.AngleAxis(outerSpin,Vector3.forward),blend);
            float spread=(flat?T.slamRingScale:dash?.71f:1f)*(boss.PhaseTwo?T.formationScale:1f);
            Outer.localScale=Vector3.Lerp(Outer.localScale,outerSize*spread,blend);
            Inner.localScale=Vector3.Lerp(Inner.localScale,innerSize*(dash?.76f:1f),blend);
            for(int i=0;i<mountRest.Length;i++)
            {
                Transform mount=Outer.GetChild(i);
                mount.localRotation=Quaternion.Slerp(mount.localRotation,mountRest[i]*Quaternion.Euler(0,dash?-T.thrusterFold:0,0),blend);
            }
            Outer.localPosition=Vector3.Lerp(Outer.localPosition,dash?Vector3.forward*.85f:Vector3.zero,blend);
        }
        float outerSpin;
        float sawAngle, sparkBudget;
        Vector3 sawHeading;
        Vector3 skidVelocity;
        Quaternion sawOuterStart, sawInnerStart;
        float nextSawHit;
        CharacterController sawTarget;

        public void BeginSaw()
        {
            sawHeading = Flat(Player-transform.position).normalized;
            if (sawHeading.sqrMagnitude < .01f) sawHeading = Vector3.forward;
            sawAngle = sparkBudget = 0f;
            sawOuterStart = Outer.rotation;
            sawInnerStart = Inner.rotation;
            nextSawHit = 0f;
            sawTarget = boss.ward.player.Body;
            foreach (var lamp in lamps) lamp.sharedMaterial = boss.slamRed;
        }

        public void PoseSaw(float extension, float rotationSpeed, float dt)
        {
            sawAngle = Mathf.Repeat(sawAngle + rotationSpeed*dt,360f);
            Quaternion horizontal = Quaternion.Euler(90,0,0);
            float blend = 1f-Mathf.Exp(-T.poseResponse*dt);
            // Smooth the tilt, but apply spin directly so a fast disc can't lag behind its target.
            float tilt = boss.State == WardenState.SawCue ? Mathf.SmoothStep(0,1,extension) : 1f;
            Outer.rotation = Quaternion.Slerp(sawOuterStart,horizontal,tilt) * Quaternion.AngleAxis(sawAngle,Vector3.forward);
            Inner.rotation = Quaternion.Slerp(sawInnerStart,horizontal,tilt) * Quaternion.AngleAxis(-sawAngle,Vector3.forward);
            Outer.localScale = Vector3.Lerp(Outer.localScale,Vector3.one,blend);
            Outer.localPosition = Vector3.Lerp(Outer.localPosition,Vector3.zero,blend);
            unbound.SetSawExtension(extension);
        }

        public bool ChaseSaw(float dt, float ramp)
        {
            Vector3 before = transform.position;
            Vector3 toward = Flat(Player-before);
            if (toward.sqrMagnitude > .001f)
            {
                float turn = Vector3.SignedAngle(sawHeading,toward,Vector3.up);
                float limit = T.sawTurnDegrees*dt;
                sawHeading = Quaternion.AngleAxis(Mathf.Clamp(turn,-limit,limit),Vector3.up)*sawHeading;
            }
            skidVelocity = sawHeading*(T.sawSpeed*Mathf.Lerp(.25f,1f,ramp));
            Vector3 intended = before + skidVelocity*dt;
            Vector3 after = ClampArena(intended);
            MoveSaw(before,after);
            EmitSawSparks(dt);
            return Vector3.Dot(Flat(Player-after),sawHeading) < -T.sawOvershoot ||
                (after-before).sqrMagnitude < .2f*(intended-before).sqrMagnitude;
        }

        public void DriftSaw(float dt,float progress,bool relaunch)
        {
            Vector3 before = transform.position;
            float coast = (1f-progress)*(1f-progress);
            MoveSaw(before,ClampArena(before+skidVelocity*(coast*dt)));
            float spin = coast;
            if (relaunch)
            {
                Vector3 aim = Flat(Player-transform.position);
                if (aim.sqrMagnitude > .001f)
                {
                    float turn = Vector3.SignedAngle(sawHeading,aim,Vector3.up);
                    float limit = 270f*dt/T.sawDriftTime;
                    sawHeading = Quaternion.AngleAxis(Mathf.Clamp(turn,-limit,limit),Vector3.up)*sawHeading;
                    housing.rotation = Quaternion.LookRotation(-sawHeading);
                }
                spin = .28f + .72f*Mathf.Abs(2f*progress-1f);
            }
            PoseSaw(1f,T.sawSpinDegrees*spin,dt);
            EmitSawSparks(dt*(1f+3f*coast));
        }

        void MoveSaw(Vector3 before,Vector3 after)
        {
            transform.position = after;
            Vector3 step = after-before;
            Vector3 toward = Flat(Player-before);
            float along = Mathf.Clamp01(Vector3.Dot(toward,step)/Mathf.Max(.000001f,step.sqrMagnitude));
            var bounds = sawTarget.bounds;
            float radius = T.sawRadius + sawTarget.radius;
            if (Time.time >= nextSawHit && bounds.max.y >= 0 && bounds.min.y <= boss.ward.hurtbox.bounds.max.y &&
                Flat(Player-(before+along*step)).sqrMagnitude <= radius*radius)
            {
                if (boss.ward.player.vitals.TryDamage(T.sawDamage,before))
                    nextSawHit = Time.time + 1f;
            }
        }

        public void EmitSawSparks(float dt)
        {
            sparkBudget += T.sawSparksPerSecond * dt;
            while (sparkBudget >= 1f)
            {
                sparkBudget--;
                Vector3 radial = Quaternion.AngleAxis(Random.Range(0f,360f),Vector3.up)*Vector3.forward;
                Vector3 floor = transform.position + radial*(T.sawRadius*.85f);
                floor.y = .08f;
                var spark = new ParticleSystem.EmitParams {
                    position = floor, velocity = Vector3.Cross(Vector3.up,radial)*4f + Vector3.up*Random.Range(1f,3f),
                    startSize = .09f, startLifetime = .28f, startColor = new Color(1,.35f,.05f)
                };
                boss.ward.player.impact.shards.Emit(spark,1);
            }
        }

        public void Rise(float progress)
        {
            var pos=transform.position;pos.y=floorY+T.riseHeight*Mathf.SmoothStep(0,1,progress);transform.position=pos;
        }

        public bool Drop(float dt)
        {
            var pos=transform.position;pos.y=Mathf.MoveTowards(pos.y,floorY,T.dropSpeed*dt);transform.position=pos;
            return pos.y<=floorY;
        }

        public bool Dash(float dt)
        {
            Vector3 before=transform.position;
            Vector3 after=Vector3.MoveTowards(before,destination,T.lungeSpeed*dt*boss.MovementScale*(boss.PhaseTwo?T.phaseTwoBoltSpeedScale:1));
            Vector3 segment=Flat(after-before);
            float along=Mathf.Clamp01(Vector3.Dot(Flat(Player-before),segment)/Mathf.Max(.000001f,segment.sqrMagnitude));
            if(!contacted && Flat(Player-(before+segment*along)).sqrMagnitude<=T.impactRadius*T.impactRadius)
            {
                contacted=true;
                boss.ward.player.vitals.TryDamage(T.lungeDamage,before);
            }
            transform.position=after;
            return (after-destination).sqrMagnitude<.0001f;
        }

        float transformationY;
        UnboundArmor unbound;
        public void Ignite()
        {
            transformationY = transform.position.y;
            // Keep the original crown height. Bury the rounded bottom so the full
            // capsule radius meets the floor when the Warden settles after ignition.
            if (boss.ward.hurtbox is CapsuleCollider capsule)
            {
                float bottom = capsule.center.y - capsule.height*.5f;
                float floorLocal = capsule.transform.InverseTransformPoint(new Vector3(transform.position.x,transform.position.y-floorY,transform.position.z)).y;
                float extra = Mathf.Max(0f,bottom-floorLocal+capsule.radius);
                capsule.height += extra;
                capsule.center -= Vector3.up*(extra*.5f);
            }
            unbound.Activate();
            for (int i=0;i<lamps.Length;i++) lamps[i].sharedMaterial = OverdriveLamp(i);
        }

        Material OverdriveLamp(int index) => index%2==0 ? boss.slamRed : boss.exposedGold;

        public void TransformArmor(float t,float dt)
        {
            unbound.Open(t);
            var pos=transform.position;
            float rise=Mathf.SmoothStep(0,1,t/.60f);
            float settle=Mathf.SmoothStep(0,1,(t-.77f)/.23f);
            pos.y=Mathf.Lerp(Mathf.Lerp(transformationY,floorY+T.overdriveLift,rise),floorY,settle);
            transform.position=pos;
            float speed=T.spinSpeed*Mathf.SmoothStep(.18f,1f,rise);
            Inner.Rotate(Vector3.forward,speed*dt,Space.Self);
            Outer.Rotate(Vector3.forward,-speed*.78f*dt,Space.Self);
            float blend=1f-Mathf.Exp(-T.poseResponse*dt);
            Outer.localScale=Vector3.Lerp(Outer.localScale,outerSize*Mathf.Lerp(1,T.formationScale,rise),blend);
            Outer.localPosition=Vector3.Lerp(Outer.localPosition,Vector3.zero,blend);
            Inner.localScale=Vector3.Lerp(Inner.localScale,innerSize,blend);
            for(int i=0;i<mountRest.Length;i++)
            {
                var mount=Outer.GetChild(i);
                mount.localRotation=Quaternion.Slerp(mount.localRotation,mountRest[i],blend);
            }
        }

        public void ResetSignal()
        {
            for(int i=0;i<lamps.Length;i++) lamps[i].sharedMaterial=boss.PhaseTwo ? OverdriveLamp(i) : resting[i];
            var pos=transform.position;pos.y=floorY;transform.position=pos;
        }
    }
}
