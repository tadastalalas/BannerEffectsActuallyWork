using System.Collections.Generic;
using BannerEffectsActuallyWork.Core;
using BannerEffectsActuallyWork.Diagnostics;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.ComponentInterfaces;

namespace BannerEffectsActuallyWork.Missions;

// AI formations: whose banner is raised and by whom.
public partial class LordBannersMissionBehavior
{
    // Refilled when a formation needs a banner; fields only to avoid allocations.
    private readonly HashSet<Agent> _lordsInUse = [];
    private readonly List<Agent> _spareLords = [];
    private readonly Dictionary<IBattleCombatant, int> _menPerParty = new();

    private void RaiseLordBanners(BannerBearerLogic bannerLogic, Team team)
    {
        if (!Mission.IsDeploymentFinished)
            RearrangeGameBanners(bannerLogic, team);

        bool areLordsCollected = false;
        MBList<Formation> formations = team.FormationsIncludingEmpty;
        for (int i = 0; i < formations.Count; i++)
        {
            Formation formation = formations[i];
            if (formation.CountOfUnits < Balance.MinTroopsForLordBanner || _lost.Contains(formation) || !IsWithoutBanner(bannerLogic, formation))
                continue;

            if (!areLordsCollected)
            {
                CollectSpareLords(bannerLogic, team);
                areLordsCollected = true;
            }

            if (_spareLords.Count == 0) return;

            CountMenPerParty(formation);
            Agent? lord = FindLordWithMostMen(formation);
            if (lord?.Origin?.BattleCombatant is not { } party || FindBearer(formation, party) is not { } bearer || !IsSafeToRaise(bearer))
                continue;

            if (RaiseBanner(bannerLogic, formation, lord, bearer))
                GetCounters(team).Raised++;

            _spareLords.Remove(lord);
        }
    }

    // Before the battle the game can still take a banner back from a bearer.
    private void RearrangeGameBanners(BannerBearerLogic bannerLogic, Team team)
    {
        // The general's banner, usually the best one, would only help his few bodyguards.
        Formation? bodyguard = team.BodyGuardFormation;
        if (bodyguard != null && bannerLogic.GetFormationBanner(bodyguard) != null)
        {
            BannerControllers.TakeBackBeforeBattle(bannerLogic, bodyguard);
            _owners.Remove(bodyguard);
        }

        MBList<Formation> formations = team.FormationsIncludingEmpty;
        for (int i = 0; i < formations.Count; i++)
        {
            Formation formation = formations[i];
            if (bannerLogic.GetActiveBanner(formation) == null || GetOwner(bannerLogic, formation) is not { } captain || captain.Origin?.BattleCombatant is not { } party)
                continue;

            // The flag shows the colours of its bearer's party: let one of the captain's own men carry it.
            List<Agent> bearers = bannerLogic.GetFormationBannerBearers(formation);
            if (bearers.Count == 0 || bearers[0].Origin?.BattleCombatant == party || FindBearer(formation, party) is not { } ownMan)
                continue;

            BannerControllers.TakeBackBeforeBattle(bannerLogic, formation);
            RaiseBanner(bannerLogic, formation, captain, ownMan);
        }
    }

    private bool RaiseBanner(BannerBearerLogic bannerLogic, Formation formation, Agent lord, Agent bearer)
    {
        if (!BannerControllers.Raise(bannerLogic, bearer, lord.FormationBanner))
        {
            // Not again every second: this formation waits for reinforcements.
            _lost.Add(formation);
            BeawLog.Warn($"{Time} {bearer.Name} could not raise the banner of {lord.Name} in {BannerLogText.NameFormation(formation)}.");
            return false;
        }

        _owners[formation] = lord;
        if (ModSettings.LoggingEnabled)
        {
            BeawLog.Debug($"{Time} {BannerLogText.DescribeTeam(formation.Team)}: {bearer.Name} raises the banner of {lord.Name} " +
                          $"({(lord.Formation == null ? "in no formation" : "stands in " + BannerLogText.NameFormation(lord.Formation))}) in {BannerLogText.DescribeFormation(formation, bannerLogic)}");
        }

        return true;
    }

