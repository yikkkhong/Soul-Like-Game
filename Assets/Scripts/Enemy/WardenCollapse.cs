using UnityEngine;

namespace Soul
{
    public sealed partial class WardenMechanism
    {
        Vector3 housingRest, innerPosition, outerPosition;
        Vector3[] mountPositions;
        bool collapsed;
        float sparkCredit, smokeCredit;
        ParticleSystem smoke;
        Texture2D smokeTexture;
        Material smokeMaterial;

        public void BeginCollapse()
        {
            collapsed = true;
            sparkCredit = 6;
            smokeCredit = 2;
            if (!smoke) BuildSmoke();
            foreach (var lamp in lamps) lamp.sharedMaterial = boss.dormant;
            if (unbound) unbound.SetPowered(false);
        }

        public void UpdateCollapse(float dt)
        {
            float blend = 1f - Mathf.Exp(-4f*dt/T.collapseSeconds);
            var level = Quaternion.Euler(0,housing.eulerAngles.y,0);
            housing.rotation = Quaternion.Slerp(housing.rotation,level,blend);
            var pos = housing.position;
            pos.y += T.collapsedCoreHeight - boss.core.transform.position.y;
            housing.position = Vector3.Lerp(housing.position,pos,blend);
            SettleRing(Outer, T.fallenRingHeight, 1f, blend);
            SettleRing(Inner, T.fallenRingHeight + .16f, -1f, blend);
            Outer.localScale = Vector3.Lerp(Outer.localScale,outerSize*T.exposedRingScale,blend);
            for (int i=0; i<mountPositions.Length; i++)
            {
                var mount = Outer.GetChild(i);
                float tilt = (i%2==0 ? 1f : -1f)*T.armorSlumpDegrees;
                mount.localPosition = Vector3.Lerp(mount.localPosition,mountPositions[i],blend);
                mount.localRotation = Quaternion.Slerp(mount.localRotation,mountRest[i]*Quaternion.Euler(tilt,tilt,0),blend);
            }
            sparkCredit += dt*T.staggerSparksPerSecond;
            smokeCredit += dt*T.staggerSmokePerSecond;
            while (sparkCredit >= 1f)
            {
                sparkCredit--;
                var seam = Outer.GetChild(Random.Range(0,mountPositions.Length)).position;
                var sparks = new ParticleSystem.EmitParams { position=seam,
                    velocity=Random.insideUnitSphere*1.8f + Vector3.up*1.8f,
                    startSize=.065f, startColor=new Color(1,.52f,.12f), startLifetime=.32f };
                boss.ward.player.impact.shards.Emit(sparks,1);
            }
            while (smokeCredit >= 1f)
            {
                smokeCredit--;
                var puff = new ParticleSystem.EmitParams { position=Outer.GetChild(Random.Range(0,mountPositions.Length)).position,
                    velocity=Vector3.up*.85f + Random.insideUnitSphere*.18f };
                smoke.Emit(puff,1);
            }
        }

        void SettleRing(Transform ring,float height,float sideSign,float blend)
        {
            Vector3 center = transform.position + housing.right*(sideSign*.28f);
            center.y = height;
            ring.position = Vector3.Lerp(ring.position,center,blend);
            var rest = Quaternion.Euler(0,housing.eulerAngles.y,0)*Quaternion.Euler(90+sideSign*T.armorSlumpDegrees*.35f,0,0);
            ring.rotation = Quaternion.Slerp(ring.rotation,rest,blend);
        }

        public void RestoreCollapse()
        {
            if (!collapsed) return;
            collapsed = false;
            housing.localPosition = housingRest;
            Inner.SetLocalPositionAndRotation(innerPosition,innerRest);
            Outer.SetLocalPositionAndRotation(outerPosition,outerRest);
            Inner.localScale = innerSize;
            Outer.localScale = outerSize*(boss.PhaseTwo ? T.formationScale : 1f);
            for (int i=0; i<mountPositions.Length; i++)
                Outer.GetChild(i).SetLocalPositionAndRotation(mountPositions[i],mountRest[i]);
            if (unbound) unbound.SetPowered(true);
        }

        void BuildSmoke()
        {
            var emitter = new GameObject("Smoldering armor seams");
            emitter.transform.SetParent(transform,false);
            smoke = emitter.AddComponent<ParticleSystem>();
            smoke.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = smoke.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSize = new ParticleSystem.MinMaxCurve(.45f,.85f);
            main.startLifetime = 1.15f;
            var emission = smoke.emission;
            emission.enabled = false;
            var size = smoke.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f,AnimationCurve.Linear(0,.35f,1,1.5f));
            var fade = smoke.colorOverLifetime;
            var gradient = new Gradient();
            gradient.SetKeys(new[]{new GradientColorKey(Color.gray,0),new GradientColorKey(Color.gray,1)},
                new[]{new GradientAlphaKey(.64f,0),new GradientAlphaKey(0,1)});
            fade.color = gradient;
            fade.enabled = true;
            smokeTexture = new Texture2D(32,32,TextureFormat.RGBA32,false);
            smokeTexture.wrapMode = TextureWrapMode.Clamp;
            for (int y=0; y<32; y++)
                for (int x=0; x<32; x++)
                {
                    float r = new Vector2(x-15.5f,y-15.5f).magnitude/15.5f;
                    smokeTexture.SetPixel(x,y,new Color(.65f,.62f,.60f,1-Mathf.SmoothStep(0,1,r)));
                }
            smokeTexture.Apply(false,true);
            smokeMaterial = new Material(Shader.Find("Sprites/Default")) { mainTexture=smokeTexture };
            smoke.GetComponent<ParticleSystemRenderer>().sharedMaterial = smokeMaterial;
            smoke.Play();
        }

        void OnDestroy()
        {
            if (smokeMaterial) Destroy(smokeMaterial);
            if (smokeTexture) Destroy(smokeTexture);
        }

    }
}
