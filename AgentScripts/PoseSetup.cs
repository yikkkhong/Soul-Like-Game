using System.Threading.Tasks;
using UnityEngine;
using Soul;

// Puts the camera in front of the duelist and leaves the boss disabled so poses can be captured.
public static class PoseSetup
{
    public static async Task<string> Run()
    {
        if (!Application.isPlaying) return "NOT PLAYING";

        var boss = GameObject.Find("Boss2");
        var b = boss.GetComponent<Boss2>();
        b.enabled = false;
        var rig = boss.GetComponent<Boss2Rig>();
        var player = GameObject.Find("Player - Wisp Core");

        Vector3 fwd = boss.transform.forward; fwd.y = 0f; fwd.Normalize();
        Vector3 spot = boss.transform.position + fwd * 3.0f;
        spot.y = player.transform.position.y;
        player.transform.position = spot;

        float start = Time.unscaledTime;
        while (Time.unscaledTime - start < 2.2f) await Task.Yield();

        rig.Drift(0.35f);
        rig.Capture();
        rig.Recover(1f);

        return "ready @ " + player.transform.position.ToString("F2");
    }
}