    private void CollectLordsInUse(BannerBearerLogic bannerLogic, Team team)
    {
        _lordsInUse.Clear();
        MBList<Formation> formations = team.FormationsIncludingSpecialAndEmpty;
        for (int i = 0; i < formations.Count; i++)
        {
            if (GetOwner(bannerLogic, formations[i]) is { } owner && bannerLogic.GetFormationBannerBearers(formations[i]).Count > 0)
                _lordsInUse.Add(owner);
        }
    }

    // Every lord has one banner: it is used while somebody carries it, and gone once it was lost.
    private void CollectSpareLords(BannerBearerLogic bannerLogic, Team team)
    {
        CollectLordsInUse(bannerLogic, team);
        _spareLords.Clear();
        MBReadOnlyList<Agent> agents = team.ActiveAgents;
        for (int i = 0; i < agents.Count; i++)
        {
            Agent agent = agents[i];
            if (agent.IsHero && agent.FormationBanner != null && !_lordsInUse.Contains(agent) && !_lordsWithLostBanner.Contains(agent))
                _spareLords.Add(agent);
        }
    }

    private void CountMenPerParty(Formation formation)
    {
        _menPerParty.Clear();
        MBReadOnlyList<IFormationUnit> units = formation.UnitsWithoutLooseDetachedOnes;
        for (int i = 0; i < units.Count; i++)
        {
            if (units[i] is not Agent agent || !CanCarryBanner(agent, formation) || agent.Origin?.BattleCombatant is not { } party) continue;

            _menPerParty.TryGetValue(party, out int men);
            _menPerParty[party] = men + 1;
        }
    }

    // Only lords whose bonus does something for these troops. Several lords in one party: the better banner.
    private Agent? FindLordWithMostMen(Formation formation)
    {
        FormationRole troopType = FormationRoles.GetMainTroopType(formation);
        Agent? bestLord = null;
        int bestMen = 0;
        int bestLevel = 0;
        for (int i = 0; i < _spareLords.Count; i++)
        {
            Agent lord = _spareLords[i];
            if (lord.Origin?.BattleCombatant is not { } party || !_menPerParty.TryGetValue(party, out int men) || !BannerFit.IsUseful(lord.FormationBanner, troopType))
                continue;

            int level = lord.FormationBanner.BannerComponent.BannerLevel;
            if (men < bestMen || (men == bestMen && level <= bestLevel)) continue;

            bestLord = lord;
            bestMen = men;
            bestLevel = level;
        }

        return bestLord;
    }

    // The game's own preference decides between the men of the party (experienced, but not the very best).
    private static Agent? FindBearer(Formation formation, IBattleCombatant party)
    {
        BattleBannerBearersModel model = MissionGameModels.Current.BattleBannerBearersModel;
        MBReadOnlyList<IFormationUnit> units = formation.UnitsWithoutLooseDetachedOnes;
        Agent? best = null;
        int bestPriority = -1;
        for (int i = 0; i < units.Count; i++)
        {
            if (units[i] is not Agent agent || agent.Origin?.BattleCombatant != party || !CanCarryBanner(agent, formation)) continue;

            int priority = model.GetAgentBannerBearingPriority(agent);
            if (priority <= bestPriority) continue;

            best = agent;
            bestPriority = priority;
        }

        return best;
    }

    private static bool CanCarryBanner(Agent agent, Formation formation) =>
        agent.IsActive() && !agent.IsRunningAway && !agent.IsUsingGameObject && agent != formation.Captain &&
        agent.HasMount == formation.CalculateHasSignificantNumberOfMounted && agent.Equipment[EquipmentIndex.ExtraWeaponSlot].IsEmpty &&
        MissionGameModels.Current.BattleBannerBearersModel.CanAgentBecomeBannerBearer(agent);

    private bool IsSafeToRaise(Agent bearer) =>
        !Mission.IsDeploymentFinished || Mission.GetNearbyEnemyAgentCount(bearer.Team, bearer.Position.AsVec2, Balance.RaiseBannerEnemyDistance) == 0;
}
