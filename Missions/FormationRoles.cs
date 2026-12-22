using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace BannerEffectsActuallyWork.Missions;

internal static class FormationRoles
{
    // What the formation really consists of: AI tactics move troops between formation slots, so the slot name says little.
    internal static FormationRole GetMainTroopType(Formation formation)
    {
        if (formation.CountOfUnits == 0) return GetTroopTypeOfSlot(formation.FormationIndex);

        FormationQuerySystem query = formation.QuerySystem;
        float infantry = query.InfantryUnitRatio;
        float ranged = query.RangedUnitRatio;
        float cavalry = query.CavalryUnitRatio;
        float horseArchers = query.RangedCavalryUnitRatio;
        if (infantry >= ranged && infantry >= cavalry && infantry >= horseArchers) return FormationRole.Infantry;
        if (ranged >= cavalry && ranged >= horseArchers) return FormationRole.Ranged;
        return cavalry >= horseArchers ? FormationRole.Cavalry : FormationRole.HorseArchers;
    }

    // The game's own name for the troop type, in the player's language.
    internal static string GetTroopTypeName(FormationRole troopType) => GetFormationClass(troopType).GetLocalizedName().ToString();

    private static FormationRole GetTroopTypeOfSlot(FormationClass slot) => slot switch
    {
        FormationClass.Ranged or FormationClass.Skirmisher => FormationRole.Ranged,
        FormationClass.Cavalry or FormationClass.LightCavalry or FormationClass.HeavyCavalry => FormationRole.Cavalry,
        FormationClass.HorseArcher => FormationRole.HorseArchers,
        _ => FormationRole.Infantry
    };

    private static FormationClass GetFormationClass(FormationRole troopType) => troopType switch
    {
        FormationRole.Ranged => FormationClass.Ranged,
        FormationRole.Cavalry => FormationClass.Cavalry,
        FormationRole.HorseArchers => FormationClass.HorseArcher,
        _ => FormationClass.Infantry
    };
}
