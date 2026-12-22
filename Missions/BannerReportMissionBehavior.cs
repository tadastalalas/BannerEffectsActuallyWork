using System;
using System.Collections.Generic;
using System.Text;
using BannerEffectsActuallyWork.Core;
using BannerEffectsActuallyWork.Diagnostics;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace BannerEffectsActuallyWork.Missions;

// BEAW-FEATURE: the log lists every formation's and hero's banner when a battle starts, every banner lost or regained during it, and at the end how much of each team fought with a working banner and what this mod did; changes nothing in the battle | gate: setting:LoggingEnabled
public class BannerReportMissionBehavior : MissionBehavior
{
    public override MissionBehaviorType BehaviorType => MissionBehaviorType.Other;

    private static readonly int NoBannerReasonCount = Enum.GetValues(typeof(NoBannerReason)).Length;

    private readonly Dictionary<Formation, BannerState> _lastStates = new();
    private readonly Dictionary<Team, BannerCoverage> _coverage = new();

    // Reinforcement soldiers since the last sample whose formation waits for a banner: how many for each reason.
    private readonly Dictionary<Formation, int[]> _arrivedWithoutBanner = new();
    private BannerBearerLogic? _bannerLogic;
    private LordBannersMissionBehavior? _lordBanners;
    private float _sinceLastSample;
    private bool _started;

    public override void AfterStart()
    {
        base.AfterStart();
        _lordBanners = Mission.GetMissionBehavior<LordBannersMissionBehavior>();
    }

    public override void OnMissionTick(float dt)
    {
        base.OnMissionTick(dt);

        // Captains and banners are settled once the deployment is over and this mod has made its first check.
        if (!ModSettings.LoggingEnabled || !Mission.IsDeploymentFinished || Mission.MissionEnded || _lordBanners is { IsReadyForReport: false })
            return;

        if (!_started)
        {
            Start();
            return;
        }

        if (_bannerLogic == null)
            return;

        _sinceLastSample += dt;
        if (_sinceLastSample < Balance.BannerSampleInterval)
            return;

        Sample(_bannerLogic, _sinceLastSample);
        _sinceLastSample = 0f;
    }

    public override void OnAgentBuild(Agent agent, Banner? banner)
    {
        base.OnAgentBuild(agent, banner);

        if (_bannerLogic == null || !ModSettings.LoggingEnabled || agent is not { IsHuman: true, Team: not null }) return;

        GetCoverage(agent.Team).Reinforcements++;
        if (agent.IsHero)
            BeawLog.Debug($"{Time} Hero arrived as reinforcement, {BannerLogText.DescribeTeam(agent.Team)}: {BannerLogText.DescribeHero(agent, FindFormationWithBannerOf(agent, _bannerLogic))}");
        else
            CountArrivalWithoutBanner(agent);
    }

    public override void OnAgentRemoved(Agent affectedAgent, Agent affectorAgent, AgentState agentState, KillingBlow blow)
    {
        base.OnAgentRemoved(affectedAgent, affectorAgent, agentState, blow);

        if (_bannerLogic == null || !ModSettings.LoggingEnabled || affectedAgent is not { IsHero: true, FormationBanner: not null, Team: not null }) return;

        BeawLog.Debug($"{Time} {BannerLogText.DescribeTeam(affectedAgent.Team)}: lord {affectedAgent.Name} is out of the battle ({agentState}), his men bring no new banner from now on: " +
                      BannerLogText.DescribeBanner(affectedAgent.FormationBanner));
    }

    // Reinforcements arrive in waves: one line per formation and wave, written with the next sample.
    private void CountArrivalWithoutBanner(Agent soldier)
    {
        if (_lordBanners == null || soldier.Banner != null || soldier.Formation is not { } formation || soldier.Origin is not { } origin) return;

        NoBannerReason reason = _lordBanners.ExplainNoBanner(formation, origin);
        if (reason == NoBannerReason.NotWaiting) return;

        if (!_arrivedWithoutBanner.TryGetValue(formation, out int[]? soldiers))
        {
            soldiers = new int[NoBannerReasonCount];
            _arrivedWithoutBanner[formation] = soldiers;
        }

        soldiers[(int)reason]++;
    }

