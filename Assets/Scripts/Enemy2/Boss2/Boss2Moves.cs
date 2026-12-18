using System;
using System.Collections.Generic;
using UnityEngine;
using Soul;

public enum Boss2MoveId
{
    None = 0,
    LightCut_Opener,
    LightCut_FollowUp,
    LightCut_Finisher,
    HeavyCleave_Opener,
    HeavyCleave_Finisher,
    LightCut_Cross,
    HeavyCleave_Charged,
    MidThrust_Opener,
    MidThrust_Finisher,
    PoiseBreak_Stagger,
    Far_Volley,
    Far_RushCut,
    Far_RushDirect,
    Far_Finisher
}

public enum Boss2MoveSlot { Opener, FollowUp, Finisher }
public enum Boss2Band { Melee, Mid, Far }
public enum Boss2MovePhase { Windup, Active, Impact, Recover }
public enum Boss2MoveOutcome { Pending, Hit, Blocked, Reflected, Missed }

// One node of the move tree. Timing, strike and derivation rules all live here
// so every knob is editable in the Inspector; the pose side is dispatched by
// Boss2Rig.PlayMove(id, phase, t).
[Serializable]
public class Boss2MoveNode
{
    [Header("Identity")]
    public Boss2MoveId id;
    public Boss2MoveSlot slot;
    public Boss2Band band;
    public bool enabled = true;

    [Header("Timing (seconds)")]
    [Min(0f)] public float windup = 0.55f;
    [Min(0.01f)] public float active = 0.14f;
    [Min(0f)] public float impact = 0f;
    [Min(0f)] public float recover = 0.4f;
    [Tooltip("Point inside Recover (0-1) where the chain decision is made.")]
    [Range(0f, 1f)] public float chainAt = 0.5f;

    [Header("Strike")]
    [Min(0f)] public float damage = 10f;
    [Min(0f)] public float hitstop = 0.07f;
    [Tooltip("Multiplier on Boss2.bladeHitRadius while this node is swinging.")]
    [Min(0.01f)] public float bladeRadiusScale = 1f;
    [Tooltip("Fixed dash distance (metres). Clamped by lungeStopDistance; ignored when lungeAtPlayer is on.")]
    [Min(0f)] public float lunge = 0f;
    [Tooltip("Locks onto the player's position at Active entry and closes to lungeStopDistance, with no fixed distance cap.")]
    public bool lungeAtPlayer = false;
    [Tooltip("Flat distance from the player at which an aimed lunge stops, or the closest a fixed lunge may approach (metres).")]
    [Min(0f)] public float lungeStopDistance = 1.8f;
    [Tooltip("Aimed-lunge travel speed (m/s) used to stretch Active time over distance. 0 keeps node.active fixed.")]
    [Min(0f)] public float lungeSpeed = 32f;
    [Tooltip("Optional safety cap on aimed-lunge distance (metres). 0 means unlimited.")]
    [Min(0f)] public float lungeMaxDistance = 0f;
    [Tooltip("0 aims at the player's current position; 1 leads the intercept point using their flat velocity.")]
    [Range(0f, 1f)] public float lungeLead = 0f;
    [Range(0f, 1f)] public float hitWindowStart = 0.25f;
    [Range(0f, 1f)] public float hitWindowEnd = 0.98f;
    [Tooltip("Charges the ground shockwave during Windup and releases it on Impact.")]
    public bool shockwaveOnImpact = false;
    [Tooltip("Whether this node checks the player blade hit window during Active.")]
    public bool bladeHit = true;
    [Tooltip("Starts a homing flying-sword volley as this node enters Active.")]
    public bool flyingSwordsOnActive = false;

    [Header("Derivation")]
    [Tooltip("Follow-ups allowed after the swing connects.")]
    public Boss2MoveId[] onHit = new Boss2MoveId[0];
    [Tooltip("Follow-ups allowed after the swing whiffs, is blocked, or is rolled through.")]
    public Boss2MoveId[] onWhiff = new Boss2MoveId[0];
    [Tooltip("Terminal recovery node entered when the chain ends (always, regardless of range).")]
    public Boss2MoveId finisher = Boss2MoveId.None;
    [Range(0f, 1f)] public float chainChance = 1f;
    [Tooltip("Full cone angle (degrees) in front of the boss the player must still stand in to chain.")]
    [Range(0f, 360f)] public float chainArc = 120f;
    [Tooltip("Flat distance beyond which the player counts as having left the chain.")]
    [Min(0f)] public float chainRange = 5.6f;
    [Min(1)] public int maxLinks = 3;
    [Tooltip("Only chain a non-hit follow-up while the player is moving away from the boss.")]
    public bool whiffChainRetreatOnly = false;

    [Header("Selection")]
    [Min(0f)] public float weight = 1f;
    [Min(0f)] public float cooldown = 0.7f;
}

public partial class Boss2
{
    [Header("Move Tree / Bands")]
    [Tooltip("Flat distance up to which the melee band claims the player.")]
    [Min(0.5f)] public float meleeBandMax = 5.32f;
    [Tooltip("Flat distance up to which the mid band claims the player. Beyond this is the far band.")]
    [Min(0.5f)] public float midBandMax = 9.1f;
    [Tooltip("Extra distance a band keeps before handing the player outward.")]
    [Min(0f)] public float bandHysteresis = 0.25f;
    [Tooltip("Minimum sub-samples of the blade arc checked between rendered frames.")]
    [Range(1, 32)] public int bladeHitSubsteps = 8;
    [Tooltip("Largest Active-progress gap between swept blade samples. Smaller values catch narrower contact windows on long frames.")]
    [Range(0.001f, 0.1f)] public float bladeHitSampleStep = 0.01f;

