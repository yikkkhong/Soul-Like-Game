using UnityEngine;

namespace Soul
{
    public sealed partial class CoreBlade
    {
        Transform[] pieces;
        Vector3[] restPositions;
        Quaternion[] restAngles;
        LineRenderer accent;
        Material bladeMaterial, white;
        float guardWidth;
        AnimationCurve guardProfile;
        readonly AnimationCurve crescent = new AnimationCurve(new Keyframe(0,.015f),
            new Keyframe(.46f,.34f),new Keyframe(1,.015f));
        readonly Vector3[] arc = new Vector3[25];

        void PrepareVisuals()
        {
            var skins=GetComponentsInChildren<MeshRenderer>();
            var parts=new System.Collections.Generic.List<Transform>();
            foreach(var skin in skins)
                if(skin.transform.parent==transform) parts.Add(skin.transform);
            pieces=parts.ToArray();
            restPositions=new Vector3[pieces.Length];
            restAngles=new Quaternion[pieces.Length];
            for(int i=0;i<pieces.Length;i++)
            {
                restPositions[i]=pieces[i].localPosition;
                restAngles[i]=pieces[i].localRotation;
            }
            guardProfile=edge.widthCurve;
            guardWidth=edge.widthMultiplier;
            bladeMaterial=edge.sharedMaterial;
            white=opponent.boss && opponent.boss.hitReaction ? opponent.boss.hitReaction.whiteHot : bladeMaterial;
            var go=new GameObject("Secondary melee arc");
            go.transform.SetParent(transform,false);
            accent=go.AddComponent<LineRenderer>();
            accent.useWorldSpace=true;
            accent.positionCount=arc.Length;
            accent.widthCurve=crescent;
            accent.sharedMaterial=white;
            accent.enabled=false;
            edge.positionCount=arc.Length;
        }

        void RestoreVisuals()
        {
            if (!accent) return;
            for(int i=0;i<pieces.Length;i++)
                pieces[i].SetLocalPositionAndRotation(restPositions[i],restAngles[i]);
            accent.enabled=edge.enabled=false;
            edge.widthCurve=guardProfile;
            edge.widthMultiplier=guardWidth;
            edge.sharedMaterial=bladeMaterial;
        }

        TrailRenderer[] rollTrails;
        bool rolling;
        void BeginRoll()
        {
            ResetCombo();
            rolling=true;
            if (rollTrails==null)
            {
                rollTrails=new TrailRenderer[2];
                for(int i=0;i<2;i++)
                {
                    var go=new GameObject("Dodge wake");
                    go.transform.SetParent(pieces.Length>0 ? pieces[0] : transform,false);
                    go.transform.localPosition=new Vector3(i==0 ? -.4f : .4f,.1f,0);
                    var trail=rollTrails[i]=go.AddComponent<TrailRenderer>();
                    trail.sharedMaterial=i==0 ? white : impact.cyan;
                    trail.startWidth=.18f; trail.endWidth=0;
                    trail.minVertexDistance=.025f;
                }
            }
            foreach(var trail in rollTrails)
            {
                trail.time=vitals.tuning.dashTrailSeconds;
                trail.Clear(); trail.emitting=true;
            }
        }

        void LateUpdate()
        {
            if (TimeManager.GameplaySuspended) return;
            if (!rolling) return;
            if (!motor.Dodging || !motor.enabled || motor.ScriptedMotion) { EndRoll(); return; }
            float t=motor.DodgeProgress, lift=Mathf.Sin(Mathf.PI*t);
            var frame=Quaternion.Inverse(transform.rotation)*Quaternion.LookRotation(motor.DodgeHeading);
            var pose=frame*Quaternion.Euler(vitals.tuning.divePitch*lift,0,360*t)*Quaternion.Inverse(frame);
            for(int i=0;i<pieces.Length;i++)
                pieces[i].SetLocalPositionAndRotation(Vector3.up*(1+vitals.tuning.rollLift*lift)+pose*(restPositions[i]-Vector3.up),pose*restAngles[i]);
        }

