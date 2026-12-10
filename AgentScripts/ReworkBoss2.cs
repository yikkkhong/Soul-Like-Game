using UnityEngine;

// One-shot: gives the Hollow Duelist a proper joint chain so the whole body
// (hips -> chest -> shoulders -> arms -> hands -> sword) can be animated.
public static class ReworkBoss2
{
    public static string Run()
    {
        var root = GameObject.Find("Boss2");
        if (!root) return "Boss2 not found";

        Transform body = root.transform.Find("Body");
        Transform torso = body.Find("Torso");
        Transform head = body.Find("Head");
        Transform halo = body.Find("Halo");
        Transform skirt = body.Find("Skirt");
        Transform sword = body.Find("Sword");
        Transform shoulderL = body.Find("Shoulder L");
        Transform shoulderR = body.Find("Shoulder R");
        Transform armL = body.Find("Arm L");
        Transform armR = body.Find("Arm R");
        if (!torso || !head || !halo || !skirt || !sword) return "model parts missing";

        // Chest group carries the head, shoulders and arms; the hips stay on Body.
        head.SetParent(torso, true);
        shoulderL.SetParent(torso, true);
        shoulderR.SetParent(torso, true);
        halo.SetParent(head, true);
        armL.SetParent(shoulderL, true);
        armR.SetParent(shoulderR, true);

        BuildArm(armL, "L", null);
        BuildArm(armR, "R", sword);

        var rig = root.GetComponent<Boss2Rig>();
        if (rig)
        {
            rig.body = body;
            rig.torso = torso;
            rig.head = head;
            rig.halo = halo;
            rig.skirt = skirt;
            rig.sword = sword;
            rig.shoulderL = shoulderL;
            rig.shoulderR = shoulderR;
            rig.armL = armL;
            rig.armR = armR;
            rig.elbowL = armL.Find("Pivot Elbow L");
            rig.elbowR = armR.Find("Pivot Elbow R");
            rig.handL = armL.Find("Pivot Elbow L/Pivot Hand L");
            rig.handR = armR.Find("Pivot Elbow R/Pivot Hand R");
        }

        return string.Format("reworked: torso twist {0}, arm R local {1}, sword local {2}",
            head.parent.name, armR.localPosition.ToString("F2"), sword.localPosition.ToString("F2"));
    }

    // Adds elbow/hand pivots inside one arm. Both meshes and the sword keep their world pose.
    static void BuildArm(Transform arm, string side, Transform sword)
    {
        Transform elbowMesh = arm.Find("Elbow");
        Transform gauntletMesh = arm.Find("Gauntlet");
        Transform knuckle = arm.Find("Knuckle");
        Vector3 elbowWorld = elbowMesh.position;
        Vector3 handWorld = sword ? sword.position : gauntletMesh.position;

        Transform elbowPivot = arm.Find("Pivot Elbow " + side);
        if (!elbowPivot) elbowPivot = Pivot("Pivot Elbow " + side, arm, elbowWorld);

        Transform handPivot = elbowPivot.Find("Pivot Hand " + side);
        if (!handPivot) handPivot = Pivot("Pivot Hand " + side, elbowPivot, handWorld);

        elbowMesh.SetParent(elbowPivot, true);
        gauntletMesh.SetParent(handPivot, true);
        if (knuckle) knuckle.SetParent(handPivot, true);
        if (sword) sword.SetParent(handPivot, true);
    }

    static Transform Pivot(string name, Transform parent, Vector3 world)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = world;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        return go.transform;
    }
}