    [Header("Move Tree / Chain")]
    [Tooltip("Turn rate while stationary in Idle (exponential).")]
    [Min(0f)] public float idleTurnRate = 8f;
    [Tooltip("Turn rate while swinging or recovering in an attack node (exponential).")]
    [Min(0f)] public float attackTurnRate = 3f;
    [Tooltip("Turn rate while a Finisher recovery is playing; lower = more open.")]
    [Min(0f)] public float finisherTurnRate = 1.5f;
    [Tooltip("A parried swing aborts the chain and goes straight to the Finisher window.")]
    public bool parryAbortsChain = true;

    [Header("Move Tree / Selection")]
    [Tooltip("Grace period after spawning before the first attack may start.")]
    [Min(0f)] public float openingDelay = 1f;
    [Tooltip("Number of previous openers that are skipped when another candidate exists.")]
    [Min(0)] public int antiRepeat = 1;

    [Header("Move Tree / Nodes")]
    public Boss2MoveNode[] nodes = DefaultNodes();

    [Header("Move Tree / Poise")]
    [Tooltip("Posture gauge. Player strikes drain it; at zero the boss staggers open.")]
    [Min(1f)] public float maxPoise = 120f;
    [Tooltip("Seconds after the last posture hit before regeneration starts.")]
    [Min(0f)] public float poiseRegenDelay = 4f;
    [Tooltip("Posture restored per second once regeneration is active.")]
    [Min(0f)] public float poiseRegenPerSecond = 12f;
    [Tooltip("Terminal node entered when posture breaks.")]
    public Boss2MoveId poiseBreakFinisher = Boss2MoveId.PoiseBreak_Stagger;

    [Header("Move Tree / Defeat")]
    [Tooltip("Seconds the collapse wrap-up plays after health reaches zero.")]
    [Min(0.1f)] public float defeatDuration = 1.4f;

    [Header("Move Tree / Far Triggers")]
    [Tooltip("Weight multiplier for Far_Volley while the player is channelling the Resonance Flask.")]
    [Min(0f)] public float volleyChannelWeight = 4f;
    [Tooltip("Weight multiplier for Far_Volley while the player has their back turned to the boss.")]
    [Min(0f)] public float volleyBackTurnWeight = 3f;
    [Tooltip("Weight multiplier for Far_Volley while the player is retreating from the boss.")]
    [Min(0f)] public float volleyRetreatWeight = 1.5f;
    [Tooltip("Dot(player.forward, boss->player) above which the player counts as back-turned.")]
    [Range(-1f, 1f)] public float backTurnDotMin = 0.35f;
    [Tooltip("Outward speed (m/s) above which the player counts as retreating.")]
    [Min(0f)] public float retreatSpeedThreshold = 1.8f;

    [Header("Move Tree / Pacing")]
    [Tooltip("Chance after a Finisher to catch breath (slow walk, no new move starts).")]
    [Range(0f, 1f)] public float breathChance = 0.35f;
    [Tooltip("Shortest catch-breath pause after a Finisher, in seconds.")]
    [Min(0f)] public float breathDurationMin = 0.6f;
    [Tooltip("Longest catch-breath pause after a Finisher, in seconds.")]
    [Min(0f)] public float breathDurationMax = 1.1f;

    [Header("Move Tree / Debug")]
    [Tooltip("Logs every node, phase and chain decision to the console.")]
    public bool logMoves = false;

    public float Poise => poise;
    public float MaxPoise => maxPoise;

    readonly List<Boss2MoveNode> pickBuffer = new List<Boss2MoveNode>();
    float[] nodeReadyAt = new float[0];
    float chainReadyAt;
    float poise;
    float poiseDamageAt;
    Boss2MoveNode currentNode;
    Boss2MovePhase phase;
    float phaseStart;
    Boss2MoveOutcome outcome;
    bool outcomeFinal;
    bool chainEvaluated;
    int chainDepth;
    Boss2MoveId lastPickedId = Boss2MoveId.None;
    Boss2Band lastBand = Boss2Band.Melee;
    Vector3 attackFrom, attackTo;
    float breathUntil = -1f;

    public string DebugSignature
    {
        get
        {
            if (state == State.Move && currentNode != null)
                return "Move:" + currentNode.id + ":" + phase + ":" + outcome;
            return state.ToString();
        }
    }

