using System.Threading.Tasks;
using UnityEngine;
using Soul;

public static class HurtTest
{
    public static async Task<string> Run()
    {
        if (!Application.isPlaying) return "NOT PLAYING";

        var boss = GameObject.Find("Boss2");
        var b = boss.GetComponent<Boss2>();
        var rig = boss.GetComponent<Boss2Rig>();
        var player = GameObject.Find("Player - Wisp Core");

        Vector3 fwd = boss.transform.forward; fwd.y = 0f; fwd.Normalize();
        Vector3 spot = boss.transform.position + fwd * 8f;
        spot.y = player.transform.position.y;
        player.transform.position = spot;
        await Task.Yield();
        await Task.Yield();

        Vector3 before = rig.body.localPosition;
        Vector3 incoming = (boss.transform.position - player.transform.position).normalized;
        b.ReceiveStrike(20f, WardStrike.HeavySlash, player.transform.position + Vector3.up, incoming);
        await Task.Yield();
        await Task.Yield();
        Vector3 kicked = rig.body.localPosition;

        float start = Time.unscaledTime;
        while (Time.unscaledTime - start < 0.4f) await Task.Yield();
        Vector3 settled = rig.body.localPosition;

        return "health " + Mathf.RoundToInt(b.Health) + "/" + Mathf.RoundToInt(b.MaxHealth)
            + "\nbody rest " + before.ToString("F3")
            + "\nbody hit  " + kicked.ToString("F3")
            + "\nbody back " + settled.ToString("F3");
    }
}
