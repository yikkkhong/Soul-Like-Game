using UnityEngine;

namespace Soul
{
    /// <summary>
    /// Threshold-warden specific presentation layered on the shared boss HUD.
    /// </summary>
    public sealed class WardenHud : BossHud
    {
        const string UnboundTitle = "THRESHOLD WARDEN — UNBOUND";

        ThresholdWarden Warden => boss as ThresholdWarden;
        bool unbound;

        protected override bool SnapTrail => Warden != null && Warden.State == WardenState.Transforming;

        protected override void OnHudEnabled() => unbound = false;

        protected override void OnHudTick(float healthFraction)
        {
            var warden = Warden;
            if (unbound || warden == null) return;
            if (warden.State != WardenState.Transforming && !warden.PhaseTwo) return;
            unbound = true;
            if (encounterTitle) encounterTitle.text = UnboundTitle;
            if (health) health.color = new Color(.86f, .075f, .12f);
        }

        public override void PrepareGlyphs()
        {
            base.PrepareGlyphs();
            if (encounterTitle && encounterTitle.font && encounterTitle.font.dynamic)
                encounterTitle.font.RequestCharactersInTexture(UnboundTitle, encounterTitle.fontSize, encounterTitle.fontStyle);
        }
    }
}
