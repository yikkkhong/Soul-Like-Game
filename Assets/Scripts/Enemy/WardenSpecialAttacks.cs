using UnityEngine;
namespace Soul
{
    public sealed partial class ThresholdWarden
    {
        sealed class RailBlade
        {
            public Transform part;
            public Renderer face;
            public Material skin;
            public Vector3 local,scale,start,launch,end;
            public Quaternion rotation, direction;
            public bool fired,contact;
        }
        readonly RailBlade[] rails=new RailBlade[4];
        bool deployed,railRolled;
        float nextRail,nextPunish,elapsed;
        LineRenderer circuit;
        CharacterController railTarget;
        public bool IsRailBlade(Transform part)
        {
            if(deployed) foreach(var blade in rails) if(blade.part==part) return true;
            return false;
        }
        ResonanceFlask flask;
        void PrepareSpecialAttacks()
        {
            flask = ward.player.GetComponent<ResonanceFlask>();
            for (int i = 0; i < rails.Length; i++)
            {
                var part = outerRing.GetChild(i * outerRing.childCount / rails.Length);
                rails[i] = new RailBlade { part = part, face = part.GetComponentInChildren<MeshRenderer>() };
            }
            var go=new GameObject("Armor charging circuit");
            go.transform.SetParent(transform,false);
            circuit=go.AddComponent<LineRenderer>();
            circuit.loop=true; circuit.useWorldSpace=true; circuit.sharedMaterial=exposedGold;
            circuit.positionCount=16;
            circuit.enabled = false;
        }

        void OnEnable()
        {
            if (flask) flask.Drank += ReadFlask;
            ward.player.shield.PullStarted += ReadOpening;
            ward.player.motor.DodgeFinished += ReadOpening;
        }

        void OnDisable()
        {
            if (flask) flask.Drank -= ReadFlask;
            ward.player.shield.PullStarted -= ReadOpening;
            ward.player.motor.DodgeFinished -= ReadOpening;
            DockBlades();
            if (State == WardenState.CrimsonFlight) cadence.orbs[0].End();
        }

        void ReadOpening() => TryPunish(tuning.punishChance);
        void ReadFlask() => TryPunish(tuning.flaskPunishChance);

        void TryPunish(float chance)
        {
            if (State != WardenState.Recovery || Exhausted || Execution.Active || ward.player.vitals.Health <= 0 ||
                lastAttack == WardenState.CrimsonCue || Time.time < nextPunish ||
                mechanism.Range < tuning.closeRange || Random.value >= chance) return;

            State = lastAttack = WardenState.CrimsonCue;
            nextPunish = Time.time + tuning.punishCooldown;
            if (PhaseTwo) attacksSinceSaw++;
            timer = cueLength = tuning.punishTell * Pace;
            core.sharedMaterial = cadence.orbs[0].CrimsonMaterial;
            if (ward.player.impact.synth) ward.player.impact.synth.Play(CombatSound.Warning);
        }