    // Five-node skeleton: the two existing Probe cuts plus their terminal
    // recovery, and the existing Heavy cleave plus its terminal recovery.
    // Defaults mirror the tuned values that were serialized on the prefab.
    public static Boss2MoveNode[] DefaultNodes()
    {
        return new[]
        {
            new Boss2MoveNode
            {
                id = Boss2MoveId.LightCut_Opener, slot = Boss2MoveSlot.Opener, band = Boss2Band.Melee,
                windup = 0.55f, active = 0.14f, impact = 0f, recover = 0.38f, chainAt = 0.5f,
                damage = 12f, hitstop = 0.07f, bladeRadiusScale = 1f, lunge = 0.30f,
                lungeStopDistance = 3.5f,
                hitWindowStart = 0.25f, hitWindowEnd = 0.98f,
                onHit = new[] { Boss2MoveId.LightCut_FollowUp },
                onWhiff = new[] { Boss2MoveId.LightCut_FollowUp },
                finisher = Boss2MoveId.LightCut_Finisher,
                chainChance = 1f, chainArc = 120f, chainRange = 5.6f, maxLinks = 3,
                weight = 1f, cooldown = 0.7f
            },
            new Boss2MoveNode
            {
                id = Boss2MoveId.LightCut_FollowUp, slot = Boss2MoveSlot.FollowUp, band = Boss2Band.Melee,
                windup = 0.30f, active = 0.14f, impact = 0f, recover = 0.55f, chainAt = 0.5f,
                damage = 14f, hitstop = 0.09f, bladeRadiusScale = 1f, lunge = 0.35f,
                lungeStopDistance = 3.5f,
                hitWindowStart = 0.25f, hitWindowEnd = 0.98f,
                onHit = new[] { Boss2MoveId.LightCut_Cross },
                onWhiff = new[] { Boss2MoveId.LightCut_Cross },
                finisher = Boss2MoveId.LightCut_Finisher,
                chainChance = 1f, chainArc = 120f, chainRange = 5.6f, maxLinks = 3,
                weight = 1f, cooldown = 0.9f
            },
            new Boss2MoveNode
            {
                id = Boss2MoveId.LightCut_Cross, slot = Boss2MoveSlot.FollowUp, band = Boss2Band.Melee,
                windup = 0.24f, active = 0.14f, impact = 0f, recover = 0.45f, chainAt = 0.5f,
                damage = 16f, hitstop = 0.10f, bladeRadiusScale = 1.05f, lunge = 0.45f,
                lungeStopDistance = 3.5f,
                hitWindowStart = 0.20f, hitWindowEnd = 0.95f,
                onHit = new Boss2MoveId[0],
                onWhiff = new Boss2MoveId[0],
                finisher = Boss2MoveId.LightCut_Finisher,
                chainChance = 1f, chainArc = 130f, chainRange = 5.6f, maxLinks = 4,
                weight = 1f, cooldown = 0.5f
            },
            new Boss2MoveNode
            {
                id = Boss2MoveId.LightCut_Finisher, slot = Boss2MoveSlot.Finisher, band = Boss2Band.Melee,
                windup = 0f, active = 0f, impact = 0f, recover = 1.05f, chainAt = 1f,
                damage = 0f, hitstop = 0f, bladeRadiusScale = 1f, lunge = 0f,
                hitWindowStart = 0f, hitWindowEnd = 0f,
                onHit = new Boss2MoveId[0],
                onWhiff = new Boss2MoveId[0],
                finisher = Boss2MoveId.None,
                chainChance = 0f, chainArc = 0f, chainRange = 0f, maxLinks = 1,
                weight = 0f, cooldown = 0.45f
            },
            new Boss2MoveNode
            {
                id = Boss2MoveId.HeavyCleave_Opener, slot = Boss2MoveSlot.Opener, band = Boss2Band.Mid,
                windup = 1.15f, active = 0.2f, impact = 0.35f, recover = 0.85f, chainAt = 0.5f,
                damage = 26f, hitstop = 0.11f, bladeRadiusScale = 1.3f, lunge = 2.1f,
                hitWindowStart = 0.5f, hitWindowEnd = 0.95f, shockwaveOnImpact = true,
                onHit = new[] { Boss2MoveId.HeavyCleave_Charged },
                onWhiff = new Boss2MoveId[0],
                finisher = Boss2MoveId.HeavyCleave_Finisher,
                chainChance = 1f, chainArc = 120f, chainRange = 9f, maxLinks = 3,
                weight = 1f, cooldown = 1.8f
            },
            new Boss2MoveNode
            {
                id = Boss2MoveId.HeavyCleave_Charged, slot = Boss2MoveSlot.FollowUp, band = Boss2Band.Mid,
                windup = 1.30f, active = 0.20f, impact = 0.38f, recover = 0.85f, chainAt = 0.5f,
                damage = 34f, hitstop = 0.13f, bladeRadiusScale = 1.4f, lunge = 1.8f,
                hitWindowStart = 0.5f, hitWindowEnd = 0.95f, shockwaveOnImpact = true,
                onHit = new Boss2MoveId[0],
                onWhiff = new Boss2MoveId[0],
                finisher = Boss2MoveId.HeavyCleave_Finisher,
                chainChance = 1f, chainArc = 120f, chainRange = 8.5f, maxLinks = 4,
                weight = 1f, cooldown = 2.2f
            },
            new Boss2MoveNode
            {
                id = Boss2MoveId.HeavyCleave_Finisher, slot = Boss2MoveSlot.Finisher, band = Boss2Band.Mid,
                windup = 0f, active = 0f, impact = 0f, recover = 1.25f, chainAt = 1f,
                damage = 0f, hitstop = 0f, bladeRadiusScale = 1f, lunge = 0f,
                hitWindowStart = 0f, hitWindowEnd = 0f,
                onHit = new Boss2MoveId[0],
                onWhiff = new Boss2MoveId[0],
                finisher = Boss2MoveId.None,
                chainChance = 0f, chainArc = 0f, chainRange = 0f, maxLinks = 1,
                weight = 0f, cooldown = 0.6f
            },
            new Boss2MoveNode
            {
                id = Boss2MoveId.MidThrust_Opener, slot = Boss2MoveSlot.Opener, band = Boss2Band.Mid,
                windup = 0.65f, active = 0.16f, impact = 0f, recover = 0.55f, chainAt = 0.5f,
                damage = 19f, hitstop = 0.08f, bladeRadiusScale = 1f, lunge = 3.4f,
                lungeStopDistance = 3.4f,
                hitWindowStart = 0.20f, hitWindowEnd = 0.85f,
                onHit = new Boss2MoveId[0],
                onWhiff = new Boss2MoveId[0],
                finisher = Boss2MoveId.MidThrust_Finisher,
                chainChance = 1f, chainArc = 100f, chainRange = 6.5f, maxLinks = 3,
                weight = 1f, cooldown = 1.6f
            },
            new Boss2MoveNode
            {
                id = Boss2MoveId.MidThrust_Finisher, slot = Boss2MoveSlot.Finisher, band = Boss2Band.Mid,
                windup = 0f, active = 0f, impact = 0f, recover = 1.0f, chainAt = 1f,
                damage = 0f, hitstop = 0f, bladeRadiusScale = 1f, lunge = 0f,
                hitWindowStart = 0f, hitWindowEnd = 0f,
                onHit = new Boss2MoveId[0],
                onWhiff = new Boss2MoveId[0],
                finisher = Boss2MoveId.None,
                chainChance = 0f, chainArc = 0f, chainRange = 0f, maxLinks = 1,
                weight = 0f, cooldown = 0.5f
            },
            new Boss2MoveNode
            {
                id = Boss2MoveId.PoiseBreak_Stagger, slot = Boss2MoveSlot.Finisher, band = Boss2Band.Melee,
                windup = 0f, active = 0f, impact = 0f, recover = 1.8f, chainAt = 1f,
                damage = 0f, hitstop = 0f, bladeRadiusScale = 1f, lunge = 0f,
                hitWindowStart = 0f, hitWindowEnd = 0f,
                onHit = new Boss2MoveId[0],
                onWhiff = new Boss2MoveId[0],
                finisher = Boss2MoveId.None,
                chainChance = 0f, chainArc = 0f, chainRange = 0f, maxLinks = 1,
                weight = 0f, cooldown = 0.35f
            },
            new Boss2MoveNode
            {
                id = Boss2MoveId.Far_Volley, slot = Boss2MoveSlot.Opener, band = Boss2Band.Far,
                windup = 0.75f, active = 1.26f, impact = 0f, recover = 0.95f, chainAt = 0.5f,
                damage = 0f, hitstop = 0f, bladeRadiusScale = 1f, lunge = 0f,
                lungeAtPlayer = false, lungeStopDistance = 1.8f,
                hitWindowStart = 1f, hitWindowEnd = 1f, bladeHit = false, flyingSwordsOnActive = true,
                onHit = new Boss2MoveId[0],
                onWhiff = new[] { Boss2MoveId.Far_RushCut },
                finisher = Boss2MoveId.Far_Finisher,
                chainChance = 0.6f, chainArc = 360f, chainRange = 40f, maxLinks = 2,
                weight = 0.25f, cooldown = 9.0f
            },
            new Boss2MoveNode
            {
                id = Boss2MoveId.Far_RushCut, slot = Boss2MoveSlot.Opener, band = Boss2Band.Far,
                windup = 0.55f, active = 0.36f, impact = 0f, recover = 0.85f, chainAt = 0.5f,
                damage = 22f, hitstop = 0.10f, bladeRadiusScale = 1.3f, lunge = 0f,
                lungeAtPlayer = true, lungeStopDistance = 2.4f, lungeSpeed = 32f, lungeMaxDistance = 0f, lungeLead = 1f,
                hitWindowStart = 0.15f, hitWindowEnd = 0.95f,
                onHit = new[] { Boss2MoveId.Far_RushDirect },
                onWhiff = new[] { Boss2MoveId.Far_RushDirect },
                finisher = Boss2MoveId.Far_Finisher,
                chainChance = 1f, chainArc = 360f, chainRange = 40f, maxLinks = 3,
                whiffChainRetreatOnly = true,
                weight = 1f, cooldown = 3.0f
            },
            new Boss2MoveNode
            {
                id = Boss2MoveId.Far_RushDirect, slot = Boss2MoveSlot.FollowUp, band = Boss2Band.Far,
                windup = 0.36f, active = 0.24f, impact = 0f, recover = 0.80f, chainAt = 0.5f,
                damage = 18f, hitstop = 0.09f, bladeRadiusScale = 1.05f, lunge = 0f,
                lungeAtPlayer = true, lungeStopDistance = 2.0f, lungeSpeed = 32f, lungeMaxDistance = 0f, lungeLead = 1f,
                hitWindowStart = 0.12f, hitWindowEnd = 0.92f,
                onHit = new Boss2MoveId[0],
                onWhiff = new[] { Boss2MoveId.Far_Volley },
                finisher = Boss2MoveId.Far_Finisher,
                chainChance = 1f, chainArc = 360f, chainRange = 40f, maxLinks = 3,
                whiffChainRetreatOnly = true,
                weight = 1f, cooldown = 2.4f
            },
            new Boss2MoveNode
            {
                id = Boss2MoveId.Far_Finisher, slot = Boss2MoveSlot.Finisher, band = Boss2Band.Far,
                windup = 0f, active = 0f, impact = 0f, recover = 1.1f, chainAt = 1f,
                damage = 0f, hitstop = 0f, bladeRadiusScale = 1f, lunge = 0f,
                hitWindowStart = 0f, hitWindowEnd = 0f,
                onHit = new Boss2MoveId[0],
                onWhiff = new Boss2MoveId[0],
                finisher = Boss2MoveId.None,
                chainChance = 0f, chainArc = 0f, chainRange = 0f, maxLinks = 1,
                weight = 0f, cooldown = 0.5f
            }
        };
    }

