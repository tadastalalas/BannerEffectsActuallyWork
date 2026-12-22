using BannerEffectsActuallyWork.Core;
using BannerEffectsActuallyWork.Diagnostics;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.ComponentInterfaces;

namespace BannerEffectsActuallyWork.Missions;

// Fallen banners: the nearest free soldier of the same formation fetches them. In the middle of a fight a man a few steps away grabs it,
// or a rider who passes by. Once that formation has no men left, the nearest one of any formation of the team that can use the banner does.
// The game itself needs a comrade within about 6 m of the banner whose target is more than 20 m away, which almost never happens.
public partial class LordBannersMissionBehavior
{
    // Refilled for every fallen banner; a field only to avoid allocations.
    private readonly MBList<Agent> _nearbyAgents = [];

    // The game has already updated its own banner state when it calls this.
    private void OnItemDrop(Agent agent, SpawnedItemEntity item)
    {
        if (_bannerLogic == null || !BannerBearerLogic.IsBannerItem(item.WeaponCopy.Item) || _bannerLogic.GetFormationFromBanner(item) is not { } formation)
            return;

        Agent? owner = GetOwner(_bannerLogic, formation);
        _fallen.Add(new FallenBanner(item, formation, owner, Mission.CurrentTime));
        if (owner != null)
            _lordsWithLostBanner.Add(owner);

        if (_bannerLogic.GetActiveBanner(formation) == null)
            _lost.Add(formation);
    }

    // The game can report this from a worker thread: whose banner it is now is settled in the next frame.
    private void OnItemPickUp(Agent agent, SpawnedItemEntity item)
    {
        if (_bannerLogic == null || !BannerBearerLogic.IsBannerItem(item.WeaponCopy.Item)) return;

        for (int i = _fallen.Count - 1; i >= 0; i--)
        {
            FallenBanner fallen = _fallen[i];
            if (fallen.Item != item) continue;

            _fallen.RemoveAt(i);
            _recovered.Add((agent, fallen));
        }
    }

    private void SettleRecoveredBanners(BannerBearerLogic bannerLogic)
    {
        for (int i = 0; i < _recovered.Count; i++)
            Recover(bannerLogic, _recovered[i].Bearer, _recovered[i].Banner);

        _recovered.Clear();
    }

    // A formation has the bonus and the lord of the banner it holds now, even if it lost another one before.
    private void Recover(BannerBearerLogic bannerLogic, Agent bearer, FallenBanner fallen)
    {
        // He fell in the meantime: his banner is on the ground again.
        if (bearer.Banner is not { } banner) return;

        if (bearer.IsAIControlled && !bearer.IsHero && ModSettings.PickUpDistance > 0)
        {
            // One of our runners has done this already; this is for a man who went on his own.
            BearerWeapons.PutAway(bearer);

            // Without his shield he would pick up another one, draw it and drop the banner.
            bearer.HumanAIComponent.ForceDisablePickUpForAgent();
        }

        if (fallen.Owner != null)
            _lordsWithLostBanner.Remove(fallen.Owner);

        // The player saves an abandoned banner for the formation he stands in.
        Formation formation = fallen.Formation;
        if (fallen.IsAbandoned && bearer.Formation is { } ownFormation && ownFormation != formation && bannerLogic.GetActiveBanner(ownFormation) == null)
        {
            Follow(bannerLogic, bearer, formation, ownFormation, fallen.Owner);
            return;
        }

        // Another bearer is there already: his banner stays the one that counts.
        if (bannerLogic.GetFormationBannerBearers(formation).Count > 1) return;

        if (bannerLogic.GetFormationBanner(formation) != banner)
            BannerControllers.MoveCarriedBanner(bannerLogic, bearer, formation);

        SetOwner(formation, fallen.Owner);
        if (bannerLogic.GetActiveBanner(formation) != null)
            _lost.Remove(formation);
    }

    // The game removes other dropped items after three minutes, but leaves banners on the ground for the whole battle. Another mod can still remove one.
    private void ForgetVanishedBanners()
    {
        for (int i = _fallen.Count - 1; i >= 0; i--)
        {
            FallenBanner fallen = _fallen[i];
            if (!fallen.Item.IsRemoved) continue;

            GetCounters(fallen.Formation.Team).Vanished++;
            LogUnfetched(fallen, "vanished from the ground");
            _fallen.RemoveAt(i);
        }
    }