    private void ReportArrivalsWithoutBanner()
    {
        if (_arrivedWithoutBanner.Count == 0) return;

        foreach (KeyValuePair<Formation, int[]> entry in _arrivedWithoutBanner)
        {
            BeawLog.Debug($"{Time} {BannerLogText.DescribeTeam(entry.Key.Team)}: reinforcements for {BannerLogText.NameFormation(entry.Key)}, which waits for a banner. " +
                          $"Why they brought none: {BannerLogText.DescribeNoBannerReasons(entry.Value)}");
        }

        _arrivedWithoutBanner.Clear();
    }

    private Formation? FindFormationWithBannerOf(Agent hero, BannerBearerLogic bannerLogic) =>
        hero.FormationBanner == null || hero.Team == null ? null : _lordBanners?.FindFormationWithBannerOf(bannerLogic, hero.Team, hero);

    protected override void OnEndMission()
    {
        base.OnEndMission();

        if (_bannerLogic != null && ModSettings.LoggingEnabled)
            WriteSummary();
    }

    public override void OnRemoveBehavior()
    {
        base.OnRemoveBehavior();

        if (_bannerLogic == null)
            return;

        Mission.OnItemDrop -= OnItemDrop;
        Mission.OnItemPickUp -= OnItemPickUp;
        _bannerLogic = null;
    }

    private string Time => $"[{(int)Mission.CurrentTime}s]";

    // Towns, arenas and hideouts have no BannerBearerLogic: nothing to report there.
    private void Start()
    {
        _started = true;
        _bannerLogic = Mission.GetMissionBehavior<BannerBearerLogic>();
        if (_bannerLogic == null)
            return;

        Mission.OnItemDrop += OnItemDrop;
        Mission.OnItemPickUp += OnItemPickUp;
        WriteStartReport(_bannerLogic);
    }

    private void Sample(BannerBearerLogic bannerLogic, float seconds)
    {
        ReportArrivalsWithoutBanner();

        Mission.TeamCollection teams = Mission.Teams;
        for (int t = 0; t < teams.Count; t++)
        {
            MBList<Formation> formations = teams[t].FormationsIncludingSpecialAndEmpty;
            for (int f = 0; f < formations.Count; f++)
            {
                Formation formation = formations[f];
                if (formation.CountOfUnits == 0)
                {
                    _lastStates.Remove(formation);
                    continue;
                }

                BannerState state = BannerLogText.GetState(formation, bannerLogic);
                GetCoverage(teams[t]).Add(BannerLogText.GetRole(formation), state, formation.CountOfUnits, seconds);
                ReportChange(formation, state, bannerLogic);
            }
        }
    }

    private void ReportChange(Formation formation, BannerState state, BannerBearerLogic bannerLogic)
    {
        bool isKnown = _lastStates.TryGetValue(formation, out BannerState lastState);
        if (isKnown && lastState == state)
            return;

        _lastStates[formation] = state;
        string change = isKnown ? $"banner {lastState} -> {state}" : "new formation";
        BeawLog.Debug($"{Time} {BannerLogText.DescribeTeam(formation.Team)}, {change}: {BannerLogText.DescribeFormation(formation, bannerLogic)}. " +
                      $"On the ground: {(bannerLogic.HasBannerOnGround(formation) ? "yes" : "no")}, " +
                      $"reinforcements would bring: {bannerLogic.GetMissingBannerCount(formation)}");
    }

    private void OnItemDrop(Agent agent, SpawnedItemEntity item)
    {
        if (_bannerLogic == null || !BannerBearerLogic.IsBannerItem(item.WeaponCopy.Item) || !ModSettings.LoggingEnabled)
            return;

        if (_bannerLogic.GetFormationFromBanner(item) is not { } formation)
            return;

        GetCoverage(formation.Team).Drops++;
        BeawLog.Debug($"{Time} {BannerLogText.DescribeTeam(formation.Team)}: {agent.Name}{(agent.IsMainAgent ? " (you)" : string.Empty)} dropped the banner of {BannerLogText.NameFormation(formation)} " +
                      $"({BannerLogText.DescribeDrop(agent)})");
    }

