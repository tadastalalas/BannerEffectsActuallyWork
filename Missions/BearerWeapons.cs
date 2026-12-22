using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace BannerEffectsActuallyWork.Missions;

// A soldier who fetches a banner keeps only a one-handed weapon, like the bearers of the base game.
// Drawing a bow, a crossbow, a two-handed weapon or a shield makes him drop the banner. Callers never pass heroes or the player.
internal static class BearerWeapons
{
    internal static bool CanCarryBanner(Agent agent) => FindOneHandedWeapon(agent) != EquipmentIndex.None;

    // Returns what he put away, each weapon at its slot.
    internal static MissionWeapon[] PutAway(Agent agent)
    {
        MissionWeapon[] putAway = new MissionWeapon[(int)EquipmentIndex.ExtraWeaponSlot];
        EquipmentIndex kept = FindOneHandedWeapon(agent);
        bool hasPutAway = false;
        for (EquipmentIndex slot = EquipmentIndex.WeaponItemBeginSlot; slot < EquipmentIndex.ExtraWeaponSlot; slot++)
        {
            MissionWeapon weapon = agent.Equipment[slot];
            if (slot == kept || weapon.IsEmpty) continue;

            putAway[(int)slot] = weapon;
            agent.RemoveEquippedWeapon(slot);
            hasPutAway = true;
        }

        if (hasPutAway && kept != EquipmentIndex.None)
            agent.TryToWieldWeaponInSlot(kept, Agent.WeaponWieldActionType.Instant, isWieldedOnSpawn: false);

        return putAway;
    }

    internal static void TakeBack(Agent agent, MissionWeapon[] putAway)
    {
        for (EquipmentIndex slot = EquipmentIndex.WeaponItemBeginSlot; slot < EquipmentIndex.ExtraWeaponSlot; slot++)
        {
            MissionWeapon weapon = putAway[(int)slot];
            if (!weapon.IsEmpty && agent.Equipment[slot].IsEmpty)
                agent.EquipWeaponWithNewEntity(slot, ref weapon);
        }
    }

    // A weapon that is nothing but one-handed comes first, then one that can also be used with two hands. Nothing he could throw away.
    private static EquipmentIndex FindOneHandedWeapon(Agent agent)
    {
        EquipmentIndex best = EquipmentIndex.None;
        int fewestOtherUsages = int.MaxValue;
        for (EquipmentIndex slot = EquipmentIndex.WeaponItemBeginSlot; slot < EquipmentIndex.ExtraWeaponSlot; slot++)
        {
            MissionWeapon weapon = agent.Equipment[slot];
            if (weapon.IsEmpty || weapon.IsAnyConsumable()) continue;

            int otherUsages = CountOtherUsages(weapon);
            if (otherUsages == weapon.WeaponsCount || otherUsages >= fewestOtherUsages) continue;

            best = slot;
            fewestOtherUsages = otherUsages;
        }

        return best;
    }

    private static int CountOtherUsages(MissionWeapon weapon)
    {
        int otherUsages = 0;
        for (int usage = 0; usage < weapon.WeaponsCount; usage++)
        {
            WeaponComponentData data = weapon.GetWeaponComponentDataForUsage(usage);
            if (!data.IsMeleeWeapon || data.WeaponFlags.HasAnyFlag(WeaponFlags.NotUsableWithOneHand))
                otherUsages++;
        }

        return otherUsages;
    }
}