    public void EnsureDefaultNodes()
    {
        if (nodes == null || nodes.Length == 0) nodes = DefaultNodes();
    }

    Boss2MoveNode FindNode(Boss2MoveId id)
    {
        if (nodes == null || id == Boss2MoveId.None) return null;
        for (int i = 0; i < nodes.Length; i++)
            if (nodes[i] != null && nodes[i].id == id) return nodes[i];
        return null;
    }

    int IndexOfNode(Boss2MoveNode node)
    {
        if (nodes == null || node == null) return -1;
        for (int i = 0; i < nodes.Length; i++)
            if (nodes[i] == node) return i;
        return -1;
    }

    void InitMoveTree(float now)
    {
        EnsureDefaultNodes();
        nodeReadyAt = new float[nodes.Length];
        float ready = now + Mathf.Max(0f, openingDelay);
        for (int i = 0; i < nodeReadyAt.Length; i++) nodeReadyAt[i] = ready;
        chainReadyAt = ready;
        lastBand = Boss2Band.Melee;
        lastPickedId = Boss2MoveId.None;
        breathUntil = -1f;
        chainDepth = 0;
        currentNode = null;
        phase = Boss2MovePhase.Recover;
        phaseStart = now;
        poise = maxPoise;
        poiseDamageAt = -9999f;
        state = State.Idle;
    }

