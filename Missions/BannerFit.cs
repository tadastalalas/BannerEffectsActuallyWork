using TaleWorlds.Core;

namespace BannerEffectsActuallyWork.Missions;

// Which bonus does something for which troop type. A bonus the game does not know (from a mod) counts as useful for everybody.
internal static class BannerFit
{
    internal static bool IsUseful(ItemObject banner, FormationRole troopType)
    {
        BannerEffect? effect = banner.BannerComponent?.BannerEffect;
        if (effect == null) return false;

        bool isMounted = troopType is FormationRole.Cavalry or FormationRole.HorseArchers;
        bool isRanged = troopType is FormationRole.Ranged or FormationRole.HorseArchers;

        if (effect == DefaultBannerEffects.IncreasedRangedDamage || effect == DefaultBannerEffects.DecreasedRangedAccuracyPenalty)
            return isRanged;

        // TODO-BEAW: IncreasedMoraleShockByMeleeTroops only counts kills by infantry, so it does next to nothing for cavalry.
        if (effect == DefaultBannerEffects.IncreasedMeleeDamage || effect == DefaultBannerEffects.IncreasedMeleeDamageAgainstMountedTroops ||
            effect == DefaultBannerEffects.IncreasedMoraleShockByMeleeTroops || effect == DefaultBannerEffects.DecreasedShieldDamage)
            return !isRanged;

        if (effect == DefaultBannerEffects.IncreasedChargeDamage || effect == DefaultBannerEffects.IncreasedMountMovementSpeed)
            return isMounted;

        if (effect == DefaultBannerEffects.IncreasedTroopMovementSpeed || effect == DefaultBannerEffects.DecreasedChargeDamage)
            return !isMounted;

        return true;
    }
}
