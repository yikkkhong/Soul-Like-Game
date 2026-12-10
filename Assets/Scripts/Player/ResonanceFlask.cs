using UnityEngine;

namespace Soul
{
    [RequireComponent(typeof(CoreVitals))]
    public sealed class ResonanceFlask : MonoBehaviour
    {
        [Min(1)] public int capacity = 3;
        [Range(0f, 1f)] public float healFraction = .4f;
        [Min(.01f)] public float channelSeconds = .85f;
        [Min(0)] public float healAt = .65f;
        [Range(0,1)] public float walkMultiplier = .45f;
        public Renderer crown;
        public bool Channeling { get; private set; }
        float sipTime;
        bool released;
        CoreBlade blade;
        Transform[] pieces;
        Quaternion[] restAngles;
        Vector3[] restPositions;
        LineRenderer ring;
        MaterialPropertyBlock original, glow;
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        public ParticleSystem burst;
        public ProceduralAudioManager audioManager;
        public event System.Action Drank;
        public event System.Action<int> ChargesChanged;
        public int Charges { get; private set; }
        CoreVitals vitals;

        void Awake()
        {
            vitals = GetComponent<CoreVitals>();
            blade = GetComponent<CoreBlade>();
            original = new MaterialPropertyBlock();
            glow = new MaterialPropertyBlock();
            var meshes = new System.Collections.Generic.List<Transform>();
            foreach (var skin in GetComponentsInChildren<MeshRenderer>())
                if (skin.transform.parent == transform) meshes.Add(skin.transform);
            pieces = meshes.ToArray();
            restPositions = new Vector3[pieces.Length];
            restAngles = new Quaternion[pieces.Length];
            for (int i=0;i<pieces.Length;i++)
            {
                restPositions[i]=pieces[i].localPosition;
                restAngles[i]=pieces[i].localRotation;
            }
            if (crown)
            {
                var go = new GameObject("Flask charge ring");
                go.transform.SetParent(transform,false);
                ring=go.AddComponent<LineRenderer>();
                ring.sharedMaterial=blade ? blade.impact.gold : crown.sharedMaterial;
                ring.loop=true;
                ring.useWorldSpace=false;
                ring.positionCount=48;
                for (int i=0;i<48;i++)
                {
                    float angle=i*Mathf.PI/24f;
                    ring.SetPosition(i,new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle)));
                }
                ring.enabled=false;
            }
            Refill();
        }

        public void Refill()
        {
            Charges = capacity;
            ChargesChanged?.Invoke(Charges);
        }

        public void Drink()
        {
            if (Channeling || TimeManager.GameplaySuspended || Charges <= 0 ||
                vitals.Health <= 0f || vitals.Health >= vitals.tuning.health) return;
            if (blade && (blade.Swinging || blade.motor.Dodging || blade.shield.Holding)) return;
            Channeling = true;
            sipTime = 0f;
            released = false;
            Charges--;
            ChargesChanged?.Invoke(Charges);
            if (crown) crown.GetPropertyBlock(original);
            Drank?.Invoke();
        }

        void Update()
        {
            if (!Channeling || TimeManager.GameplaySuspended) return;
            if (vitals.Health <= 0f) { CancelDrink(); return; }
            sipTime += Time.deltaTime;
            float release = Mathf.Clamp(healAt, .01f, channelSeconds);
            float t = Mathf.Clamp01(sipTime / release);
            if (crown)
            {
                crown.GetPropertyBlock(glow);
                float pulse = .5f + .5f*Mathf.Cos(sipTime*26f);
                glow.SetColor(Emission, Color.Lerp(new Color(5f,2f,.12f), new Color(.2f,4f,5f), pulse) * (1f+t));
                crown.SetPropertyBlock(glow);
            }
            if (!released && sipTime >= release)
            {
                released = true;
                vitals.Heal(vitals.tuning.health * healFraction);
                if (burst) burst.Emit(28);
                if (audioManager) audioManager.PlayFlaskChime();
            }
            if (sipTime >= channelSeconds) CancelDrink();
        }

        void LateUpdate()
        {
            if (!Channeling || TimeManager.GameplaySuspended) return;
            float release=Mathf.Clamp(healAt,.01f,channelSeconds);
            float gather=Mathf.Clamp01(sipTime/release);
            float releaseT=Mathf.InverseLerp(release,channelSeconds,sipTime);
            var lean=Quaternion.Euler(-18f*Mathf.SmoothStep(0,1,sipTime/.19f)*(1f-releaseT),0,0);
            for (int i=0;i<pieces.Length;i++)
                pieces[i].SetLocalPositionAndRotation(Vector3.up+lean*(restPositions[i]-Vector3.up),lean*restAngles[i]);
            if (!ring) return;
            ring.enabled=true;
            ring.transform.position=crown.bounds.center;
            ring.transform.localRotation=Quaternion.Euler(24,0,0);
            float radius=released ? Mathf.Lerp(.14f,1.65f,releaseT) : Mathf.Lerp(1.35f,.14f,gather);
            ring.transform.localScale=Vector3.one*radius;
            ring.widthMultiplier=.085f*(1f-releaseT);
            if (blade) ring.sharedMaterial=released ? blade.impact.cyan : blade.impact.gold;
        }

        public void CancelDrink()
        {
            if (!Channeling) return;
            Channeling = false;
            if (ring) ring.enabled=false;
            for (int i=0;i<pieces.Length;i++) pieces[i].SetLocalPositionAndRotation(restPositions[i],restAngles[i]);
            if (crown) crown.SetPropertyBlock(original.isEmpty ? null : original);
        }

        void OnDisable() => CancelDrink();
    }
}
