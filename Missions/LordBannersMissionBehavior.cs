using System;
using System.Collections.Generic;
using BannerEffectsActuallyWork.Core;
using BannerEffectsActuallyWork.Diagnostics;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace BannerEffectsActuallyWork.Missions;

// BEAW-FEATURE: AI formations carry their lords' banners, a banner goes with its bearer into another formation, soldiers pick fallen banners up, reinforcements bring new ones | gate: setting:AiFormationsCarryBanners, setting:PickUpDistance, setting:ReinforcementsBringBanners (going with the bearer: always)
public partial class LordBannersMissionBehavior : MissionBehavior
{
    public override MissionBehaviorType BehaviorType => MissionBehaviorType.Other;

    // Whose banner each formation carries.
    private readonly Dictionary<Formation, Agent> _owners = new();

    // Formations whose banner fell and was not recovered: they wait for a comrade or for reinforcements, no other lord steps in.
    private readonly HashSet<Formation> _lost = [];

    // Lords whose banner fell and was not recovered: they have none to give until reinforcements bring a new one.
    private readonly HashSet<Agent> _lordsWithLostBanner = [];

    // Lords who brought a banner and have fallen or fled: their men bring no new one. A removed agent still points into the game's memory, so asking him later whether he is active is not safe.
    private readonly HashSet<Agent> _fallenLords = [];

    private readonly List<FallenBanner> _fallen = [];

    // Banners picked up since the last frame, each with the man who has it now.
    private readonly List<(Agent Bearer, FallenBanner Banner)> _recovered = [];
    private readonly Dictionary<Team, BannerCounters> _counters = new();
    private BannerBearerLogic? _bannerLogic;
    private float _sinceLastCheck;
    private bool _checkedInBattle;

    // False in missions without banner bearers (towns, arenas, hideouts, naval battles).
    internal bool IsActive => _bannerLogic != null;

    // The battle report waits for the first check, so that it shows the banners raised by it.
    internal bool IsReadyForReport => _bannerLogic == null || _checkedInBattle;

    private string Time => $"[{(int)Mission.CurrentTime}s]";

    public override void AfterStart()
    {
        base.AfterStart();

        if (Mission.IsNavalBattle || !BannerControllers.IsSupported) return;

        _bannerLogic = Mission.GetMissionBehavior<BannerBearerLogic>();
        if (_bannerLogic == null) return;

        Mission.OnItemDrop += OnItemDrop;
        Mission.OnItemPickUp += OnItemPickUp;
    }

    public override void OnAgentRemoved(Agent affectedAgent, Agent affectorAgent, AgentState agentState, KillingBlow blow)
    {
        base.OnAgentRemoved(affectedAgent, affectorAgent, agentState, blow);

        if (affectedAgent is { IsHero: true, FormationBanner: not null })
            _fallenLords.Add(affectedAgent);
    }

    protected override void OnEndMission()
    {
        base.OnEndMission();

        if (_bannerLogic != null)
            LogBannersLeftBehind();
    }

    public override void OnRemoveBehavior()
    {
        base.OnRemoveBehavior();
        Stop();
    }

    public override void OnMissionTick(float dt)
    {
        base.OnMissionTick(dt);

        if (_bannerLogic == null || Mission.MissionEnded) return;

        try
        {
            SettleRecoveredBanners(_bannerLogic);
            GuideRunners();

            // The first check of the battle comes at once: the AI is about to regroup.
            _sinceLastCheck += dt;
            bool isFirstBattleCheck = Mission.IsDeploymentFinished && !_checkedInBattle;
            if (_sinceLastCheck < Balance.BannerCheckInterval && !isFirstBattleCheck) return;

            _sinceLastCheck = 0f;
            Check(_bannerLogic);
            _checkedInBattle = Mission.IsDeploymentFinished;
        }
        catch (Exception ex)
        {
            // The battle goes on with the game's own banner rules.
            BeawLog.Error("Banner check failed. The mod does nothing more in this battle.", ex);
            Stop();
        }
    }

    internal BannerCounters GetCounters(Team team)
    {
        if (!_counters.TryGetValue(team, out BannerCounters? counters))
        {
            counters = new BannerCounters();
            _counters[team] = counters;
        }

        return counters;
    }

    private void Stop()
    {
        if (_bannerLogic == null) return;

        Mission.OnItemDrop -= OnItemDrop;
        Mission.OnItemPickUp -= OnItemPickUp;
        _bannerLogic = null;
    }

    private void Check(BannerBearerLogic bannerLogic)
    {
        ForgetVanishedBanners();

        Mission.TeamCollection teams = Mission.Teams;
        for (int i = 0; i < teams.Count; i++)
        {
            Team team = teams[i];
            if (team.ActiveAgents.Count == 0) continue;

            bool isLedByGame = IsLedByGame(team);
            if (!isLedByGame && !Mission.IsDeploymentFinished) continue;

            FindUnknownOwners(bannerLogic, team);
            FollowBearers(bannerLogic, team);
            if (isLedByGame && ModSettings.AiFormationsCarryBanners)
                RaiseLordBanners(bannerLogic, team);
        }

        if (Mission.IsDeploymentFinished)
            SendRunners(bannerLogic);
    }

    // The player assigns captains and their banners himself in the Order of Battle; every other team is the game's business.
    private bool IsLedByGame(Team team) =>
        team != Mission.PlayerTeam || !MissionGameModels.Current.BattleInitializationModel.CanPlayerSideDeployWithOrderOfBattle();

