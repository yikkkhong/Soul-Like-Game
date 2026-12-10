using System.Text;
using UnityEngine;

public static class InspectSword
{
    public static string Run()
    {
        var sword = GameObject.Find("Boss2").transform
            .Find("Body/Torso/Shoulder R/Arm R/Pivot Elbow R/Pivot Hand R/Sword");
        if (!sword) return "no sword";
        var sb = new StringBuilder();
        foreach (var t in sword.GetComponentsInChildren<Transform>(true))
        {
            var r = t.GetComponent<MeshRenderer>();
            sb.Append("\n").Append(t.name).Append("  localPos=").Append(t.localPosition.ToString("F2"))
              .Append("  scale=").Append(t.localScale.ToString("F2"));
            if (r) sb.Append("  mat=").Append(r.sharedMaterial ? r.sharedMaterial.name : "none");
        }
        return sb.ToString();
    }
}
