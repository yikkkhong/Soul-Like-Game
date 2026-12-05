using UnityEngine;
using UnityEngine.Rendering;
namespace Soul
{
    public sealed class WardenHitReaction : MonoBehaviour
    {
        public ThresholdWarden boss;
        public Transform ringCarrier;
        public Material whiteHot;
        MeshFilter[] surfaces;
        RenderParams flash;
        float until = -1f;
        Vector3 kick;
        void Awake()
        {
            surfaces = boss.mechanism.housing.GetComponentsInChildren<MeshFilter>();
            flash = new RenderParams(whiteHot) { shadowCastingMode=ShadowCastingMode.Off, receiveShadows=false };
        }
        public void Hit(Vector3 point,Vector3 incoming)
        {
            var t=boss.ward.player.impact.settings;
            until=TimeManager.GameTime+t.bossFlashTime;
            kick=ringCarrier.parent.InverseTransformDirection(incoming.normalized)*t.armorKick;
            var particles=boss.ward.player.impact.shards;
            for(int i=0;i<t.meleeSparks;i++)
            {
                Vector3 scatter=(-incoming.normalized + Random.insideUnitSphere*.72f).normalized;
                var spark=new ParticleSystem.EmitParams { position=point, velocity=scatter*t.fragmentSpeed*Random.Range(.8f,1.7f),
                    startSize=t.fragmentSize*.7f,startLifetime=t.fragmentLifetime*.75f };
                particles.Emit(spark,1);
            }
        }
        void LateUpdate()
        {
            if (TimeManager.GameplaySuspended) return;
            float left=until-TimeManager.GameTime;
            if(left<=0) { ringCarrier.localPosition=Vector3.zero; return; }
            float t=1f-left/boss.ward.player.impact.settings.bossFlashTime;
            ringCarrier.localPosition=kick*(Mathf.Cos(t*Mathf.PI*2f)*(1f-t));
            foreach(var surface in surfaces)
            {
                if(!surface.gameObject.activeInHierarchy) continue;
                var matrix=surface.transform.localToWorldMatrix*Matrix4x4.Scale(Vector3.one*1.008f);
                Graphics.RenderMesh(flash,surface.sharedMesh,0,matrix);
            }
        }
    }
}
