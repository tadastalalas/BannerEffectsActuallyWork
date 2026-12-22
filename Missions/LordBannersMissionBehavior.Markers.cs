using System.Collections.Generic;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace BannerEffectsActuallyWork.Missions;

// Every banner on the field, for the outlines and texts.
public partial class LordBannersMissionBehavior
{
    internal void CollectMarkers(List<BannerMarker> markers)
    {
        markers.Clear();
        if (_bannerLogic == null) return;

        Mission.TeamCollection teams = Mission.Teams;
        for (int t = 0; t < teams.Count; t++)
        {
            // The enemy can still be hidden: do not give his positions away.
            if (!Mission.IsDeploymentFinished && !teams[t].IsPlayerTeam && !teams[t].IsPlayerAlly) continue;

            MBList<Formation> formations = teams[t].FormationsIncludingSpecialAndEmpty;
            for (int f = 0; f < formations.Count; f++)
                CollectCarriedBanners(_bannerLogic, formations[f], markers);
        }

        for (int i = 0; i < _fallen.Count; i++)
        {
            FallenBanner fallen = _fallen[i];
            if (!fallen.Item.IsRemoved)
                markers.Add(new BannerMarker(null, fallen.Item, fallen.Item.WeaponCopy.Item, fallen.Formation, fallen.Owner, BannerMarkerState.OnGround));
        }
    }

    private void CollectCarriedBanners(BannerBearerLogic bannerLogic, Formation formation, List<BannerMarker> markers)
    {
        if (bannerLogic.GetFormationBanner(formation) == null) return;

        List<Agent> bearers = bannerLogic.GetFormationBannerBearers(formation);
        for (int i = 0; i < bearers.Count; i++)
        {
            Agent bearer = bearers[i];
            if (!bearer.IsActive() || bearer.Banner is not { } banner) continue;

            bool isWorking = bearer.Formation == formation || bearer.IsPlayerControlled;
            Formation shownFormation = isWorking ? formation : bearer.Formation ?? formation;
            markers.Add(new BannerMarker(bearer, null, banner, shownFormation, GetOwner(bannerLogic, formation), isWorking ? BannerMarkerState.Working : BannerMarkerState.Spare));
        }
    }
}
