using System.Threading.Tasks;
using UnityEngine;
using Soul;

// Drives one swing frame by frame with Boss2 off so the blade trail can be seen.
public static class TrailShot
{
    public static async Task<string> Run()
    {
        if (!Application.isPlaying) return "NOT PLAYING";

        var boss = GameObject.Find("Boss2");
        var b = boss.GetComponent<Boss2>();
        var rig = boss.GetComponent<Boss2Rig>();
        var player = GameObject.Find("Player - Wisp Core");
        var blade = player.GetComponent<CoreBlade>();
        b.enabled = false;

        if (blade && blade.impact)
            rig.SetTrailMaterial(blade.impact.cyan);

        Vector3 fwd = boss.transform.forward; fwd.y = 0f; fwd.Normalize();
        Vector3 spot = boss.transform.position + fwd * 3.0f;
        spot.y = player.transform.position.y;
        player.transform.position = spot;

        float wait = Time.unscaledTime;
        while (Time.unscaledTime - wait < 1.2f) await Task.Yield();

        rig.Drift(0.35f);
        rig.Capture();
        rig.Recover(1f);
        await Task.Yield();

        float t = 0f, windup = 0.55f;
        while (t < windup)
        {
            t += Time.deltaTime;
            rig.Windup(Mathf.Clamp01(t / windup));
            await Task.Yield();
        }

        rig.Windup(1f);
        rig.Capture();
        rig.TrailOn();

        float slash = 0.14f;
        t = 0f;
        bool shot = false;
        while (t < slash)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / slash);
            rig.Slash(p);
            if (!shot && p >= 0.62f)
            {
                shot = true;
                ScreenCapture.CaptureScreenshot(
                    "D:/Location_C/Documents/game develop/Unity/unity 20/soul/Screenshots/trail_slash.png");
            }
            await Task.Yield();
        }

        rig.Slash(1f);
        await Task.Yield();
        await Task.Yield();
        rig.TrailOff();
        await Task.Yield();

        return "trail material " + (rig.trailMaterial ? rig.trailMaterial.name : "none")
            + ", emitting " + rig.GetComponentInChildren<TrailRenderer>().emitting;
    }
}
