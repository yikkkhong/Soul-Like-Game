using UnityEngine;

namespace Soul
{
    // Keep the combat mounts in place while the Phase 2 geometry is parked.
    public sealed class UnboundArmor : MonoBehaviour
    {
        ThresholdWarden boss;
        Transform[] mounts;
        Vector3[] offsets;
        Quaternion[] rotations;
        Transform wings;
        Mesh blade;
        Material cinder;
        float opening, angle;
        Transform[] teeth;
        Material hotEdge;
        float extension;
        readonly MeshRenderer[] vanes = new MeshRenderer[6];
        readonly ParticleSystem[] embers = new ParticleSystem[2];
        Material[] litFaces, coldFaces;

        public void Build(ThresholdWarden owner)
        {
            boss = owner;
            int count = boss.outerRing.childCount;
            mounts = new Transform[count];
            offsets = new Vector3[count];
            rotations = new Quaternion[count];
            for (int i = 0; i < count; i++)
            {
                mounts[i] = boss.outerRing.GetChild(i);
                offsets[i] = mounts[i].localPosition;
                rotations[i] = Quaternion.Euler(0, 0, Mathf.Atan2(offsets[i].y, offsets[i].x) * Mathf.Rad2Deg);
            }

            wings = new GameObject("Unbound vanes").transform;
            wings.SetParent(transform, false);
            wings.localPosition = Vector3.forward * .85f;
            blade = MakeBlade();
            cinder = new Material(boss.slamRed);
            cinder.SetColor("_BaseColor", new Color(.28f,.015f,.012f));
            cinder.EnableKeyword("_EMISSION");
            cinder.SetColor("_EmissionColor", new Color(.8f,.018f,.008f));
            litFaces = new[] { boss.slamRed, boss.exposedGold };
            coldFaces = new[] { boss.dormant, boss.dormant };
            int index = 0;
            for (int side = -1; side <= 1; side += 2)
            {
                for (int feather = 0; feather < 3; feather++)
                {
                    var vane = new GameObject("Energy vane").transform;
                    vane.SetParent(wings, false);
                    vane.localPosition = new Vector3(side * .65f, .4f - feather * .30f, .12f * feather);
                    float elevation = 34 - feather * 22;
                    vane.localRotation = Quaternion.AngleAxis(side * elevation, Vector3.forward)
                        * Quaternion.AngleAxis(side == 1 ? 0 : 180, Vector3.up);
                    vane.localScale = new Vector3(3.6f - .48f * feather, .62f - .06f * feather, .29f);
                    vane.gameObject.AddComponent<MeshFilter>().sharedMesh = blade;
                    var renderer = vane.gameObject.AddComponent<MeshRenderer>();
                    renderer.sharedMaterials = litFaces;
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    vanes[index++] = renderer;
                    if (feather == 0) embers[side < 0 ? 0 : 1] = AddEmbers(vane);
                }
            }
            foreach (var light in wings.GetComponentsInChildren<Light>(true)) light.shadows = LightShadows.None;
            BuildTeeth();
            SetSawExtension(0f);
            Open(0f);
            wings.gameObject.SetActive(false);
            enabled = false;
        }

        public void Activate()
        {
            wings.gameObject.SetActive(true);
            foreach (var emitter in embers) emitter.Play();
            enabled = true;
        }

        internal void Preview(bool visible)
        {
            if (visible) wings.gameObject.SetActive(true);
            Open(visible ? 1f : 0f);
            SetSawExtension(visible ? 1f : 0f);
            foreach (var emitter in embers)
            {
                if (visible) emitter.Emit(4);
                else emitter.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            if (!visible) wings.gameObject.SetActive(false);
        }

        // A folded, double-sided lance with a narrow gold cutting edge.
        static Mesh MakeBlade()
        {
            var mesh = new Mesh {name = "Faceted energy blade", subMeshCount = 2};
            mesh.vertices = new[] { Vector3.zero, new Vector3(.30f,.52f,0), Vector3.right,
                new Vector3(.39f,-.42f,0), new Vector3(.34f,.12f,-.55f), new Vector3(.34f,.12f,.55f) };
            mesh.SetTriangles(new[]{0,1,4, 1,2,4, 5,1,0, 5,2,1},0);
            mesh.SetTriangles(new[]{2,3,4, 3,0,4, 5,3,2, 5,0,3},1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        ParticleSystem AddEmbers(Transform tip)
        {
            var go = new GameObject("Wake embers");
            go.transform.SetParent(tip, false);
            go.transform.localPosition = Vector3.right * .86f;
            var sparks = go.AddComponent<ParticleSystem>();
            sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = sparks.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.35f,.72f);
            main.startSize = new ParticleSystem.MinMaxCurve(.035f,.105f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.5f,1.5f);
            main.gravityModifier = -.14f;
            main.maxParticles = 32;
            var emission = sparks.emission;
            emission.rateOverTime = 24;
            var shape = sparks.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = .05f;
            var size = sparks.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0,1,1,0));
            var renderer = sparks.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 1.8f;
            renderer.velocityScale = .08f;
            renderer.sharedMaterial = cinder;
            main.playOnAwake = false;
            var particleLights = sparks.lights;
            particleLights.enabled = false;
            return sparks;
        }

