using UnityEngine;

public static class TuneBoss2
{
    public static string Run()
    {
        var root = GameObject.Find("Boss2");
        var b = root.GetComponent<Boss2>();
        b.hitWindowStart = 0.25f;
        b.hitWindowEnd = 0.98f;
        b.bladeHitRadius = 0.85f;
        b.probeHitstop = 0.07f;
        b.probeA2Hitstop = 0.09f;
        return "tuned";
    }
}
