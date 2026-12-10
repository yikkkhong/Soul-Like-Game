using UnityEditor;
using UnityEngine;
using Soul;

public static class WireBoss2Heavy
{
    public static string Run()
    {
        var root = GameObject.Find("Boss2");
        if (!root) return "Boss2 not found";
        var shock = root.GetComponent<Boss2Shockwave>();
        if (!shock) return "Boss2Shockwave missing";

        shock.player = GameObject.Find("Player - Wisp Core").GetComponent<CoreBlade>();
        shock.material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Threshold Art/Amber filament.mat");
        root.GetComponent<Boss2>().shockwave = shock;

        return "shock wired; player " + (shock.player ? shock.player.name : "null")
            + ", material " + (shock.material ? shock.material.name : "null");
    }
}