    private void OnItemPickUp(Agent agent, SpawnedItemEntity item)
    {
        if (_bannerLogic == null || !BannerBearerLogic.IsBannerItem(item.WeaponCopy.Item) || !ModSettings.LoggingEnabled)
            return;

        if (_bannerLogic.GetFormationFromBanner(item) is not { } formation)
            return;

        GetCoverage(formation.Team).PickUps++;
        BeawLog.Debug($"{Time} {BannerLogText.DescribeTeam(formation.Team)}: {agent.Name}{(agent.IsMainAgent ? " (you)" : string.Empty)} " +
                      $"picked up the banner of {BannerLogText.NameFormation(formation)}");
    }

    private void WriteStartReport(BannerBearerLogic bannerLogic)
    {
        StringBuilder report = new();
        report.Append($"===== BATTLE START {Time} scene {Mission.SceneName}, {DescribeBattleType()} =====");
        report.AppendLine().Append($"  Settings: AI formations carry banners {ModSettings.AiFormationsCarryBanners}, reinforcements bring banners {ModSettings.ReinforcementsBringBanners}, " +
                                   $"pick-up distance {ModSettings.PickUpDistance} m");

        Mission.TeamCollection teams = Mission.Teams;
        for (int t = 0; t < teams.Count; t++)
        {
            Team team = teams[t];
            if (team.ActiveAgents.Count > 0)
                AppendTeam(report, team, bannerLogic);
        }

        BeawLog.Debug(report.ToString());
    }

    private void AppendTeam(StringBuilder report, Team team, BannerBearerLogic bannerLogic)
    {
        StringBuilder details = new();
        int formationCount = 0;
        int activeCount = 0;
        MBList<Formation> formations = team.FormationsIncludingSpecialAndEmpty;
        for (int i = 0; i < formations.Count; i++)
        {
            Formation formation = formations[i];
            if (formation.CountOfUnits == 0)
                continue;

            BannerState state = BannerLogText.GetState(formation, bannerLogic);
            _lastStates[formation] = state;
            formationCount++;
            if (state == BannerState.Active) activeCount++;
            details.AppendLine().Append("    ").Append(BannerLogText.DescribeFormation(formation, bannerLogic));
        }

        int heroCount = 0;
        int bannerCount = 0;
        int usedCount = 0;
        MBReadOnlyList<Agent> agents = team.ActiveAgents;
        for (int i = 0; i < agents.Count; i++)
        {
            Agent agent = agents[i];
            if (!agent.IsHero)
                continue;

            heroCount++;
            Formation? carriedIn = FindFormationWithBannerOf(agent, bannerLogic);
            if (agent.FormationBanner != null) bannerCount++;
            if (carriedIn != null) usedCount++;
            details.AppendLine().Append("    hero ").Append(BannerLogText.DescribeHero(agent, carriedIn));
        }

        report.AppendLine().Append($"  {BannerLogText.DescribeTeam(team)}: {agents.Count} troops, {activeCount} of {formationCount} formations have a working banner, " +
                                   $"{bannerCount} of {heroCount} heroes brought a banner, {usedCount} of those banners are used");
        report.Append(details);
    }

    private void WriteSummary()
    {
        StringBuilder report = new();
        report.Append($"===== BATTLE END {Time}: share of fighting time (troops x seconds) by banner =====");
        foreach (KeyValuePair<Team, BannerCoverage> entry in _coverage)
        {
            report.AppendLine().Append("  ").Append(BannerLogText.DescribeTeam(entry.Key));
            entry.Value.AppendTo(report, _lordBanners?.GetCounters(entry.Key));
        }

        BeawLog.Debug(report.ToString());
    }

    private string DescribeBattleType() =>
        Mission.IsFieldBattle ? "field battle" :
        Mission.IsSiegeBattle ? "siege" :
        Mission.IsSallyOutBattle ? "sally-out" :
        Mission.IsNavalBattle ? "naval battle" : "other battle";

    private BannerCoverage GetCoverage(Team team)
    {
        if (!_coverage.TryGetValue(team, out BannerCoverage? coverage))
        {
            coverage = new BannerCoverage();
            _coverage[team] = coverage;
        }

        return coverage;
    }
}