    private void LogBannersLeftBehind()
    {
        for (int i = 0; i < _fallen.Count; i++)
            LogUnfetched(_fallen[i], "still lay on the ground at the end");
    }

    private void LogUnfetched(FallenBanner fallen, string fate)
    {
        if (ModSettings.LoggingEnabled)
            BeawLog.Debug($"{Time} {BannerLogText.DescribeTeam(fallen.Formation.Team)}: the banner of {BannerLogText.NameFormation(fallen.Formation)} {fate}. Why nobody went for it: {BannerLogText.DescribeObstacles(fallen)}");
    }

    private void SendRunners(BannerBearerLogic bannerLogic)
    {
        int distance = ModSettings.PickUpDistance;
        if (distance <= 0) return;

        for (int i = 0; i < _fallen.Count; i++)
        {
            FallenBanner fallen = _fallen[i];
            SpawnedItemEntity item = fallen.Item;
            Formation oldFormation = fallen.Formation;
            if (oldFormation.CountOfUnits == 0)
                fallen.IsAbandoned = true;

            if (fallen.Fetcher != null || !IsNeeded(bannerLogic, fallen)) continue;

            Vec3 position = item.GameEntity.GlobalPosition;
            PickUpSituation situation = GetSituation(fallen, position);
            Agent? runner = FindRunner(bannerLogic, fallen, position, distance, situation, out PickUpObstacle obstacle);
            if (runner?.Formation is not { } formation)
            {
                fallen.AddObstacle(obstacle, Balance.BannerCheckInterval);
                continue;
            }

            if (formation != oldFormation && !TakeOver(bannerLogic, fallen, formation)) continue;

            float runnerDistance = runner.Position.Distance(position);
            PickUpKind kind = GetKind(runner, situation);
            Send(fallen, runner, kind, runnerDistance);
            CountRunner(GetCounters(formation.Team), kind);
            if (ModSettings.LoggingEnabled)
            {
                BeawLog.Debug($"{Time} {BannerLogText.DescribeTeam(formation.Team)}: {runner.Name} goes for the banner of {BannerLogText.NameFormation(oldFormation)}, {(int)runnerDistance} m away{BannerLogText.DescribePickUpKind(kind)}" +
                              (formation == oldFormation ? string.Empty : $" (abandoned, {BannerLogText.NameFormation(formation)} takes it over)") +
                              $". It lay there for {BannerLogText.DescribeWait(fallen, Mission.CurrentTime)}");
            }
        }
    }

    private void Send(FallenBanner fallen, Agent runner, PickUpKind kind, float distance)
    {
        // A rider who stops in the middle of the enemy is a dead rider.
        Agent.AIScriptedFrameFlags flags = Agent.AIScriptedFrameFlags.NoAttack;
        if (kind == PickUpKind.RidingPast)
            flags |= Agent.AIScriptedFrameFlags.NeverSlowDown;

        runner.AIMoveToGameObjectEnable(fallen.Item, null, flags);
        fallen.Runner = runner;
        fallen.RunnerDeadline = Mission.CurrentTime + kind switch
        {
            PickUpKind.Melee => Balance.MeleePickUpTime,
            PickUpKind.RidingPast => Balance.RiderPickUpTime,
            _ => Balance.PickUpExtraTime + distance / Balance.PickUpSlowestPace
        };
    }

    private static void CountRunner(BannerCounters counters, PickUpKind kind)
    {
        counters.Sent++;
        if (kind == PickUpKind.Melee) counters.SentIntoMelee++;
        if (kind == PickUpKind.RidingPast) counters.SentRidingPast++;
    }

    private PickUpSituation GetSituation(FallenBanner fallen, Vec3 bannerPosition)
    {
        Team team = fallen.Formation.Team;
        Vec2 center = bannerPosition.AsVec2;
        int enemies = CountFighters(Mission.GetNearbyEnemyAgents(center, Balance.FallenBannerEnemyDistance, team, _nearbyAgents));
        bool isOutnumbered = enemies > 0 && enemies > CountFighters(Mission.GetNearbyAllyAgents(center, Balance.FallenBannerEnemyDistance, team, _nearbyAgents));
        return new PickUpSituation(enemies == 0, isOutnumbered, Mission.CurrentTime < fallen.NextRiskyTry);
    }