    Boss2Band BandFor(float dist)
    {
        // Hysteresis: a band is only released once the player clearly crosses
        // its boundary, so pacing on the edge cannot flicker between openers.
        switch (lastBand)
        {
            case Boss2Band.Melee:
                if (dist <= meleeBandMax + bandHysteresis) return Boss2Band.Melee;
                break;
            case Boss2Band.Mid:
                if (dist >= meleeBandMax - bandHysteresis && dist <= midBandMax + bandHysteresis)
                    return Boss2Band.Mid;
                break;
            case Boss2Band.Far:
                if (dist > midBandMax - bandHysteresis) return Boss2Band.Far;
                break;
        }
        if (dist <= meleeBandMax) return Boss2Band.Melee;
        if (dist <= midBandMax) return Boss2Band.Mid;
        return Boss2Band.Far;
    }

    bool TryPickMove(float now, float dist, out Boss2MoveNode picked)
    {
        picked = null;
        if (nodes == null) return false;

        Boss2Band band = BandFor(dist);
        lastBand = band;
        if (now < chainReadyAt) return false;
        pickBuffer.Clear();
        float total = 0f;
        for (int i = 0; i < nodes.Length; i++)
        {
            Boss2MoveNode n = nodes[i];
            if (n == null || !n.enabled) continue;
            if (n.slot != Boss2MoveSlot.Opener) continue;
            if (n.band != band) continue;
            if (now < nodeReadyAt[i]) continue;
            float weight = CandidateWeight(n);
            if (weight <= 0f) continue;
            pickBuffer.Add(n);
            total += weight;
        }
        if (pickBuffer.Count == 0 || total <= 0f) return false;

        // Anti-repeat: drop the opener that was last used when another option
        // is available in this band.
        if (antiRepeat > 0 && pickBuffer.Count > 1)
        {
            for (int i = pickBuffer.Count - 1; i >= 0; i--)
            {
                if (pickBuffer[i].id == lastPickedId)
                {
                    total -= CandidateWeight(pickBuffer[i]);
                    pickBuffer.RemoveAt(i);
                }
            }
        }
        if (pickBuffer.Count == 0 || total <= 0f)
        {
            pickBuffer.Clear();
            return false;
        }

        float roll = UnityEngine.Random.value * total;
        for (int i = 0; i < pickBuffer.Count; i++)
        {
            roll -= CandidateWeight(pickBuffer[i]);
            if (roll <= 0f)
            {
                picked = pickBuffer[i];
                pickBuffer.Clear();
                return true;
            }
        }
        picked = pickBuffer[pickBuffer.Count - 1];
        pickBuffer.Clear();
        return true;
    }

    // Far_Volley gets situational weight when the player is drinking, showing
    // their back, or backing away. All multipliers live on Boss2's Inspector.
    float CandidateWeight(Boss2MoveNode node)
    {
        float weight = node.weight;
        if (node.id == Boss2MoveId.Far_Volley) weight *= FarVolleyMultiplier();
        return Mathf.Max(0f, weight);
    }

