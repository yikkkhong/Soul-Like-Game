using UnityEngine;
using Soul;

// One sword from Boss2's pre-placed FlyingSwords pool. It stays a child of the
// boss prefab in edit mode and flies free in world space once launched, homing
// on the player with a bounded turn rate until it hits, is guarded, or expires.
public sealed class Boss2FlyingSword : MonoBehaviour
{
    [Header("Pool Slot")]
    [Tooltip("Trail emitted from the blade while the sword is in flight.")]
    public TrailRenderer trail;
    [Tooltip("Renderers toggled when the sword leaves or returns to its slot.")]
    public Renderer[] visuals;

    readonly RaycastHit[] hits = new RaycastHit[24];
    Boss2 owner;
    Vector3 heading;
    float age;
    bool inFlight;
    Transform homeParent;
    Vector3 homeLocalPosition;
    Quaternion homeLocalRotation;
    bool homeCaptured;

    public bool InFlight => inFlight;

    void Awake()
    {
        if (!trail) trail = GetComponentInChildren<TrailRenderer>(true);
        if (visuals == null || visuals.Length == 0)
            visuals = GetComponentsInChildren<Renderer>(true);
        CaptureHome();
        SetVisible(false);
    }

    void CaptureHome()
    {
        if (homeCaptured) return;
        homeParent = transform.parent;
        homeLocalPosition = transform.localPosition;
        homeLocalRotation = transform.localRotation;
        homeCaptured = true;
    }

    public void Launch(Boss2 source, Vector3 origin, Vector3 aimPoint)
    {
        CaptureHome();
        owner = source;
        age = 0f;
        inFlight = true;

        // Detach so boss movement/rotation never drags an in-flight sword.
        transform.SetParent(null, true);
        transform.position = origin;
        Vector3 to = aimPoint - origin;
        heading = to.sqrMagnitude > 1e-5f ? to.normalized : transform.forward;
        transform.rotation = Quaternion.LookRotation(heading, Vector3.up);
        SetVisible(true);
        if (trail)
        {
            trail.Clear();
            trail.emitting = true;
        }
    }

    public void Cancel()
    {
        if (inFlight) End();
        else SetVisible(false);
    }

    void End()
    {
        inFlight = false;
        owner = null;
        if (trail)
        {
            trail.emitting = false;
            trail.Clear();
        }
        SetVisible(false);
        if (homeCaptured)
        {
            transform.SetParent(homeParent, false);
            transform.localPosition = homeLocalPosition;
            transform.localRotation = homeLocalRotation;
        }
        if (gameObject.activeSelf) gameObject.SetActive(false);
    }

    void SetVisible(bool visible)
    {
        if (visuals != null)
        {
            for (int i = 0; i < visuals.Length; i++)
            {
                Renderer r = visuals[i];
                if (r && r != trail) r.enabled = visible;
            }
        }
        if (trail) trail.enabled = visible;
    }

    void Update()
    {
        if (!inFlight) return;
        if (TimeManager.GameplaySuspended) return;
        if (!owner || !owner.player || !owner.PlayerBlade) { End(); return; }
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        age += dt;
        if (age >= owner.swordLifetime) { End(); return; }

        Vector3 target = owner.player.position + Vector3.up * owner.swordAimHeight;
        Vector3 toTarget = target - transform.position;
        if (toTarget.sqrMagnitude > 1e-4f)
        {
            float maxRad = owner.swordTurnRate * Mathf.Deg2Rad * dt;
            heading = Vector3.RotateTowards(heading, toTarget.normalized, maxRad, 0f).normalized;
        }
        if (heading.sqrMagnitude < 1e-6f) heading = transform.forward;
        transform.rotation = Quaternion.LookRotation(heading, Vector3.up);

        float step = owner.swordSpeed * dt;
        if (step <= 0f) return;

        CoreVitals vitals = owner.PlayerVitals;
        bool invulnerable = vitals && vitals.Invulnerable;
        int count = Physics.SphereCastNonAlloc(transform.position, owner.swordHitRadius, heading,
            hits, step, ~0, QueryTriggerInteraction.Ignore);
        int nearest = -1;
        for (int i = 0; i < count; i++)
        {
            Collider col = hits[i].collider;
            if (!col) continue;
            if (col.transform == owner.transform || col.transform.IsChildOf(owner.transform)) continue;
            if (invulnerable && col.transform.IsChildOf(owner.player)) continue;
            if (nearest < 0 || hits[i].distance < hits[nearest].distance) nearest = i;
        }

        if (nearest < 0)
        {
            transform.position += heading * step;
            return;
        }

        RaycastHit hit = hits[nearest];
        Vector3 point = hit.point;
        if (hit.collider.transform.IsChildOf(owner.player))
        {
            CoreBlade playerBlade = owner.PlayerBlade;
            GuardResult result = playerBlade.Receive(point, owner.swordDamage, owner.transform.position, true);
            if (result == GuardResult.Hit && playerBlade.impact && playerBlade.impact.clock)
                playerBlade.impact.clock.ContactPause(owner.swordHitstop);
            if (playerBlade.impact) playerBlade.impact.Strike(point, false);
        }
        else if (owner.PlayerBlade.impact)
        {
            owner.PlayerBlade.impact.Strike(point, false);
        }
        End();
    }
}