        public void SetPowered(bool powered)
        {
            if (extension > 0f) SetSawExtension(0);
            foreach (var vane in vanes) vane.sharedMaterials = powered ? litFaces : coldFaces;
            foreach (var emitter in embers)
            {
                if (powered) emitter.Play();
                else emitter.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            if (powered) wings.SetLocalPositionAndRotation(Vector3.forward*.85f,Quaternion.identity);
        }

        public void Open(float t)
        {
            opening = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.10f,.83f,t));
            wings.localScale = Vector3.one * Mathf.Max(.001f,opening);
        }

        void BuildTeeth()
        {
            hotEdge = new Material(boss.slamRed);
            hotEdge.EnableKeyword("_EMISSION");
            hotEdge.SetColor("_EmissionColor", new Color(4f,.42f,.025f));
            teeth = new Transform[mounts.Length];
            var faces = new[] {boss.slamRed,hotEdge};
            for (int i=0;i<teeth.Length;i++)
            {
                var tooth = new GameObject("Saw tooth").transform;
                tooth.SetParent(mounts[i],false);
                tooth.gameObject.AddComponent<MeshFilter>().sharedMesh = blade;
                var renderer = tooth.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = faces;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                teeth[i] = tooth;
            }
        }

        public void SetSawExtension(float fraction)
        {
            extension = Mathf.SmoothStep(0,1,fraction);
            for (int i=0;i<teeth.Length;i++)
            {
                teeth[i].localScale = new Vector3(Mathf.Max(.1f,boss.tuning.sawRadius-offsets[i].magnitude), .95f,.52f)*extension;
                teeth[i].gameObject.SetActive(extension > .001f);
            }
        }

        void LateUpdate()
        {
            if (TimeManager.GameplaySuspended) return;
            bool saw = boss.enabled && (boss.State == WardenState.SawCue || boss.State == WardenState.SawChase || boss.State == WardenState.SawDrift);
            if (!saw && extension > 0f) SetSawExtension(0f);
            if (boss.State == WardenState.Defeated)
            {
                wings.gameObject.SetActive(false);
                enabled = false;
                return;
            }
            float dt = boss.PhaseTwo ? Time.deltaTime : Time.unscaledDeltaTime;
            if (boss.State == WardenState.Exposed)
            {
                float blend = 1f-Mathf.Exp(-4f*dt/boss.tuning.collapseSeconds);
                var center = transform.TransformPoint(Vector3.forward*.85f);
                center.y = boss.tuning.fallenRingHeight;
                wings.position = Vector3.Lerp(wings.position,center,blend);
                var fold = Quaternion.Euler(0,transform.eulerAngles.y,0)*Quaternion.Euler(87f,0,0);
                wings.rotation = Quaternion.Slerp(wings.rotation,fold,blend);
                return;
            }
            angle = Mathf.Repeat(angle + dt * 156f * opening, 360f);
            for (int i = 0; i < mounts.Length; i++)
            {
                if (boss.IsRailBlade(mounts[i])) continue;
                int side = (i % 2 == 0) ? 1 : -1;
                float wobble = Mathf.Sin((angle*2f + side*50f)*Mathf.Deg2Rad);
                var tilt = Quaternion.Euler(side*(41f+9f*wobble)*opening,side*21f*opening,side*angle);
                tilt = Quaternion.Slerp(tilt,Quaternion.identity,extension);
                mounts[i].SetLocalPositionAndRotation(tilt * offsets[i] + Vector3.forward*(side*.32f*opening*(1f-extension)), tilt * rotations[i]);
            }
        }

        void OnDestroy()
        {
            if (blade) Destroy(blade);
            if (cinder) Destroy(cinder);
            if (hotEdge) Destroy(hotEdge);
        }
    }
}
