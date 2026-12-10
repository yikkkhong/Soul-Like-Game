using UnityEngine;

public static class WireBoss2Hands
{
    public static string Run()
    {
        var root = GameObject.Find("Boss2");
        if (!root) return "Boss2 not found";
        var rig = root.GetComponent<Boss2Rig>();
        Transform armL = rig.armL, armR = rig.armR;
        if (!armL || !armR) return "arms missing";
        rig.handL = armL.Find("Pivot Elbow L/Pivot Hand L");
        rig.handR = armR.Find("Pivot Elbow R/Pivot Hand R");
        return "hands wired: " + (rig.handL ? rig.handL.name : "null") + " / " +
               (rig.handR ? rig.handR.name : "null");
    }
}