    // Horses and men who flee do not guard a banner.
    private static int CountFighters(MBList<Agent> agents)
    {
        int fighters = 0;
        for (int i = 0; i < agents.Count; i++)
        {
            if (agents[i] is { IsHuman: true, IsRunningAway: false } agent && agent.IsActive()) fighters++;
        }

        return fighters;
    }

    // Its own formation needs it, or has no men left. A lord has one banner: when somebody carries a new one from him, the old one stays where it is.
    private bool IsNeeded(BannerBearerLogic bannerLogic, FallenBanner fallen) =>
        (fallen.IsAbandoned || IsWithoutBanner(bannerLogic, fallen.Formation)) &&
        (fallen.Owner == null || FindFormationWithBannerOf(bannerLogic, fallen.Formation.Team, fallen.Owner) == null);

    private bool IsWithoutBanner(BannerBearerLogic bannerLogic, Formation formation) =>
        bannerLogic.GetActiveBanner(formation) == null && !IsFetchingBanner(formation);

    private bool IsFetchingBanner(Formation formation)
    {
        for (int i = 0; i < _fallen.Count; i++)
        {
            if (_fallen[i].Fetcher?.Formation == formation) return true;
        }

        return false;
    }

    private bool CanTakeOver(BannerBearerLogic bannerLogic, Formation formation, ItemObject banner) =>
        formation.CountOfUnits >= Balance.MinTroopsForLordBanner && IsWithoutBanner(bannerLogic, formation) && BannerFit.IsUseful(banner, FormationRoles.GetMainTroopType(formation));

    // The game lets only men of the banner's own formation pick it up. The rest changes hands when one of them has it: he may never get there.
    private bool TakeOver(BannerBearerLogic bannerLogic, FallenBanner fallen, Formation formation)
    {
        if (!BannerControllers.MoveFallenBanner(bannerLogic, fallen.Item, formation)) return false;

        ForgetBanner(bannerLogic, fallen.Formation, fallen.Item.WeaponCopy.Item, fallen.Owner);
        fallen.Formation = formation;
        GetCounters(formation.Team).TakenOver++;
        return true;
    }

    // Every frame: a runner who reached the banner takes it, one who cannot get there is released.
    private void GuideRunners()
    {
        for (int i = 0; i < _fallen.Count; i++)
        {
            FallenBanner fallen = _fallen[i];
            if (fallen.Runner is not { } runner) continue;

            SpawnedItemEntity item = fallen.Item;
            if (!runner.IsActive())
            {
                Release(fallen, runner, "he is out of the battle");
                continue;
            }

            // He is picking it up right now. When it works, OnItemPickUp ends this.
            if (runner.CurrentlyUsedGameObject == item) continue;

            // The player can take control of one of his soldiers with another mod.
            if (item.IsRemoved || !runner.IsAIControlled || !item.IsAIMovingTo(runner))
            {
                Release(fallen, runner, "something stopped him");
                continue;
            }

            if (runner.Formation != fallen.Formation)
            {
                Release(fallen, runner, "he was moved to another formation");
                continue;
            }

            if (Mission.CurrentTime > fallen.RunnerDeadline)
            {
                Release(fallen, runner, "his time is up");
                continue;
            }

            float distanceSquared = item.GetUserFrameForAgent(runner).Origin.GetGroundVec3().DistanceSquared(runner.Position);
            if (!runner.CanReachAndUseObject(item, distanceSquared)) continue;

            // Before he has the banner: an archer drops it again within one frame when he still holds his bow.
            fallen.RunnerWeapons = BearerWeapons.PutAway(runner);
            runner.UseGameObject(item);
        }
    }

    private void Release(FallenBanner fallen, Agent runner, string reason)
    {
        SpawnedItemEntity item = fallen.Item;
        MissionWeapon[]? weapons = fallen.RunnerWeapons;
        bool isActive = runner.IsActive();
        fallen.Runner = null;
        fallen.RunnerWeapons = null;
        fallen.NextRiskyTry = Mission.CurrentTime + Balance.RiskyPickUpPause;
        if (ModSettings.LoggingEnabled)
        {
            BeawLog.Debug($"{Time} {BannerLogText.DescribeTeam(fallen.Formation.Team)}: {runner.Name} did not get the banner of {BannerLogText.NameFormation(fallen.Formation)}: {reason}" +
                          (!isActive || item.IsRemoved ? string.Empty : $", {(int)runner.Position.Distance(item.GameEntity.GlobalPosition)} m away from it"));
        }

        if (!isActive) return;

        if (item.IsAIMovingTo(runner))
        {
            if (runner.IsAIControlled)
                runner.StopUsingGameObject(isSuccessful: false);
            else
                runner.AIMoveToGameObjectDisable();
        }

        if (weapons != null)
            BearerWeapons.TakeBack(runner, weapons);
    }

