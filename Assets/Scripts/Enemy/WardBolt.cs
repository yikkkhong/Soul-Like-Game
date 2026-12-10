using UnityEngine;
namespace Soul
{
    public sealed partial class WardBolt : MonoBehaviour
    {
        public WardEmitter source;
        public Renderer skin;
        public Material incoming, reflected;
        public bool InFlight { get; private set; }
        public LineRenderer parryFlash;
        public TrailRenderer returnTrail;
        bool returning, flashed;
        float speed, flashUntil;
        public float FlightSpeed => returning ? speed*Tuning.returnMultiplier : speed;
        Vector3 heading;
        float expires;
        Material barrageGlow, originalTrail;
        bool barrage;
        readonly RaycastHit[] hits = new RaycastHit[24];
        ResonanceSettings Tuning => source.settings;

        Material crimsonSkin, crimsonFire;
        bool crimson;
        LineRenderer blast;
        float blastStart;
        public Material CrimsonMaterial => crimsonSkin;

        void Awake()
        {
            if (returnTrail) originalTrail = returnTrail.sharedMaterial;
            foreach (var light in GetComponentsInChildren<Light>(true)) light.shadows = LightShadows.None;
        }

        public void PrepareBarrage(Material glow) => barrageGlow = glow;

        public void PrepareCrimson()
        {
            crimsonSkin = new Material(incoming);
            crimsonSkin.SetColor("_BaseColor", new Color(.055f,.002f,.012f));
            crimsonSkin.EnableKeyword("_EMISSION");
            crimsonSkin.SetColor("_EmissionColor", new Color(.36f,.001f,.02f));
            crimsonFire = new Material(crimsonSkin);
            crimsonFire.SetColor("_EmissionColor", new Color(3.2f,.012f,.14f));
            BuildBlackFlame();
            BuildBlast();
        }

        // Draw the real trail vertices and particle streams without starting a shot.
        internal void Preview(Vector3 point, bool visible)
        {
            skin.transform.position = point;
            skin.enabled = visible;
            skin.sharedMaterial = visible ? barrageGlow : incoming;
            if (returnTrail)
            {
                returnTrail.Clear();
                returnTrail.sharedMaterial = visible ? barrageGlow : originalTrail;
                if (visible)
                {
                    returnTrail.AddPosition(point - Vector3.right);
                    returnTrail.AddPosition(point);
                }
            }
            if (visible)
            {
                Puff(soot, point + Vector3.up, Vector3.zero, .4f, 1f, Color.gray);
                Puff(tongues, point + Vector3.up, Vector3.zero, .25f, 1f, Color.red);
            }
            else
            {
                soot.Clear();
                tongues.Clear();
            }
        }

        public void Fire(Vector3 from, Vector3 aim,bool rupture = false)
        {
            crimson = rupture;
            transform.position = from;
            heading = (aim - from).normalized;
            returning = flashed = false;
            speed = source.boss ? source.boss.tuning.orbSpeed * source.boss.BoltSpeedScale : Tuning.boltSpeed;
            barrage = !crimson && source.boss && source.boss.PhaseTwo;
            if (crimson) speed = source.boss.tuning.punishSpeed * source.boss.BoltSpeedScale;
            if (barrage) speed = source.boss.tuning.barrageSpeed;
            if (parryFlash) parryFlash.enabled = false;
            if (returnTrail) { returnTrail.emitting = false; returnTrail.Clear(); }
            expires = Time.time + Tuning.boltLifetime;
            skin.sharedMaterial = incoming;
            if (crimson)
            {
                skin.sharedMaterial = CrimsonMaterial;
                StartBlackFlame();
                if (returnTrail)
                {
                    returnTrail.sharedMaterial = crimsonFire;
                    returnTrail.emitting = false;
                }
            }
            if (barrage && returnTrail)
            {
                returnTrail.sharedMaterial = skin.sharedMaterial = barrageGlow;
                returnTrail.emitting = true;
            }
            skin.enabled = InFlight = true;
        }

