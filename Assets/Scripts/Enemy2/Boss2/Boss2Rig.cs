using UnityEngine;

public class Boss2Rig : MonoBehaviour
{
    public Transform body;
    public Transform sword;

    Vector3 bodyRest;
    Quaternion bodyRestRot, swordRest;
    Quaternion bodyFrom, swordFrom;

    void Awake()
    {
        if (!body) body = transform.Find("Body");
        if (!sword) sword = transform.Find("Sword");
        if (body) { bodyRest = body.localPosition; bodyRestRot = body.localRotation; }
        if (sword) swordRest = sword.localRotation;
        bodyFrom = bodyRestRot;
        swordFrom = swordRest;
    }

    // Called whenever the state changes: records the current pose as the starting point for the next animation sequence.
    public void Capture()
    {
        if (body) bodyFrom = body.localRotation;
        if (sword) swordFrom = sword.localRotation;
    }

    public void Idle(float time)
    {
        if (body)
        {
            body.localPosition = bodyRest + Vector3.up * (Mathf.Sin(time * 2.2f) * 0.08f);
            body.localRotation = Quaternion.Slerp(body.localRotation, bodyRestRot,
                1f - Mathf.Exp(-10f * Time.deltaTime));
        }
        if (sword)
            sword.localRotation = Quaternion.Slerp(sword.localRotation, swordRest,
                1f - Mathf.Exp(-10f * Time.deltaTime));
    }

    void Pose(float t, float bodyX, float swordY)
    {
        if (body)
            body.localRotation = Quaternion.Slerp(bodyFrom,
                bodyRestRot * Quaternion.Euler(bodyX, 0f, 0f), t);
        if (sword)
            sword.localRotation = Quaternion.Slerp(swordFrom,
                swordRest * Quaternion.Euler(0f, swordY, 0f), t);
    }

    public void Windup(float t) => Pose(t, -12f, -80f);
    public void Slash(float t) => Pose(t, 10f, 80f);
    public void Recover(float t) => Pose(t, 0f, 0f);
    public void A2Windup(float t) => Pose(t, 14f, 105f);
    public void A2Slash(float t) => Pose(t, -14f, -80f);
    public void A2Recover(float t) => Pose(t, 0f, 0f);
}