        bool TryStartRail(float range)
        {
            if(railRolled || range>tuning.railRange || Time.time<nextRail || lastAttack==WardenState.RailCue) return false;
            railRolled=true;
            if(Random.value>=tuning.railChance) return false;
            nextRail=Time.time+tuning.railCooldown;
            if(PhaseTwo) attacksSinceSaw++;
            State=lastAttack=WardenState.RailCue;
            timer=cueLength=tuning.railTell;
            railTarget=ward.player.Body;
            Vector3 aim=PlayerCenter-transform.position;
            var frame=Quaternion.LookRotation(aim.sqrMagnitude>.001f ? aim : -mechanism.housing.forward);
            for(int i=0;i<rails.Length;i++)
            {
                var r=rails[i];
                r.local=r.part.localPosition; r.rotation=r.part.localRotation; r.scale=r.part.localScale;
                r.skin=r.face.sharedMaterial; r.face.sharedMaterial=exposedGold;
                r.start=r.part.position;
                float angle=i*Mathf.PI*.5f;
                var offset=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle)*.85f,0)*tuning.railSpacing;
                r.launch=transform.position+frame*(Vector3.forward*1.55f+offset);
                var delta=PlayerCenter-r.launch;
                var heading=delta.sqrMagnitude>.001f ? delta.normalized : frame*Vector3.forward;
                r.end=r.launch+heading*tuning.railDistance;
                foreach(var hit in Physics.RaycastAll(r.launch,heading,tuning.railDistance,~0,QueryTriggerInteraction.Ignore))
                {
                    if(hit.collider==ward.hurtbox || hit.collider.transform.IsChildOf(ward.player.transform)) continue;
                    if(hit.distance<Vector3.Distance(r.launch,r.end)) r.end=hit.point;
                }
                r.direction=Quaternion.LookRotation(heading)*Quaternion.Euler(0,-90,0);
                r.contact=r.fired=false;
            }
            circuit.enabled=deployed=true;
            core.sharedMaterial=exposedGold;
            if(ward.player.impact.synth) ward.player.impact.synth.Play(CombatSound.Ignition);
            return true;
        }

        void DockBlades()
        {
            if(!deployed) return;
            deployed=circuit.enabled=false;
            foreach(var r in rails)
            {
                r.part.SetLocalPositionAndRotation(r.local,r.rotation);
                r.part.localScale=r.scale;
                r.face.sharedMaterial=r.skin;
            }
        }

        bool UpdateSpecialAttack(float dt)
        {
            switch (State)
            {
                case WardenState.CrimsonCue:
                    mechanism.Pose(State,dt);
                    timer -= dt;
                    core.transform.localScale = chargeSize*(1+Mathf.Clamp01(1-timer/cueLength));
                    if (timer <= 0)
                    {
                        cadence.orbs[0].Fire(core.transform.position,PlayerCenter,true);
                        State = WardenState.CrimsonFlight;
                    }
                    return true;
                case WardenState.CrimsonFlight:
                    if (!cadence.orbs[0].InFlight) Recover();
                    return true;
                case WardenState.RailCue:
                    timer=Mathf.Max(0,timer-dt);
                    float t=Mathf.SmoothStep(0,1,(1-timer/cueLength)*1.45f);
                    foreach(var r in rails)
                    {
                        r.part.position=Vector3.Lerp(r.start,r.launch,t);
                        r.part.rotation=Quaternion.Slerp(outerRing.rotation*r.rotation,r.direction,t);
                        r.part.localScale=Vector3.Lerp(r.scale,new Vector3(2.1f,.55f,.65f),t);
                    }
                    for(int i=0;i<16;i++)
                    {
                        int index=i/4, sub=i%4;
                        var pt=Vector3.Lerp(rails[index].part.position,rails[(index+1)%4].part.position,sub*.25f);
                        if(sub!=0) pt+=Vector3.up*(.12f*Mathf.Sin(i*7+Time.time*67));
                        circuit.SetPosition(i,pt);
                    }
                    circuit.widthMultiplier=.045f+.035f*t;
                    if(timer<=0) { State=WardenState.RailVolley; elapsed=0; circuit.enabled=false; }
                    return true;
                case WardenState.RailVolley:
                    elapsed+=dt;
                    bool done=true;
                    for(int i=0;i<rails.Length;i++)
                    {
                        var r=rails[i];
                        float age=elapsed-i*tuning.railInterval*Pace;
                        if(age<0) { done=false; continue; }
                        if(!r.fired)
                        {
                            r.fired=true;
                            if(ward.player.impact.synth) ward.player.impact.synth.Play(CombatSound.Pierce);
                        }
                        Vector3 before=r.part.position;
                        r.part.position=Vector3.MoveTowards(r.launch,r.end,age*tuning.railSpeed/Pace);
                        if(r.part.position!=r.end) done=false;
                        if(!r.contact && before!=r.part.position)
                        {
                            Vector3 travel=r.part.position-before;
                            float along=Mathf.Clamp01(Vector3.Dot(railTarget.bounds.center-before,travel)/travel.sqrMagnitude);
                            Vector3 near=before+travel*along,point=railTarget.ClosestPoint(near);
                            if(Vector3.Distance(near,point)<=tuning.railRadius)
                            {
                                r.contact=true;
                                if(!ward.player.vitals.Invulnerable && ward.player.Receive(point,tuning.railDamage)==GuardResult.Reflected)
                                {
                                    ward.Hit(tuning.railParryPosture,WardStrike.Reflection,point,-travel.normalized);
                                    if(State!=WardenState.RailVolley) return true;
                                }
                            }
                        }
                    }
                    if(done){ State=WardenState.RailRecall;timer=cueLength=tuning.railRecall; }
                    return true;
                case WardenState.RailRecall:
                    timer=Mathf.Max(0,timer-dt);
                    float back=Mathf.SmoothStep(0,1,1-timer/cueLength);
                    foreach(var r in rails)
                    {
                        r.part.position=Vector3.Lerp(r.end,outerRing.TransformPoint(r.local),back);
                        r.part.rotation=Quaternion.Slerp(r.direction,outerRing.rotation*r.rotation,back);
                        r.part.localScale=Vector3.Lerp(new Vector3(2.1f,.55f,.65f),r.scale,back);
                    }
                    if(timer<=0) Recover();
                    return true;
                default:return false;
            }
        }
    }
}