    float FarVolleyMultiplier()
    {
        if (!player) return 1f;
        float multiplier = 1f;
        if (flask && flask.Channeling)
            multiplier *= Mathf.Max(0f, volleyChannelWeight);

        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude > 1e-4f)
        {
            Vector3 dir = toPlayer.normalized;
            Vector3 facing = player.forward;
            facing.y = 0f;
            if (facing.sqrMagnitude > 1e-4f && Vector3.Dot(facing.normalized, dir) > backTurnDotMin)
                multiplier *= Mathf.Max(0f, volleyBackTurnWeight);
            if (Vector3.Dot(playerVelocity, dir) > retreatSpeedThreshold)
                multiplier *= Mathf.Max(0f, volleyRetreatWeight);
        }
        return multiplier;
    }

    // Outward player speed above the same retreat threshold the far-band
    // weights use. Whiff escalation only continues while the player retreats,
    // so stopping or turning back in keeps the recovery opening.
    bool PlayerRetreating()
    {
        if (!player) return false;
        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude < 1e-4f) return false;
        Vector3 velocity = playerVelocity;
        velocity.y = 0f;
        return Vector3.Dot(velocity, toPlayer.normalized) > retreatSpeedThreshold;
    }

    // True while the player is still inside this node's front cone and reach.
    bool PlayerInChainZone(Boss2MoveNode node)
    {
        if (!player) return false;
        Vector3 to = player.position - transform.position;
        to.y = 0f;
        if (to.sqrMagnitude > node.chainRange * node.chainRange) return false;
        if (to.sqrMagnitude < 1e-4f) return true;
        Vector3 fwd = transform.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 1e-6f) return true;
        return Vector3.Angle(fwd, to) <= node.chainArc * 0.5f;
    }

    Boss2MoveId PickChainTarget(Boss2MoveNode node)
    {
        Boss2MoveId[] options = outcome == Boss2MoveOutcome.Hit ? node.onHit : node.onWhiff;
        if (options == null || options.Length == 0) return Boss2MoveId.None;
        if (outcome != Boss2MoveOutcome.Hit && node.whiffChainRetreatOnly && !PlayerRetreating())
            return Boss2MoveId.None;
        if (UnityEngine.Random.value > node.chainChance) return Boss2MoveId.None;
        if (!PlayerInChainZone(node)) return Boss2MoveId.None;

        pickBuffer.Clear();
        float total = 0f;
        for (int i = 0; i < options.Length; i++)
        {
            Boss2MoveNode c = FindNode(options[i]);
            if (c == null || !c.enabled || c.slot == Boss2MoveSlot.Finisher) continue;
            if (chainDepth + 1 > node.maxLinks) continue;
            pickBuffer.Add(c);
            total += Mathf.Max(0f, c.weight);
        }
        if (pickBuffer.Count == 0 || total <= 0f)
        {
            pickBuffer.Clear();
            return Boss2MoveId.None;
        }

        float roll = UnityEngine.Random.value * total;
        Boss2MoveId chosen = pickBuffer[pickBuffer.Count - 1].id;
        for (int i = 0; i < pickBuffer.Count; i++)
        {
            roll -= Mathf.Max(0f, pickBuffer[i].weight);
            if (roll <= 0f) { chosen = pickBuffer[i].id; break; }
        }
        pickBuffer.Clear();
        return chosen;
    }

    void MarkReady(Boss2MoveNode node, float now)
    {
        int i = IndexOfNode(node);
        if (i >= 0 && i < nodeReadyAt.Length) nodeReadyAt[i] = now + Mathf.Max(0f, node.cooldown);
    }

    void EnterNode(Boss2MoveNode node, float now, bool chained)
    {
        chainDepth = chained ? chainDepth + 1 : 1;
        if (!chained && node.slot == Boss2MoveSlot.Opener) lastPickedId = node.id;
        breathUntil = -1f;
        currentNode = node;
        chainEvaluated = false;
        outcome = Boss2MoveOutcome.Pending;
        outcomeFinal = false;
        state = State.Move;
        attackFrom = transform.position;
        attackTo = attackFrom;

        Boss2MovePhase start = node.slot == Boss2MoveSlot.Finisher
            ? Boss2MovePhase.Recover
            : Boss2MovePhase.Windup;
        if (logMoves)
            Debug.Log(string.Format("[Boss2] {0:F2} enter {1} ({2}) depth={3} dist={4:F2}",
                now, node.id, start, chainDepth, FlatDistance()));
        EnterPhase(start, now);
    }

    void EnterPhase(Boss2MovePhase next, float now)
    {
        phase = next;
        phaseStart = now;

        // Every phase owns the body: no chasing, no footsteps. The stance is
        // picked up again from the pose actually on screen when Idle resumes.
        currentSpeed = 0f;
        gaitPhase = 0f;
        if (rig) rig.Capture();

        Boss2MoveNode node = currentNode;
        if (next == Boss2MovePhase.Active)
        {
            if (rig) rig.TrailOn();
            if (blade && blade.impact && blade.impact.synth)
                blade.impact.synth.Play(CombatSound.Boss2Swing);
            activeDuration = Mathf.Max(0.0001f, node != null ? node.active : 0.14f);
            activePrevH = 0f;
            attackFrom = transform.position;
            attackTo = attackFrom;
            if (node != null && (node.lunge > 0f || node.lungeAtPlayer))
            {
                Vector3 fwd;
                float dash = 0f;
                if (node.lungeAtPlayer && player)
                {
                    // Aimed lunge: lock onto the player at release and close to
                    // lungeStopDistance regardless of how far away they are.
                    // With lungeLead it aims where a flat-out runner will be by
                    // the time the dash arrives; walls clamp the travel instead
                    // of cancelling the dash.
                    Vector3 toPlayer = player.position - transform.position;
                    toPlayer.y = 0f;
                    float flat = toPlayer.magnitude;
                    float stop = Mathf.Max(0f, node.lungeStopDistance);
                    if (flat > 1e-4f)
                    {
                        Vector3 aim = toPlayer;
                        float lead = Mathf.Clamp01(node.lungeLead);
                        if (lead > 0f && node.lungeSpeed > 0.001f && flat > stop + 0.001f)
                        {
                            Vector3 pv = playerVelocity;
                            pv.y = 0f;
                            float speed = node.lungeSpeed;
                            float a = speed * speed - pv.sqrMagnitude;
                            if (a > 0.001f)
                            {
                                float b = 2f * (speed * stop - Vector3.Dot(toPlayer, pv));
                                float c = stop * stop - flat * flat;
                                float disc = b * b - 4f * a * c;
                                if (disc > 0f)
                                {
                                    float intercept = (-b + Mathf.Sqrt(disc)) / (2f * a);
                                    if (intercept > 0f) aim = toPlayer + pv * (intercept * lead);
                                }
                            }
                        }
                        float aimDist = aim.magnitude;
                        if (aimDist > 1e-4f)
                        {
                            fwd = aim / aimDist;
                            dash = Mathf.Max(0f, aimDist - stop);
                            if (node.lungeMaxDistance > 0f)
                                dash = Mathf.Min(dash, node.lungeMaxDistance);
                            transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);
                        }
                        else
                        {
                            fwd = FlatForward();
                            dash = 0f;
                        }
                    }
                    else
                    {
                        fwd = FlatForward();
                        dash = 0f;
                    }
                    if (dash > 0.001f)
                        dash = FreeLungeDistance(fwd, dash);
                    if (dash > 0.001f && node.lungeSpeed > 0f)
                        activeDuration = Mathf.Max(activeDuration, dash / node.lungeSpeed);
                }
                else
                {
                    fwd = FlatForward();
                    dash = node.lunge;
                    // Fixed step: close in a little but never push past the
                    // node's stand-off distance, so a short step-in cannot
                    // overshoot a stationary player at point-blank range.
                    if (dash > 0.001f && player)
                    {
                        Vector3 toPlayer = player.position - transform.position;
                        toPlayer.y = 0f;
                        float ahead = Vector3.Dot(toPlayer, fwd);
                        float stop = Mathf.Max(0f, node.lungeStopDistance);
                        dash = Mathf.Clamp(ahead - stop, 0f, dash);
                    }
                    if (dash > 0.001f && Blocked(fwd, dash, out _))
                        dash = 0f;
                }
                if (dash > 0.001f)
                    attackTo = attackFrom + fwd * dash;
            }
            if (node != null && node.flyingSwordsOnActive)
            {
                StartVolley(now);
                // Active spans every throw plus its follow-through, even if the
                // Inspector count or spacing is raised past the node's default.
                float volleyDuration = Mathf.Max(0f, swordThrowLead) +
                    Mathf.Max(0, swordsTotal - 1) * Mathf.Max(0.05f, swordThrowInterval) +
                    Mathf.Max(0f, swordFollowThrough);
                activeDuration = Mathf.Max(activeDuration, volleyDuration);
                if (rig) rig.SetVolleyTiming(swordsTotal, activeDuration, swordThrowLead, swordThrowInterval);
            }
        }
        else if (rig)
        {
            rig.TrailOff();
        }

        if (next == Boss2MovePhase.Windup && node != null &&
            blade && blade.impact && blade.impact.synth)
        {
            // Long coil into the ground slam gets the heavy charge; the rush
            // gets an armored stomp telegraph so the lunge is audible before it fires.
            if (node.shockwaveOnImpact) blade.impact.synth.Play(CombatSound.Boss2Windup);
            else if (node.lungeAtPlayer) blade.impact.synth.Play(CombatSound.Boss2Rush);
        }

        if (next == Boss2MovePhase.Impact) PlayImpact();
    }

    void PlayImpact()
    {
        Boss2MoveNode node = currentNode;
        if (node == null || !node.shockwaveOnImpact) return;

        Vector3 tip = rig ? rig.BladeTip : transform.position;
        tip.y = 0.06f;
        bool bladeConnected = outcome == Boss2MoveOutcome.Hit;
        if (shockwave) shockwave.Release(tip, !bladeConnected);
        if (slamVfx) slamVfx.Play(tip);
        if (blade && blade.impact)
        {
            if (blade.impact.synth) blade.impact.synth.Play(CombatSound.Boss2Slam);
            blade.impact.Strike(tip, false);
            GroundBurst(tip, 18);
        }
    }

    // A parried blade loses its momentum: skip the rest of the swing and drop
    // straight into the terminal recovery so the player gets a clear opening.
    bool TryEnterFinisher(Boss2MoveNode node, float now)
    {
        if (node == null) return false;
        Boss2MoveNode finisher = FindNode(node.finisher);
        if (finisher == null) return false;
        MarkReady(node, now);
        if (shockwave) shockwave.Cancel();
        if (logMoves)
            Debug.Log(string.Format("[Boss2] {0:F2} parried {1} -> {2}", now, node.id, finisher.id));
        EnterNode(finisher, now, true);
        return true;
    }

    // Posture gauge: every player strike drains it; reaching zero interrupts
    // whatever the boss is doing and drops it into the stagger finisher.
    void ApplyPosture(float amount)
    {
        if (amount <= 0f || state == State.Defeated || IsStaggering()) return;
        float now = TimeManager.GameTime - held;
        poise = Mathf.Max(0f, poise - amount);
        poiseDamageAt = now;
        if (poise <= 0f) TriggerPoiseBreak(now);
    }

    bool IsStaggering() =>
        state == State.Move && currentNode != null && currentNode.id == poiseBreakFinisher;

    void TriggerPoiseBreak(float now)
    {
        Boss2MoveNode stagger = FindNode(poiseBreakFinisher);
        if (stagger == null) return;
        if (state == State.Move && currentNode != null && currentNode.id == stagger.id) return;

        if (state == State.Move && currentNode != null) MarkReady(currentNode, now);
        if (shockwave) shockwave.Cancel();
        CancelVolley();
        if (logMoves)
            Debug.Log(string.Format("[Boss2] {0:F2} poise break -> {1}", now, stagger.id));
        EnterNode(stagger, now, false);
    }

    void TickPoise(float now)
    {
        if (state == State.Defeated || IsStaggering()) return;
        if (poise >= maxPoise) return;
        if (now < poiseDamageAt + poiseRegenDelay) return;
        poise = Mathf.Min(maxPoise, poise + poiseRegenPerSecond * Time.deltaTime);
    }

    void EvaluateChain(float now)
    {
        chainEvaluated = true;
        Boss2MoveNode node = currentNode;
        if (node == null) return;

        MarkReady(node, now);

        Boss2MoveId next = Boss2MoveId.None;
        if (!(parryAbortsChain && outcome == Boss2MoveOutcome.Reflected))
            next = PickChainTarget(node);

        Boss2MoveNode target = next != Boss2MoveId.None ? FindNode(next) : null;
        if (target == null) target = FindNode(node.finisher);
        if (target == null)
        {
            if (logMoves)
                Debug.Log(string.Format("[Boss2] {0:F2} chain end after {1} (outcome={2})",
                    now, node.id, outcome));
            return;
        }

        if (logMoves)
            Debug.Log(string.Format("[Boss2] {0:F2} chain {1} -> {2} (outcome={3})",
                now, node.id, target.id, outcome));
        EnterNode(target, now, true);
    }

    // Maps the strike result onto the chain state. A dodge that is still inside
    // its invulnerability window passes clean through the steel, so the swing
    // counts as a whiff for the derivation decision.
    Boss2MoveOutcome TryBladeHit(Boss2MoveNode node)
    {
        if (!player) return Boss2MoveOutcome.Missed;

        Vector3 center = player.position + Vector3.up * 1f;
        float radius = bladeHitRadius * Mathf.Max(0.01f, node.bladeRadiusScale);
        if (!rig || rig.BladeDistance(center) > radius) return Boss2MoveOutcome.Pending;
        if (vitals && vitals.Invulnerable) return Boss2MoveOutcome.Missed;

        GuardResult result = blade.Receive(center, node.damage, transform.position, true);
        if (result == GuardResult.Hit)
        {
            if (blade.impact && blade.impact.clock)
                blade.impact.clock.ContactPause(node.hitstop);
            if (blade.impact && blade.impact.synth)
                blade.impact.synth.Play(CombatSound.Boss2Hit);
            GroundBurst(center, 5);
            return Boss2MoveOutcome.Hit;
        }
        if (result == GuardResult.Blocked && blade.impact && blade.impact.synth)
            blade.impact.synth.Play(CombatSound.Boss2Block);
        return result == GuardResult.Reflected ? Boss2MoveOutcome.Reflected : Boss2MoveOutcome.Blocked;
    }

    void FinishNode(float now)
    {
        Boss2MoveNode node = currentNode;
        if (node != null)
        {
            MarkReady(node, now);
            if (node.slot == Boss2MoveSlot.Finisher)
            {
                chainReadyAt = now + Mathf.Max(0f, node.cooldown);
                if (node.id != poiseBreakFinisher && breathChance > 0f &&
                    UnityEngine.Random.value < breathChance)
                {
                    float lo = Mathf.Max(0f, breathDurationMin);
                    float hi = Mathf.Max(lo, breathDurationMax);
                    float pause = lo == hi ? lo : UnityEngine.Random.Range(lo, hi);
                    breathUntil = now + pause;
                    chainReadyAt = Mathf.Max(chainReadyAt, breathUntil);
                }
            }
            if (node.id == poiseBreakFinisher)
            {
                poise = maxPoise;
                poiseDamageAt = now;
            }
        }
        if (logMoves)
            Debug.Log(string.Format("[Boss2] {0:F2} finish {1} -> Idle", now, node != null ? node.id.ToString() : "-"));
        EnterIdle(now);
    }

    void EnterIdle(float now)
    {
        state = State.Idle;
        phaseStart = now;
        currentSpeed = 0f;
        gaitPhase = 0f;
        if (rig)
        {
            rig.Capture();
            rig.TrailOff();
        }
    }

    void EnterDefeated()
    {
        state = State.Defeated;
        phaseStart = TimeManager.GameTime - held;
        currentSpeed = 0f;
        gaitPhase = 0f;
        currentNode = null;
        if (rig)
        {
            rig.Capture();
            rig.TrailOff();
        }
        if (shockwave) shockwave.Cancel();
        CancelVolley();
        if (music) music.EndEncounter();
    }
}
