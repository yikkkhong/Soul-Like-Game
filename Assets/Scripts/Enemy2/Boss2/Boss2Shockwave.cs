using UnityEngine;
using Soul;

// Amber ring that swells out of the floor when the Hollow Duelist buries the
// greatsword. Same sweep rule as the Warden's rupture: the front damages the
// player once as it passes, and a well-timed roll is rewarded.
public sealed class Boss2Shockwave : MonoBehaviour
{
    public CoreBlade player;
    public Material material;
    public float speed = 12f;
    public float reach = 5.6f;
    public float damage = 16f;
    public float width = 0.22f;
    [Tooltip("Visual height of the ring above the floor. Cosmetic only: damage is measured on the flat radius.")]
    public float ringHeight = 0.22f;

    LineRenderer ring;
    bool charging, sweeping, crossed, canDamage;
    float radius, previous;
    Vector3 center;

    void Awake()
    {
        var go = new GameObject("Ground shockwave");
        go.transform.SetParent(transform, false);
        go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        ring = go.AddComponent<LineRenderer>();
        ring.useWorldSpace = false;
        ring.loop = true;
        ring.positionCount = 64;
        ring.numCapVertices = 0;
        ring.alignment = LineAlignment.View;
        ring.textureMode = LineTextureMode.Stretch;
        ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ring.receiveShadows = false;
        ring.sharedMaterial = material;
        for (int i = 0; i < ring.positionCount; i++)
        {
            float a = i / (float)ring.positionCount * Mathf.PI * 2f;
            ring.SetPosition(i, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f));
        }
        ring.enabled = false;
    }

    // Ground ring collapses toward the boss while he hauls the sword up.
    public void Charge(Vector3 at, float t)
    {
        if (!ring) return;
        charging = true;
        sweeping = false;
        center = at;
        center.y = ringHeight;
        ring.enabled = true;
        ring.transform.position = center;
        float size = Mathf.Lerp(1.7f, 0.55f, Mathf.Clamp01(t));
        ring.transform.localScale = Vector3.one * size;
        ring.widthMultiplier = 0.12f / size;
    }

    // Let the front run outward from the impact point. A blade that already
    // connected still throws the ring, but the wave does not hit the same player twice.
    public void Release(Vector3 at, bool damaging = true)
    {
        if (!ring || !player) return;
        charging = false;
        sweeping = true;
        crossed = false;
        canDamage = damaging;
        center = at;
        center.y = ringHeight;
        radius = 0.4f;
        previous = Distance();
        ring.transform.position = center;
        ring.transform.localScale = Vector3.one * radius;
        ring.widthMultiplier = width / radius;
        ring.enabled = true;
    }

    void Update()
    {
        if (!sweeping || TimeManager.GameplaySuspended || !player) return;

        float current = Distance();
        float next = Mathf.Min(reach, radius + speed * Time.deltaTime);
        float padding = player.Body.radius + width * 0.5f;

        // Sweep relative to the player so a dash or a slow frame cannot skip the front.
        if (!crossed && previous - radius >= -padding && current - next <= padding)
        {
            crossed = true;
            if (canDamage)
            {
                if (player.vitals.Invulnerable)
                {
                    player.vitals.RefillStamina();
                    player.impact.Reward(CombatReward.Dodge, player.transform.position);
                }
                else player.vitals.TryDamage(damage, center);
            }
        }

        radius = next;
        previous = current;
        ring.transform.localScale = Vector3.one * radius;
        ring.widthMultiplier = width / radius;
        if (radius >= reach) Cancel();
    }

    public void Cancel()
    {
        charging = sweeping = false;
        if (ring) ring.enabled = false;
    }

    float Distance()
    {
        Vector2 a = new Vector2(center.x, center.z);
        Vector2 b = new Vector2(player.transform.position.x, player.transform.position.z);
        return Vector2.Distance(a, b);
    }
}
