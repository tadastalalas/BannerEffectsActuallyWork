using BannerEffectsActuallyWork.Core;
using BannerEffectsActuallyWork.Diagnostics;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace BannerEffectsActuallyWork.Missions;

// Reinforcements: which soldier brings which lord's banner. Called by the patches on BannerBearerLogic.
public partial class LordBannersMissionBehavior
{
    // The player's formations get back only a banner they had. AI formations may also get their first one, but not for a handful of strays.
    internal bool NeedsBanner(Formation formation)
    {
        if (_bannerLogic == null || !Mission.IsDeploymentFinished || formation.Team == null || _bannerLogic.GetActiveBanner(formation) != null)
            return false;

        bool hadBanner = _bannerLogic.GetFormationBanner(formation) != null;
        return IsLedByGame(formation.Team)
            ? formation.CountOfUnits >= Balance.MinTroopsForLordBanner && (hadBanner || ModSettings.AiFormationsCarryBanners)
            : hadBanner;
    }

    // True: this soldier arrives with the banner of his own lord. False: his lord has none to give, he arrives as a normal soldier.
    internal bool TryBringBanner(Formation formation, IAgentOriginBase soldier)
    {
        if (_bannerLogic == null || soldier.BattleCombatant is not { } party || FindLordForReinforcement(_bannerLogic, formation, party) is not { } lord)
            return false;

        if (!BannerControllers.SetNextBanner(_bannerLogic, formation, lord.FormationBanner)) return false;

        _owners[formation] = lord;
        _lost.Remove(formation);
        _lordsWithLostBanner.Remove(lord);
        GetCounters(formation.Team).Brought++;
        if (ModSettings.LoggingEnabled)
        {
            BeawLog.Debug($"{Time} {BannerLogText.DescribeTeam(formation.Team)}: reinforcement {soldier.Troop?.Name} brings the banner of {lord.Name} " +
                          $"to {BannerLogText.NameFormation(formation)}: {BannerLogText.DescribeBanner(lord.FormationBanner)}");
        }

        return true;
    }

    // The lord must still be fighting, and nobody may be carrying his banner. The formation's old banner comes first.
    private Agent? FindLordForReinforcement(BannerBearerLogic bannerLogic, Formation formation, IBattleCombatant party)
    {
        Agent? oldOwner = GetOwner(bannerLogic, formation);
        if (oldOwner != null && CanSendBanner(bannerLogic, oldOwner, party)) return oldOwner;
        if (!IsLedByGame(formation.Team)) return null;

        FormationRole troopType = FormationRoles.GetMainTroopType(formation);
        MBReadOnlyList<Agent> agents = formation.Team.ActiveAgents;
        Agent? best = null;
        for (int i = 0; i < agents.Count; i++)
        {
            Agent agent = agents[i];
            if (!agent.IsHero || !CanSendBanner(bannerLogic, agent, party) || !BannerFit.IsUseful(agent.FormationBanner, troopType)) continue;

            if (best == null || agent.FormationBanner.BannerComponent.BannerLevel > best.FormationBanner.BannerComponent.BannerLevel)
                best = agent;
        }

        return best;
    }

    private bool CanSendBanner(BannerBearerLogic bannerLogic, Agent lord, IBattleCombatant party) =>
        lord.FormationBanner != null && !_fallenLords.Contains(lord) && lord.Origin?.BattleCombatant == party && !IsBannerCarried(bannerLogic, lord);

    // Only for lords who are still fighting.
    private bool IsBannerCarried(BannerBearerLogic bannerLogic, Agent lord) => FindFormationWithBannerOf(bannerLogic, lord.Team, lord) != null;

    // For the log: the same questions as above, asked again for a soldier who has just arrived without a banner.
    internal NoBannerReason ExplainNoBanner(Formation formation, IAgentOriginBase soldier)
    {
        if (_bannerLogic == null || _bannerLogic.GetActiveBanner(formation) != null) return NoBannerReason.NotWaiting;

        bool isLedByGame = IsLedByGame(formation.Team);
        if (_bannerLogic.GetFormationBanner(formation) == null && !(isLedByGame && ModSettings.AiFormationsCarryBanners)) return NoBannerReason.NotWaiting;
        if (!ModSettings.ReinforcementsBringBanners) return NoBannerReason.SwitchedOff;

        // He is already one of them: without him they were one fewer.
        if (isLedByGame && formation.CountOfUnits <= Balance.MinTroopsForLordBanner) return NoBannerReason.FormationTooSmall;
        if (soldier.BattleCombatant is not { } party) return NoBannerReason.NoLordWithBanner;

        NoBannerReason reason = NoBannerReason.NoLordWithBanner;
        foreach (Agent lord in _fallenLords)
        {
            if (lord.Origin?.BattleCombatant == party)
                reason = NoBannerReason.LordGone;
        }

        Agent? oldOwner = GetOwner(_bannerLogic, formation);
        FormationRole troopType = FormationRoles.GetMainTroopType(formation);
        MBReadOnlyList<Agent> agents = formation.Team.ActiveAgents;
        for (int i = 0; i < agents.Count; i++)
        {
            Agent lord = agents[i];
            if (!lord.IsHero || lord.FormationBanner == null || lord.Origin?.BattleCombatant != party || (!isLedByGame && lord != oldOwner)) continue;

            NoBannerReason ownReason = IsBannerCarried(_bannerLogic, lord)
                ? NoBannerReason.BannerInUse
                : lord != oldOwner && !BannerFit.IsUseful(lord.FormationBanner, troopType)
                    ? NoBannerReason.BonusUseless
                    : NoBannerReason.NotAsked;
            if (ownReason > reason)
                reason = ownReason;
        }

        return reason;
    }
}
