using BannerEffectsActuallyWork.Core;
using BannerEffectsActuallyWork.Missions;
using HarmonyLib;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace BannerEffectsActuallyWork.Patches;

// BEAW-FEATURE: reinforcements bring a new banner when a formation has lost its own | gate: setting:ReinforcementsBringBanners | Postfix: the game counts a banner on the ground as present, and it lies there for the whole battle, so it never asks for a new one
[HarmonyPatch(typeof(BannerBearerLogic), nameof(BannerBearerLogic.GetMissingBannerCount))]
internal class BannerBearerLogicGetMissingBannerCountPatch
{
    private static void Postfix(BannerBearerLogic __instance, Formation formation, ref int __result)
    {
        if (__result > 0 || formation == null || !ModSettings.ReinforcementsBringBanners) return;

        if (__instance.Mission?.GetMissionBehavior<LordBannersMissionBehavior>() is { } lordBanners && lordBanners.NeedsBanner(formation))
            __result = 1;
    }
}

// BEAW-FEATURE: a reinforcement soldier brings the banner of his own lord | gate: setting:ReinforcementsBringBanners | Prefix: the game gives the banner to the first soldier of the wave; here one whose lord has none to give arrives as a normal soldier and the next one is asked | Postfix: the game forgets to apply bonuses like movement speed to the troops already there
[HarmonyPatch(typeof(BannerBearerLogic), nameof(BannerBearerLogic.SpawnBannerBearer))]
internal class BannerBearerLogicSpawnBannerBearerPatch
{
    private static bool Prefix(BannerBearerLogic __instance, IAgentOriginBase troopOrigin, bool isPlayerSide, Formation formation, bool spawnWithHorse, bool isReinforcement,
        int formationTroopCount, int formationTroopIndex, bool isAlarmed, bool wieldInitialWeapons, Vec3? initialPosition, Vec2? initialDirection,
        string specialActionSetSuffix, bool useTroopClassForSpawn, ref Agent __result)
    {
        if (!isReinforcement || troopOrigin == null || formation == null || !ModSettings.ReinforcementsBringBanners) return true;
        if (__instance.Mission?.GetMissionBehavior<LordBannersMissionBehavior>() is not { IsActive: true } lordBanners || lordBanners.TryBringBanner(formation, troopOrigin)) return true;

        // The same call the game makes for every soldier without a banner.
        __result = __instance.Mission.SpawnTroop(troopOrigin, isPlayerSide, hasFormation: true, spawnWithHorse, isReinforcement, formationTroopCount, formationTroopIndex,
            isAlarmed, wieldInitialWeapons, initialPosition, initialDirection, specialActionSetSuffix, bannerItem: null, formation.FormationIndex, useTroopClassForSpawn);
        return false;
    }

    private static void Postfix(BannerBearerLogic __instance, Formation formation, bool __runOriginal)
    {
        if (__runOriginal && formation != null && ModSettings.ReinforcementsBringBanners && BannerControllers.IsSupported)
            BannerControllers.RefreshStats(__instance, formation);
    }
}
