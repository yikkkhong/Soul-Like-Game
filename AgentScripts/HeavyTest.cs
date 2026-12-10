using System.Threading.Tasks;
using UnityEngine;
using Soul;

public static class HeavyTest
{
    public static async Task<string> Run()
    {
        if (!Application.isPlaying) return "NOT PLAYING";

        var boss = GameObject.Find("Boss2");
        var b = boss.GetComponent<Boss2>();
        var rig = boss.GetComponent<Boss2Rig>();
        var shock = boss.GetComponent<Boss2Shockwave>();
        var player = GameObject.Find("Player - Wisp Core");
        var vitals = player.GetComponent<CoreVitals>();
        var blade = player.GetComponent<CoreBlade>();

        Vector3 fwd = boss.transform.forward; fwd.y = 0f; fwd.Normalize();
        Vector3 spot = boss.transform.position + fwd * 5.2f;
        spot.y = player.transform.position.y;
        player.transform.position = spot;

        string log = "";
        Boss2.State last = b.Current;
        float start = Time.unscaledTime, enterHeavy = -1f;
        int hp0 = Mathf.RoundToInt(vitals.Health);
        bool windShot = false, impactShot = false;
        float minBlade = 99f;
        bool sawRing = false;

        vitals.Damaged += src =>
        {
            log += string.Format("\n  HIT  playerDist {0:F2}m, blade {1:F2}m, shock {2}",
                Vector3.Distance(player.transform.position, boss.transform.position),
                rig.BladeDistance(player.transform.position + Vector3.up),
                shock ? shock.name : "none");
        };

        while (Time.unscaledTime - start < 12f)
        {
            var s = b.Current;
            if (s != last)
            {
                if (s == Boss2.State.HeavyWindup) enterHeavy = Time.unscaledTime;
                if (s == Boss2.State.HeavySlash)
                    log += string.Format("\n  {0:F2}s HeavySlash starts", Time.unscaledTime - start);
                if (s == Boss2.State.HeavyImpact)
                {
                    log += string.Format("\n  {0:F2}s HeavyImpact, dist {1:F2}m",
                        Time.unscaledTime - start,
                        Vector3.Distance(player.transform.position, boss.transform.position));
                }
                log += string.Format("\n{0:F2}s {1} -> {2}", Time.unscaledTime - start, last, s);
                last = s;
            }

            if (s == Boss2.State.HeavyWindup && !windShot && enterHeavy > 0f &&
                Time.unscaledTime - enterHeavy > 0.9f)
            {
                windShot = true;
                ScreenCapture.CaptureScreenshot(
                    "D:/Location_C/Documents/game develop/Unity/unity 20/soul/Screenshots/heavy_windup.png");
            }

            if (s == Boss2.State.HeavyImpact && !impactShot &&
                Time.unscaledTime - enterHeavy > 1.2f)
            {
                impactShot = true;
                ScreenCapture.CaptureScreenshot(
                    "D:/Location_C/Documents/game develop/Unity/unity 20/soul/Screenshots/heavy_impact.png");
            }

            if (s == Boss2.State.HeavySlash)
                minBlade = Mathf.Min(minBlade, rig.BladeDistance(player.transform.position + Vector3.up));

            if (shock)
            {
                var ring = shock.GetComponentInChildren<LineRenderer>();
                if (ring && ring.enabled) sawRing = true;
            }

            await Task.Yield();
        }

        return log
            + "\nplayer " + hp0 + " -> " + Mathf.RoundToInt(vitals.Health)
            + "\nheavy min blade " + minBlade.ToString("F2") + "m"
            + "\nshock ring seen " + sawRing
            + "\nstate " + b.Current;
    }
}
