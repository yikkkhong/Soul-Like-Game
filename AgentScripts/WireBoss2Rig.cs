using UnityEngine;

public static class WireBoss2Rig
{
    public static string Run()
    {
        var root = GameObject.Find("Boss2");
        if (!root) return "Boss2 not found";
        var boss = root.GetComponent<Boss2>();
        var rig = root.GetComponent<Boss2Rig>();
        boss.rig = rig;
        return "rig wired: " + (boss.rig ? boss.rig.name : "null");
    }
}