    // AI tactics split and merge formations before and during the battle. The game leaves the banner with the formation its bearer came from.
    private void FollowBearers(BannerBearerLogic bannerLogic, Team team)
    {
        MBList<Formation> formations = team.FormationsIncludingSpecialAndEmpty;
        for (int i = 0; i < formations.Count; i++)
        {
            Formation formation = formations[i];
            if (formation.CountOfUnits == 0)
                _lost.Remove(formation);

            if (bannerLogic.GetFormationBanner(formation) == null) continue;

            List<Agent> bearers = bannerLogic.GetFormationBannerBearers(formation);
            for (int b = 0; b < bearers.Count; b++)
            {
                Agent bearer = bearers[b];
                Formation? newFormation = bearer.Formation;
                if (newFormation == null || newFormation == formation || newFormation.Team != team || !bearer.IsActive()) continue;

                // A banner in the player's own hands works for its formation wherever he stands, as long as that formation has men.
                if (bearer.IsPlayerControlled && formation.CountOfUnits > 0) continue;

                if (bannerLogic.GetActiveBanner(newFormation) == null)
                    Follow(bannerLogic, bearer, formation, newFormation, GetOwner(bannerLogic, formation));
            }
        }
    }

    // The banner in this man's hands, and its lord, belong to the new formation from here on.
    private void Follow(BannerBearerLogic bannerLogic, Agent bearer, Formation oldFormation, Formation newFormation, Agent? owner)
    {
        if (bearer.Banner is not { } banner || !BannerControllers.MoveCarriedBanner(bannerLogic, bearer, newFormation)) return;

        ForgetBanner(bannerLogic, oldFormation, banner, owner);
        SetOwner(newFormation, owner);
        _lost.Remove(newFormation);
        GetCounters(newFormation.Team).Followed++;
        if (ModSettings.LoggingEnabled)
            BeawLog.Debug($"{Time} {BannerLogText.DescribeTeam(newFormation.Team)}: the banner of {BannerLogText.NameFormation(oldFormation)} went with its bearer to {BannerLogText.DescribeFormation(newFormation, bannerLogic)}");
    }

    private void ForgetBanner(BannerBearerLogic bannerLogic, Formation formation, ItemObject banner, Agent? owner)
    {
        if (_owners.TryGetValue(formation, out Agent? knownOwner) && knownOwner == owner)
            _owners.Remove(formation);

        BannerControllers.ForgetBanner(bannerLogic, formation, banner);
    }

    private void SetOwner(Formation formation, Agent? owner)
    {
        if (owner == null)
            _owners.Remove(formation);
        else
            _owners[formation] = owner;
    }

    private Agent? GetOwner(BannerBearerLogic bannerLogic, Formation formation)
    {
        if (_owners.TryGetValue(formation, out Agent? owner)) return owner;

        // Not given by this mod: the game gives a formation its captain's banner.
        Agent? captain = formation.Captain;
        if (captain?.FormationBanner == null || captain.FormationBanner != bannerLogic.GetFormationBanner(formation)) return null;

        // The player can still change his captains during the deployment.
        if (Mission.IsDeploymentFinished || IsLedByGame(formation.Team))
            _owners[formation] = captain;

        return captain;
    }

    // The game gives a captain's banner to his formation before the AI splits the cavalry. The split can move him away without his banner,
    // and nothing in the game says whose it is any more. Without this his banner would be raised a second time.
    private void FindUnknownOwners(BannerBearerLogic bannerLogic, Team team)
    {
        bool areLordsCollected = false;
        MBList<Formation> formations = team.FormationsIncludingSpecialAndEmpty;
        for (int i = 0; i < formations.Count; i++)
        {
            Formation formation = formations[i];
            if (bannerLogic.GetFormationBanner(formation) is not { } banner || GetOwner(bannerLogic, formation) != null) continue;

            List<Agent> bearers = bannerLogic.GetFormationBannerBearers(formation);
            if (bearers.Count == 0) continue;

            if (!areLordsCollected)
            {
                CollectLordsInUse(bannerLogic, team);
                areLordsCollected = true;
            }

            if (FindUnusedLord(team, banner, bearers[0]) is not { } lord) continue;

            _owners[formation] = lord;
            _lordsInUse.Add(lord);
            if (ModSettings.LoggingEnabled)
                BeawLog.Debug($"{Time} {BannerLogText.DescribeTeam(team)}: the banner in {BannerLogText.NameFormation(formation)} is the one of {lord.Name}, who is not its captain");
        }
    }

    // Several lords can own the same banner: the bearer's own lord comes first.
    private Agent? FindUnusedLord(Team team, ItemObject banner, Agent bearer)
    {
        Agent? found = null;
        MBReadOnlyList<Agent> agents = team.ActiveAgents;
        for (int i = 0; i < agents.Count; i++)
        {
            Agent agent = agents[i];
            if (!agent.IsHero || agent.FormationBanner != banner || _lordsInUse.Contains(agent) || _lordsWithLostBanner.Contains(agent)) continue;

            if (agent.Origin?.BattleCombatant == bearer.Origin?.BattleCombatant) return agent;

            found ??= agent;
        }

        return found;
    }

    // The formation in which somebody carries this lord's banner. A fallen lord has no team any more, so the caller names it.
    internal Formation? FindFormationWithBannerOf(BannerBearerLogic bannerLogic, Team team, Agent lord)
    {
        MBList<Formation> formations = team.FormationsIncludingSpecialAndEmpty;
        for (int i = 0; i < formations.Count; i++)
        {
            if (GetOwner(bannerLogic, formations[i]) == lord && bannerLogic.GetFormationBannerBearers(formations[i]).Count > 0) return formations[i];
        }

        return null;
    }
}
