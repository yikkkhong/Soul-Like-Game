using System.Threading.Tasks;
using UnityEngine;
using Soul;

public static class HeavyWaveShot
{
    public static async Task<string> Run()
    {
        if (!Application.isPlaying) return "NOT PLAYING";

        var boss = GameObject.Find("Boss2");
        var b = boss.GetComponent<Boss2>();
        var player = GameObject.Find("Player - Wisp Core");

        Vector3 fwd = boss.transform.forward; fwd.y = 0f; fwd.Normalize();
        Vector3 spot = boss.transform.position + fwd * 5.2f;
        spot.y = player.transform.position.y;
        player.transform.position = spot;
        b.health = b.maxHealth;

        float start = Time.unscaledTime, impactAt = -1f, wave = -1f;
        bool impactShot = false, waveShot = false;
        Boss2.State last = b.Current;

        while (Time.unscaledTime - start < 12f)
        {
            var s = b.Current;
            if (s != last)
            {
                if (s == Boss2.State.HeavyImpact) impactAt = Time.unscaledTime;
                last = s;
            }

            if (s == Boss2.State.HeavyImpact && !impactShot && Time.unscaledTime - impactAt > 0.05f)
            {
                impactShot = true;
                ScreenCapture.CaptureScreenshot(
                    "D:/Location_C/Documents/game develop/Unity/unity 20/soul/Screenshots/heavy_hit.png");
            }

            if (s == Boss2.State.HeavyImpact && !waveShot && Time.unscaledTime - impactAt > 0.26f)
            {
                waveShot = true;
                var ring = boss.GetComponent<Boss2Shockwave>().GetComponentInChildren<LineRenderer>();
                wave = ring ? ring.transform.localScale.x : -1f;
                ScreenCapture.CaptureScreenshot(
                    "D:/Location_C/Documents/game develop/Unity/unity 20/soul/Screenshots/heavy_wave.png");
            }

            await Task.Yield();
        }

        return "wave radius at shot " + wave.ToString("F2") + "m, state " + b.Current;
    }
}
