using UnityEngine;
namespace Soul
{
    public sealed class CoreExecutionSight : MonoBehaviour
    {
        public ThresholdWarden boss;
        public GameObject executePrompt;
        public LineRenderer reticle;
        void LateUpdate()
        {
            if (TimeManager.GameplaySuspended) return;
            reticle.enabled = boss.State == WardenState.Exposed && !boss.Execution.Active;
            if (executePrompt) executePrompt.SetActive(reticle.enabled && boss.InExecutionRange);
            if (!reticle.enabled) return;
            var camera = boss.ward.player.motor.view.transform;
            transform.SetPositionAndRotation(boss.core.transform.position+(camera.position-boss.core.transform.position).normalized*.6f,camera.rotation);
            transform.localScale = Vector3.one*(1.06f+.13f*Mathf.Sin(TimeManager.GameTime*9f));
        }
    }
}
