using System;
using System.Text;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace BannerEffectsActuallyWork.Missions;

// Wording of the log lines and the read-only lookups behind them. English only: the log is never translated.
internal static class BannerLogText
{
    private const float PercentFactor = 100f;
    private static readonly PickUpObstacle[] Obstacles = (PickUpObstacle[])Enum.GetValues(typeof(PickUpObstacle));
    private static readonly NoBannerReason[] NoBannerReasons = (NoBannerReason[])Enum.GetValues(typeof(NoBannerReason));

    internal static string Percent(float ratio) => (int)Math.Round(ratio * PercentFactor) + "%";

    // Numbered: parties that join during the battle can fight in a second team with the same name (Reinforcement System).
    internal static string DescribeTeam(Team team)
    {
        string kind = GetTeamKind(team);
        int number = 0;
        Mission.TeamCollection teams = team.Mission.Teams;
        for (int i = 0; i < teams.Count; i++)
        {
            if (GetTeamKind(teams[i]) == kind) number++;
            if (teams[i] == team) break;
        }

        return $"{kind} {number} ({team.Side})";
    }

    private static string GetTeamKind(Team team) => team.IsPlayerTeam ? "PLAYER team" : team.IsPlayerAlly ? "ALLIED team" : "ENEMY team";

    internal static string NameFormation(Formation formation) => $"{formation.FormationIndex.GetName()} #{formation.Index}";

    internal static string DescribeFormation(Formation formation, BannerBearerLogic bannerLogic)
    {
        FormationQuerySystem query = formation.QuerySystem;
        Agent? captain = formation.Captain;
        ItemObject? banner = bannerLogic.GetFormationBanner(formation);
        return $"{NameFormation(formation)} [{GetRole(formation)}]: {formation.CountOfUnits} troops " +
               $"(infantry {Percent(query.InfantryUnitRatio)}, ranged {Percent(query.RangedUnitRatio)}, " +
               $"cavalry {Percent(query.CavalryUnitRatio)}, horse archers {Percent(query.RangedCavalryUnitRatio)}), " +
               $"captain: {(captain == null ? "none" : captain.Name)}, " +
               $"banner {GetState(formation, bannerLogic)}: {DescribeBanner(banner)}";
    }

    // carriedIn: the formation in which somebody carries his banner.
    internal static string DescribeHero(Agent hero, Formation? carriedIn)
    {
        Formation? captained = GetCaptainedFormation(hero);
        ItemObject? banner = hero.FormationBanner;
        string usage = banner == null
            ? "brought no banner"
            : carriedIn != null
                ? $"gives {DescribeBanner(banner)} to {NameFormation(carriedIn)} ({carriedIn.CountOfUnits} troops)"
                : $"BANNER NOT USED: {DescribeBanner(banner)}";
        return $"{hero.Name}{(hero.IsMainAgent ? " (you)" : string.Empty)}: {(hero.HasMount ? "mounted" : "on foot")}, " +
               $"stands in {(hero.Formation == null ? "no formation" : NameFormation(hero.Formation))}, " +
               $"captain of {(captained == null ? "nothing" : NameFormation(captained))}, {usage}";
    }

    internal static string DescribeBanner(ItemObject? item)
    {
        BannerComponent? banner = item?.BannerComponent;
        return item == null || banner == null
            ? "-"
            : $"'{item.Name}' ({banner.BannerEffect?.StringId} level {banner.BannerLevel}, {Percent(banner.BannerEffect == null ? 0f : banner.GetBannerEffectBonus())})";
    }

    // A living bearer drops his banner when he panics or draws a weapon that needs both hands: the weapon tells which one it was.
    internal static string DescribeDrop(Agent bearer)
    {
        if (bearer.State != AgentState.Active) return bearer.State.ToString();
        if (bearer.CommonAIComponent is { IsPanicked: true }) return "alive, he panicked";

        return $"alive, {(bearer.IsRunningAway ? "fleeing, " : string.Empty)}holding {NameWeapon(bearer.WieldedWeapon)} and {NameWeapon(bearer.WieldedOffhandWeapon)}";
    }

    private static string NameWeapon(MissionWeapon weapon) => weapon.IsEmpty ? "nothing" : $"'{weapon.Item.Name}'";