        void EndRoll()
        {
            if(!rolling) return;
            rolling=false;
            foreach(var trail in rollTrails) trail.emitting=false;
            RestoreVisuals();
        }

        void DrawGuard(bool visible)
        {
            edge.enabled=visible;
            if (!visible) return;
            var facing=Quaternion.Euler(0,motor.view.transform.eulerAngles.y,0);
            for(int i=0;i<arc.Length;i++)
            {
                float angle=Tuning.slashArc*((float)i/(arc.Length-1)-.5f);
                arc[i]=transform.position+Vector3.up+facing*Quaternion.Euler(0,angle,0)*Vector3.forward*Tuning.orbitCenter.magnitude;
            }
            edge.SetPositions(arc);
        }

        void PoseSwing(float p)
        {
            float beat=Mathf.Sin(Mathf.PI*p);
            float yaw=swing==3 ? 360*Mathf.SmoothStep(0,1,p) : (swing==1 ? -35 : swing==4 ? 46 : 22)*beat;
            float pitch=swing==5 ? Mathf.Sin(2*Mathf.PI*p)*-37 : (swing==2 ? -19 : 12)*beat;
            float roll=(swing==1 ? -30 : swing==2 ? 25 : swing==4 ? -38 : 10)*beat;
            float lift=(swing==2 ? .36f : swing==5 ? .24f : .05f)*beat;
            Vector3 pivot=Vector3.up;
            var frame=Quaternion.Inverse(transform.rotation)*sweep;
            var pose=frame*Quaternion.Euler(pitch,yaw,roll)*Quaternion.Inverse(frame);
            for(int i=0;i<pieces.Length;i++)
                pieces[i].SetLocalPositionAndRotation(pivot+Vector3.up*lift+pose*(restPositions[i]-pivot),pose*restAngles[i]);

            edge.enabled=true;
            edge.widthCurve=crescent;
            edge.widthMultiplier=swing==5 ? 1.85f : 1f;
            edge.sharedMaterial=swing==5 ? white : impact.cyan;
            accent.enabled=swing>=3;
            accent.widthMultiplier=swing==5 ? 1.5f : .73f;
            WriteSlash(edge,p,false);
            if(accent.enabled) WriteSlash(accent,p,true);
        }

        void WriteSlash(LineRenderer line,float p,bool second)
        {
            float span=Tuning.slashArc;
            for(int i=0;i<arc.Length;i++)
            {
                float u=(float)i/(arc.Length-1);
                float t=Mathf.Clamp01(p+(u-.5f)*.58f);
                float angle=Mathf.Lerp(span*.64f,-span*.64f,t);
                float lift=0, radius=Reach;
                if(swing==2) { angle=-angle; lift=Mathf.Lerp(-.56f,1.12f,t); }
                if(swing==3) { angle=360*(p+(u-.5f)*.29f)+(second ? 180 : 0); lift=second ? .2f : -.09f; }
                if(swing==4) { angle*=second ? -1 : 1; lift=Mathf.Lerp(.96f,-.65f,t); }
                if(swing==5 && !second)
                {
                    float elevation=Mathf.Lerp(100,-14,t)*Mathf.Deg2Rad;
                    radius=Reach*Mathf.Cos(elevation);
                    lift=Reach*Mathf.Sin(elevation);
                    angle=8*(1-t);
                }
                if(swing==5 && second)
                {
                    float wave=Mathf.InverseLerp(.43f,1,p);
                    line.enabled=wave>0;
                    angle=span*1.15f*(u-.5f);
                    radius=Reach*Mathf.Lerp(.28f,1,wave);
                    lift=-.78f+.18f*Mathf.Sin(u*Mathf.PI);
                }
                arc[i]=transform.position+Vector3.up*(1+lift)+sweep*Quaternion.Euler(0,angle,0)*Vector3.forward*radius;
            }
            line.SetPositions(arc);
        }
    }
}
