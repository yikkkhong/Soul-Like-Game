using System.Threading.Tasks;
using UnityEngine;
using Soul;

public static class FeelTest
{
    public static async Task<string> Run()
    {
        if (!Application.isPlaying) return "NOT PLAYING";

        var boss = GameObject.Find("Boss2");
        var b = boss.GetComponent<Boss2>();
        var rig = boss.GetComponent<Boss2Rig>();
        var player = GameObject.Find("Player - Wisp Core");
        var vitals = player.GetComponent<CoreVitals>();
        var blade = player.GetComponent<CoreBlade>();

        Vector3 fwd = boss.transform.forward; fwd.y = 0f; fwd.Normalize();
        Vector3 spot = boss.transform.position + fwd * 2.6f;
        spot.y = player.transform.position.y;
        player.transform.position = spot;

        string log = "";
        Boss2.State last = b.Current;
        float start = Time.unscaledTime;
        int hp0 = Mathf.RoundToInt(vitals.Health);
        bool wasStop = false;
        int stops = 0;
        float stopStart = 0f, stopTotal = 0f;
        float minBlade = 99f;

        vitals.Damaged += src =>
        {
            Vector3 p = player.transform.position + Vector3.up;
            log += string.Format("\n  HIT  blade {0:F2}m, playerDist {1:F2}m",
                rig.BladeDistance(p), Vector3.Distance(player.transform.position, boss.transform.position));
        };

        while (Time.unscaledTime - start < 10f)
        {
            var s = b.Current;
            if (s != last)
            {
                if (last == Boss2.State.ProbeSlash || last == Boss2.State.ProbeA2Slash)
                    log += string.Format("\n  {0} min blade {1:F2}m", last, minBlade);
                if (s == Boss2.State.ProbeSlash || s == Boss2.State.ProbeA2Slash) minBlade = 99f;

                log += string.Format("\n{0:F2}s {1} -> {2}", Time.unscaledTime - start, last, s);
                last = s;
            }

            if (s == Boss2.State.ProbeSlash || s == Boss2.State.ProbeA2Slash)
                minBlade = Mathf.Min(minBlade, rig.BladeDistance(player.transform.position + Vector3.up));

            bool stop = blade.impact.clock.HitStopped;
            if (stop && !wasStop) { stops++; stopStart = Time.unscaledTime; }
            if (!stop && wasStop) stopTotal += Time.unscaledTime - stopStart;
            wasStop = stop;

            await Task.Yield();
        }

        return log
            + "\nplayer " + hp0 + " -> " + Mathf.RoundToInt(vitals.Health)
            + "\nboss " + Mathf.RoundToInt(b.Health) + "/" + Mathf.RoundToInt(b.MaxHealth)
            + "\nhitstop: " + stops + " x, " + (stopTotal * 1000f).ToString("F0") + "ms"
            + "\nstate " + b.Current;
    }
}