    internal static BannerState GetState(Formation formation, BannerBearerLogic bannerLogic)
    {
        if (bannerLogic.GetFormationBanner(formation) == null) return BannerState.None;
        return bannerLogic.GetActiveBanner(formation) == null ? BannerState.Inactive : BannerState.Active;
    }

    internal static FormationRole GetRole(Formation formation)
    {
        if (formation.FormationIndex == FormationClass.General) return FormationRole.General;
        if (formation.FormationIndex == FormationClass.Bodyguard) return FormationRole.Bodyguard;
        return FormationRoles.GetMainTroopType(formation);
    }

    // How long which reason kept everybody away from a fallen banner: tells bad luck from a fault.
    internal static string DescribeObstacles(FallenBanner fallen)
    {
        string text = ListObstacles(fallen);
        return text.Length == 0 ? "nobody needed it, or picking up is switched off" : text;
    }

    // For a banner somebody is going for at last.
    internal static string DescribeWait(FallenBanner fallen, float time)
    {
        string obstacles = ListObstacles(fallen);
        return $"{(int)(time - fallen.DroppedAt)}s{(obstacles.Length == 0 ? string.Empty : $" ({obstacles})")}";
    }

    internal static string DescribePickUpKind(PickUpKind kind) => kind switch
    {
        PickUpKind.Melee => ", in the melee",
        PickUpKind.RidingPast => ", riding past",
        _ => string.Empty
    };

    private static string ListObstacles(FallenBanner fallen)
    {
        StringBuilder text = new();
        for (int i = 0; i < Obstacles.Length; i++)
        {
            int seconds = (int)fallen.GetObstacleSeconds(Obstacles[i]);
            if (seconds == 0) continue;

            if (text.Length > 0) text.Append(", ");
            text.Append(DescribeObstacle(Obstacles[i])).Append(' ').Append(seconds).Append('s');
        }

        return text.ToString();
    }

    private static string DescribeObstacle(PickUpObstacle obstacle) => obstacle switch
    {
        PickUpObstacle.NoFormationNeedsIt => "no other formation could use it",
        PickUpObstacle.NobodyWithinReach => "nobody within reach",
        PickUpObstacle.NobodySuitable => "nobody suitable within reach (striking, blocking, fleeing, hands full, no one-handed weapon)",
        PickUpObstacle.SuitableMenFighting => "everybody within reach fighting, nobody close enough to risk it",
        PickUpObstacle.EnemyNearby => "enemies next to it, nobody close enough to risk it",
        PickUpObstacle.Outnumbered => "own men next to it outnumbered",
        PickUpObstacle.TooEarly => "short wait before somebody risks it",
        _ => obstacle.ToString()
    };

    // soldiers: how many for each reason.
    internal static string DescribeNoBannerReasons(int[] soldiers)
    {
        StringBuilder text = new();
        for (int i = 0; i < NoBannerReasons.Length; i++)
        {
            int count = soldiers[(int)NoBannerReasons[i]];
            if (count == 0) continue;

            if (text.Length > 0) text.Append(", ");
            text.Append(DescribeNoBannerReason(NoBannerReasons[i])).Append(' ').Append(count).Append('x');
        }

        return text.ToString();
    }

    private static string DescribeNoBannerReason(NoBannerReason reason) => reason switch
    {
        NoBannerReason.SwitchedOff => "switched off in the settings",
        NoBannerReason.FormationTooSmall => "the formation is too small",
        NoBannerReason.NoLordWithBanner => "their lord has no banner for this formation",
        NoBannerReason.LordGone => "their lord has fallen or fled",
        NoBannerReason.BannerInUse => "their lord's banner is carried already",
        NoBannerReason.BonusUseless => "the bonus of their lord's banner does nothing for these troops",
        NoBannerReason.NotAsked => "their lord could have sent one, but they did not arrive the game's normal way",
        _ => reason.ToString()
    };

    // A general leads a formation he does not stand in, so his own formation is not enough.
    private static Formation? GetCaptainedFormation(Agent hero)
    {
        if (hero.Team == null) return null;

        MBList<Formation> formations = hero.Team.FormationsIncludingSpecialAndEmpty;
        for (int i = 0; i < formations.Count; i++)
        {
            if (formations[i].Captain == hero && formations[i].CountOfUnits > 0) return formations[i];
        }

        return null;
    }
}
