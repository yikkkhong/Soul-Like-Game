using UnityEngine;

namespace Soul
{
    public sealed partial class WardBolt
    {
        GameObject fireEffects;
        ParticleSystem soot, tongues;
        LineRenderer corona, crossRing;
        Material plume;
        Texture2D flameTexture;
        Vector3 normalSize, lastFlame;
        float flameCredit;
        bool burning;
        WardenSettings FireSettings => source.boss.tuning;

        void StartBlackFlame()
        {
            if (!burning) normalSize = skin.transform.localScale;
            burning = true;
            skin.transform.localScale = normalSize*FireSettings.fireballScale;
            corona.enabled = crossRing.enabled = true;
            lastFlame = transform.position;
            flameCredit = 5;
            AnimateFireball();
        }

        void StopBlackFlame()
        {
            if (!burning) return;
            burning = false;
            skin.transform.localScale = normalSize;
            corona.enabled = crossRing.enabled = false;
        }

        void BuildBlackFlame()
        {
            // Keep world-space puffs separate from the bolt pool so reusing or cloning a bolt
            // does not scale, teleport, or duplicate the lingering impact.
            fireEffects = new GameObject("Black-flame effects");
            flameTexture = new Texture2D(32,32,TextureFormat.RGBA32,false);
            flameTexture.wrapMode = TextureWrapMode.Clamp;
            for (int y=0;y<32;y++)
            for (int x=0;x<32;x++)
            {
                float v=(y+.5f)/32f;
                float span=.94f*Mathf.Sqrt(Mathf.Max(0,1-(2*v-1)*(2*v-1)));
                float u=(x+.5f)/16f-1f+.16f*Mathf.Sin(8*v)*v;
                float d=Mathf.Abs(u)/Mathf.Max(.015f,span);
                float opacity=(1-Mathf.SmoothStep(0,1,d))*Mathf.Clamp01(v*10)*Mathf.Clamp01((1-v)*12);
                flameTexture.SetPixel(x,y,new Color(1,1,1,opacity));
            }
            flameTexture.Apply(false,true);
            plume = new Material(Shader.Find("Sprites/Default")) {mainTexture=flameTexture};
            soot = BuildLayer("Soot mantle",1);
            tongues = BuildLayer("Crimson tongues",2);
            var halo=new GameObject("Unstable crimson halo");
            halo.transform.SetParent(fireEffects.transform,false);
            corona=halo.AddComponent<LineRenderer>();
            corona.loop=true;
            corona.useWorldSpace=false;
            corona.positionCount=32;
            corona.sharedMaterial=crimsonFire;
            crossRing=Instantiate(corona,fireEffects.transform);
            corona.enabled = crossRing.enabled = false;
            crossRing.name="Counter-rotating crimson ring";
        }

        ParticleSystem BuildLayer(string label,int order)
        {
            var go=new GameObject(label);
            go.transform.SetParent(fireEffects.transform,false);
            var ps=go.AddComponent<ParticleSystem>();
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.maxParticles=384;
            var emission=ps.emission;
            emission.enabled=false;
            var size=ps.sizeOverLifetime;
            size.enabled=true;
            size.size=new ParticleSystem.MinMaxCurve(1f,new AnimationCurve(
                new Keyframe(0,.66f),new Keyframe(.23f,1),new Keyframe(1,.08f)));
            var color=ps.colorOverLifetime;
            var fade=new Gradient();
            fade.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(.95f,0),new GradientAlphaKey(.86f,.45f),new GradientAlphaKey(0,1)});
            color.color=fade;
            color.enabled=true;
            var renderer=go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial=plume;
            renderer.sortingOrder=order;
            ps.Play();
            return ps;
        }

        static void Puff(ParticleSystem layer,Vector3 position,Vector3 velocity,float size,float life,Color color)
        {
            var p=new ParticleSystem.EmitParams {position=position,velocity=velocity,
                startSize=size,startLifetime=life,startColor=color,rotation=Random.Range(-40f,40f)};
            layer.Emit(p,1);
        }

        void AnimateFireball()
        {
            Vector3 center=transform.position;
            float time=Time.time;
            float radius=.19f*FireSettings.fireballScale;
            var view=source.player.motor.view.transform.rotation;
            float turn=Mathf.Repeat(time*FireSettings.ringSpinSpeed,360);
            corona.transform.SetPositionAndRotation(center,view*Quaternion.Euler(0,0,turn)*Quaternion.Euler(55,0,0));
            crossRing.transform.SetPositionAndRotation(center,view*Quaternion.Euler(0,0,-turn)*Quaternion.Euler(-51,0,0));
            crossRing.widthMultiplier=radius*.16f;
            corona.widthMultiplier=radius*(.14f+.045f*Mathf.Sin(time*37));
            for (int i=0;i<corona.positionCount;i++)
            {
                float a=2*Mathf.PI*i/corona.positionCount;
                float r=radius*(1+.15f*Mathf.Sin(3*a+time*17)+.09f*Mathf.Sin(7*a-time*23));
                var pt=new Vector3(Mathf.Cos(a)*r,Mathf.Sin(a)*r,0);
                corona.SetPosition(i,pt); crossRing.SetPosition(i,pt*1.12f);
            }
            flameCredit+=Time.deltaTime*FireSettings.flameRate;
            int count=Mathf.Min(40,Mathf.FloorToInt(flameCredit));
            flameCredit-=Mathf.Floor(flameCredit);
            for (int i=0;i<count;i++)
            {
                var at=Vector3.Lerp(lastFlame,center,(i+.5f)/count);
                var curl=Random.insideUnitSphere;
                var spark=new ParticleSystem.EmitParams {position=at+curl*radius,velocity=curl*5f-heading*1.7f,
                    startSize=.055f,startLifetime=.18f,startColor=new Color(1,.22f,.08f)};
                source.player.impact.shards.Emit(spark,1);
                Puff(soot,at+curl*radius*.65f,-heading+Vector3.up*.7f,radius*3.6f,.48f,new Color(.065f,.008f,.035f));
                Puff(tongues,at+curl*radius,-heading*2.4f+curl+Vector3.up,radius*2.4f,.30f,new Color(1,.035f,.115f));
            }
            lastFlame=center;
        }

        void EmitImpact(Vector3 point)
        {
            float life=FireSettings.impactFlameLifetime;
            for (int i=0;i<58;i++)
            {
                Vector3 fan=Random.insideUnitSphere;
                fan.y=Mathf.Abs(fan.y);
                var velocity=fan*Random.Range(1.3f,3.5f)+Vector3.up*.45f;
                Puff(soot,point+fan*.23f,velocity*.6f,Random.Range(.85f,1.65f),life*Random.Range(.75f,1.1f),new Color(.09f,.006f,.035f));
                Puff(tongues,point+fan*.18f,velocity,Random.Range(.42f,.93f),life*Random.Range(.45f,.9f),new Color(1,.035f,.08f));
            }
        }

        void DisposeBlackFlame()
        {
            if (fireEffects) Destroy(fireEffects);
            if (plume) Destroy(plume);
            if (flameTexture) Destroy(flameTexture);
        }
    }
}
