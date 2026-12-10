using UnityEngine;

// Applies one frozen attack pose. Pass the method name as the entry script argument.
public static class PoseShot
{
    public static string Windup() => Apply(r => r.Windup(1f));

    public static string SlashMid() => Apply(r =>
    {
        r.Windup(1f);
        r.Capture();
        r.Slash(0.55f);
    });

    public static string SlashHit() => Apply(r =>
    {
        r.Windup(1f);
        r.Capture();
        r.Slash(0.92f);
    });

    public static string A2Windup() => Apply(r =>
    {
        r.Capture();
        r.A2Windup(1f);
    });

    public static string A2SlashHit() => Apply(r =>
    {
        r.A2Windup(1f);
        r.Capture();
        r.A2Slash(0.92f);
    });

    static string Apply(System.Action<Boss2Rig> pose)
    {
        var boss = GameObject.Find("Boss2");
        var rig = boss.GetComponent<Boss2Rig>();
        rig.Drift(0.35f);
        rig.Capture();
        pose(rig);
        return "ok";
    }
}