        void Update()
        {
            if (TimeManager.GameplaySuspended) return;
            AnimateBlast();
            if (!InFlight) return;
            if (Time.time >= expires) { End(); return; }
            float step = FlightSpeed * Time.deltaTime;
            if (!returning && parryFlash)
            {
                Vector3 toPlayer = source.player.transform.position + Vector3.up - transform.position;
                float cueRange = speed * Time.timeScale * Tuning.cueLeadSeconds + Tuning.boltRadius + .45f;
                if (barrage || crimson) cueRange += step;
                if (!flashed && toPlayer.sqrMagnitude <= cueRange * cueRange)
                {
                    flashed = true;
                    if ((barrage || crimson) && source.player.impact.synth)
                        source.player.impact.synth.Play(CombatSound.OrbCue);
                    flashUntil = TimeManager.GameTime + Tuning.parryWindow;
                }
                parryFlash.enabled = flashed && TimeManager.GameTime < flashUntil;
                if (parryFlash.enabled) parryFlash.transform.rotation = source.player.motor.view.transform.rotation;
            }
            if (step <= 0) return;
            int count = Physics.SphereCastNonAlloc(transform.position, Tuning.boltRadius, heading,
                hits, step, ~0, QueryTriggerInteraction.Ignore);
            int nearest = -1;
            for (int i = 0; i < count; i++)
            {
                var col = hits[i].collider;
                if (!returning && col == source.hurtbox) continue;
                if (returning && col.transform.IsChildOf(source.player.transform)) continue;
                if (nearest < 0 || hits[i].distance < hits[nearest].distance) nearest = i;
            }
            if (nearest < 0)
            {
                transform.position += heading * step;
                if (crimson) AnimateFireball();
                return;
            }
            var hit = hits[nearest];
            transform.position += heading * hit.distance;
            if (!returning && hit.collider.transform.IsChildOf(source.player.transform))
            {
                if (source.player.Receive(hit.point,crimson ? source.boss.tuning.punishDamage : Tuning.shotDamage) == GuardResult.Reflected)
                {
                    returning = true;
                    if ((barrage || crimson) && returnTrail) returnTrail.sharedMaterial = originalTrail;
                    if (parryFlash) parryFlash.enabled = false;
                    if (returnTrail) { returnTrail.Clear(); returnTrail.emitting = true; }
                    heading = (source.transform.position - transform.position).normalized;
                    skin.sharedMaterial = reflected;
                    expires = Time.time + Tuning.boltLifetime;
                    return;
                }
            }
            else if (returning && hit.collider == source.hurtbox)
            {
                source.Hit(Tuning.reflectedPoise, WardStrike.Reflection,hit.point,heading);
                source.player.impact.Strike(hit.point,false);
            }
            else if (hit.collider.TryGetComponent<ResonanceCube>(out var cube) && source.player.shield.Absorb(cube))
            {
                if (crimson) Burst(hit.point);
                End();
                return;
            }
            else if (crimson && !returning)
            {
                var body = source.player.Body;
                var closest = body.ClosestPoint(hit.point);
                if (Vector3.Distance(hit.point,closest) <= source.boss.tuning.punishBlastRadius)
                {
                    bool blocked = Physics.Linecast(hit.point+hit.normal*.035f,body.bounds.center,
                        out var obstacle,~0,QueryTriggerInteraction.Ignore) && obstacle.collider != body;
                    if (!blocked) source.player.vitals.TryDamage(source.boss.tuning.punishDamage,hit.point);
                }
            }
            if (crimson) Burst(hit.point);
            End();
        }

        void BuildBlast()
        {
            var go = new GameObject("Crimson rupture shock ring");
            blast = go.AddComponent<LineRenderer>();
            blast.useWorldSpace = false;
            blast.loop = true;
            blast.sharedMaterial = crimsonFire;
            blast.positionCount = 40;
            for (int i=0; i<blast.positionCount; i++)
            {
                float a = 2*Mathf.PI*i/blast.positionCount;
                blast.SetPosition(i,new Vector3(Mathf.Cos(a),Mathf.Sin(a),0));
            }
            blast.enabled = false;
        }

        void Burst(Vector3 point)
        {
            EmitImpact(point);
            var ground = point;
            foreach (var hit in Physics.RaycastAll(point+Vector3.up*.12f,Vector3.down,8f,~0,QueryTriggerInteraction.Ignore))
            {
                if (hit.normal.y < .7f || hit.collider.transform.IsChildOf(source.player.transform) ||
                    hit.collider == source.hurtbox || hit.collider.GetComponentInParent<ResonanceCube>()) continue;
                ground = hit.point;
                break;
            }
            blast.transform.SetPositionAndRotation(ground+Vector3.up*.045f,Quaternion.Euler(90f,0,0));
            blastStart = Time.time;
            blast.enabled = true;
            AnimateBlast();
            if (source.player.impact.synth) source.player.impact.synth.Play(CombatSound.Boom);
        }

        void AnimateBlast()
        {
            if (!blast || !blast.enabled) return;
            float t = Mathf.Clamp01((Time.time-blastStart)/source.boss.tuning.scorchWaveSeconds);
            blast.transform.localScale = Vector3.one*Mathf.Lerp(.12f,source.boss.tuning.punishBlastRadius,1-(1-t)*(1-t));
            blast.widthMultiplier = (1-t)*.17f;
            blast.enabled = t < 1;
        }

        public void End()
        {
            StopBlackFlame();
            skin.enabled = InFlight = false;
            if (parryFlash) parryFlash.enabled = false;
            if (returnTrail)
            {
                returnTrail.emitting = false;
                if ((crimson || barrage) && originalTrail) returnTrail.sharedMaterial = originalTrail;
            }
        }

        void OnDestroy()
        {
            DisposeBlackFlame();
            if (blast) Destroy(blast.gameObject);
            if (crimsonSkin) Destroy(crimsonSkin);
            if (crimsonFire) Destroy(crimsonFire);
        }
    }
}
