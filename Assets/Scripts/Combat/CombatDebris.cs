using UnityEngine;
namespace Soul
{
    public sealed class CombatDebris : MonoBehaviour
    {
        public WardEmitter source;
        public ResonanceCube[] pool;
        const int Capacity=6;
        void Start()
        {
            for(int i=2;i<pool.Length;i++) pool[i].Store();
        }
        public void Scatter()
        {
            int remaining=Random.Range(2,4);
            for(int i=0;i<Mathf.Min(Capacity,pool.Length) && remaining>0;i++)
            {
                if(!pool[i].Spent) continue;
                for(int attempt=0;attempt<16;attempt++)
                {
                    Vector3 radial=Quaternion.AngleAxis(Random.Range(0f,360f),Vector3.up)*Vector3.forward;
                    Vector3 pos=source.transform.position+radial*Random.Range(source.settings.dropInner,Mathf.Max(source.settings.dropInner,source.settings.dropOuter));
                    if(Mathf.Abs(pos.x)>9 || Mathf.Abs(pos.z)>22) continue;
                    pos.y=.65f;
                    if(Physics.CheckSphere(pos,.46f,~0,QueryTriggerInteraction.Ignore)) continue;
                    pool[i].Eject(pos,Vector3.up*source.settings.dropLift + radial*.85f);
                    remaining--;
                    break;
                }
            }
        }
    }
}