    private Agent? FindRunner(BannerBearerLogic bannerLogic, FallenBanner fallen, Vec3 bannerPosition, float distance, PickUpSituation situation, out PickUpObstacle obstacle)
    {
        obstacle = PickUpObstacle.NoFormationNeedsIt;
        if (!fallen.IsAbandoned) return FindRunner(fallen.Formation, bannerPosition, distance, situation, ref obstacle);

        // The nearest soldier decides which formation gets it.
        ItemObject banner = fallen.Item.WeaponCopy.Item;
        MBList<Formation> formations = fallen.Formation.Team.FormationsIncludingEmpty;
        Agent? nearest = null;
        for (int i = 0; i < formations.Count; i++)
        {
            if (!CanTakeOver(bannerLogic, formations[i], banner) || FindRunner(formations[i], bannerPosition, distance, situation, ref obstacle) is not { } runner) continue;

            nearest = runner;
            distance = runner.Position.Distance(bannerPosition);
        }

        return nearest;
    }

    private static Agent? FindRunner(Formation formation, Vec3 bannerPosition, float distance, PickUpSituation situation, ref PickUpObstacle obstacle)
    {
        if (obstacle < PickUpObstacle.NobodyWithinReach)
            obstacle = PickUpObstacle.NobodyWithinReach;

        BattleBannerBearersModel model = MissionGameModels.Current.BattleBannerBearersModel;
        MBReadOnlyList<IFormationUnit> units = formation.UnitsWithoutLooseDetachedOnes;
        Agent? nearest = null;
        float nearestSquared = distance * distance;
        for (int i = 0; i < units.Count; i++)
        {
            if (units[i] is not Agent agent) continue;

            float distanceSquared = agent.Position.DistanceSquared(bannerPosition);
            if (distanceSquared >= nearestSquared) continue;

            PickUpObstacle ownObstacle = GetObstacle(agent, model, distanceSquared, situation);
            if (ownObstacle != PickUpObstacle.None)
            {
                if (ownObstacle > obstacle)
                    obstacle = ownObstacle;

                continue;
            }

            nearest = agent;
            nearestSquared = distanceSquared;
        }

        return nearest;
    }

    // The game's model already excludes men who strike, block or flee at this moment.
    private static PickUpObstacle GetObstacle(Agent agent, BattleBannerBearersModel model, float distanceSquared, PickUpSituation situation)
    {
        if (agent.IsHero || !agent.Equipment[EquipmentIndex.ExtraWeaponSlot].IsEmpty || !model.CanAgentPickUpAnyBanner(agent) || !BearerWeapons.CanCarryBanner(agent))
            return PickUpObstacle.NobodySuitable;

        PickUpKind kind = GetKind(agent, situation);
        if (kind == PickUpKind.Calm) return PickUpObstacle.None;

        float reach = kind == PickUpKind.RidingPast ? Balance.RiderPickUpDistance : Balance.MeleePickUpDistance;
        if (distanceSquared > reach * reach) return situation.IsCalm ? PickUpObstacle.SuitableMenFighting : PickUpObstacle.EnemyNearby;
        if (kind == PickUpKind.Melee && situation.IsOutnumbered) return PickUpObstacle.Outnumbered;

        return situation.IsTooEarly ? PickUpObstacle.TooEarly : PickUpObstacle.None;
    }

    private static PickUpKind GetKind(Agent agent, PickUpSituation situation)
    {
        if (situation.IsCalm && !IsFighting(agent)) return PickUpKind.Calm;

        return agent.HasMount ? PickUpKind.RidingPast : PickUpKind.Melee;
    }

    private static bool IsFighting(Agent agent) =>
        agent.GetTargetAgent() is { } target && target.Position.DistanceSquared(agent.Position) <= Balance.PickUpTargetDistance * Balance.PickUpTargetDistance;
}
