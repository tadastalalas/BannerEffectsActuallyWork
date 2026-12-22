using System;
using System.Collections.Generic;
using System.Reflection;
using BannerEffectsActuallyWork.Diagnostics;
using HarmonyLib;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.MountAndBlade;

namespace BannerEffectsActuallyWork.Missions;

// Gives a soldier a banner and moves a carried or fallen banner to another formation.
// The game keeps "this banner belongs to that formation" in private members of BannerBearerLogic. Its public SetFormationBanner is made
// for the deployment: during a battle it freezes the new bearer and crashes when an old one has to give his banner back.
// These are the steps of the game's own BannerBearerLogic.UpdateAgent without those two problems. Callers check IsSupported first.
internal static class BannerControllers
{
    private static readonly Type? ControllerType = AccessTools.Inner(typeof(BannerBearerLogic), "FormationBannerController");
    private static readonly FastInvokeHandler? GetControllerOfFormation = Find(typeof(BannerBearerLogic), "GetFormationControllerFromFormation");
    private static readonly FastInvokeHandler? GetControllerOfBanner = Find(typeof(BannerBearerLogic), "GetFormationControllerFromBannerEntity");
    private static readonly FastInvokeHandler? AddBanner = Find(typeof(BannerBearerLogic), "AddBannerEntity");
    private static readonly FastInvokeHandler? RemoveBanner = Find(typeof(BannerBearerLogic), "RemoveBannerEntity");
    private static readonly FastInvokeHandler? SetBannerItem = Find(ControllerType, "SetBannerItem");
    private static readonly FastInvokeHandler? OnBannerPickedUp = Find(ControllerType, "OnBannerEntityPickedUp");
    private static readonly FastInvokeHandler? OnBannerDropped = Find(ControllerType, "OnBannerEntityDropped");
    private static readonly FastInvokeHandler? UpdateAgentStats = Find(ControllerType, "UpdateAgentStats");

    internal static readonly bool IsSupported = CheckSupport();

    // The soldier swaps his weapons for a one-handed one and the banner, like every bearer of the base game.
    internal static bool Raise(BannerBearerLogic bannerLogic, Agent bearer, ItemObject banner)
    {
        if (bearer.Formation == null || GetOrCreateController(bannerLogic, bearer.Formation) is not { } controller) return false;

        Equipment oldEquipment = bearer.SpawnEquipment;
        ChangeEquipment(bearer, CreateBearerEquipment(bearer, banner));

        // Another mod can make him drop it at once. Asking the game for the entity of an empty slot crashes it.
        if (bearer.Banner != banner)
        {
            ChangeEquipment(bearer, oldEquipment);
            return false;
        }

        Register(bannerLogic, controller, bearer, banner);
        bearer.ForceUpdateCachedAndFormationValues(updateOnlyMovement: false, arrangementChangeAllowed: false);
        return true;
    }

    // Only before the battle: later the game has forgotten the bearer's old equipment and crashes.
    internal static void TakeBackBeforeBattle(BannerBearerLogic bannerLogic, Formation formation)
    {
        List<Agent> bearers = bannerLogic.GetFormationBannerBearers(formation);
        bool wasVisible = bearers.Count == 0 || bearers[0].AgentVisuals.GetVisible();
        bannerLogic.SetFormationBanner(formation, null);
        for (int i = 0; i < bearers.Count && !wasVisible; i++)
            bearers[i].AgentVisuals.SetVisible(false);
    }

    // The banner in this man's hands belongs to that formation from here on.
    internal static bool MoveCarriedBanner(BannerBearerLogic bannerLogic, Agent bearer, Formation formation)
    {
        if (bearer.Banner is not { } banner || GetOrCreateController(bannerLogic, formation) is not { } controller) return false;

        Register(bannerLogic, controller, bearer, banner);
        return true;
    }

    // A banner on the ground: the men of that formation can pick it up from here on. Its bonus changes only once one of them has it.
    internal static bool MoveFallenBanner(BannerBearerLogic bannerLogic, SpawnedItemEntity item, Formation formation)
    {
        if (GetOrCreateController(bannerLogic, formation) is not { } controller) return false;

        GameEntity strongBannerEntity = GameEntity.CreateFromWeakEntity(item.GameEntity);
        Unregister(bannerLogic, item.GameEntity);
        AddBanner!(bannerLogic, controller, strongBannerEntity);
        OnBannerDropped!(controller, strongBannerEntity);
        return true;
    }

    // Its banner went to another formation. Otherwise the game would give the next reinforcement soldier the same one again.
    internal static void ForgetBanner(BannerBearerLogic bannerLogic, Formation formation, ItemObject banner)
    {
        if (bannerLogic.GetFormationBanner(formation) != banner || bannerLogic.GetFormationBannerBearers(formation).Count > 0 || bannerLogic.HasBannerOnGround(formation))
            return;

        if (GetControllerOfFormation!(bannerLogic, formation) is { } controller)
            SetBannerItem!(controller, (object?)null);
    }

    // The next bearer the game creates for this formation gets this banner.
    internal static bool SetNextBanner(BannerBearerLogic bannerLogic, Formation formation, ItemObject banner)
    {
        if (GetOrCreateController(bannerLogic, formation) is not { } controller) return false;

        SetBannerItem!(controller, banner);
        return true;
    }

    // Bonuses like movement speed are part of the soldiers' stats and only count after a refresh.
    internal static void RefreshStats(BannerBearerLogic bannerLogic, Formation formation)
    {
        if (GetControllerOfFormation!(bannerLogic, formation) is { } controller)
            UpdateAgentStats!(controller, true);
    }

    private static void Register(BannerBearerLogic bannerLogic, object controller, Agent bearer, ItemObject banner)
    {
        WeakGameEntity bannerEntity = bearer.GetWeaponEntityFromEquipmentSlot(EquipmentIndex.ExtraWeaponSlot);
        Unregister(bannerLogic, bannerEntity);
        GameEntity strongBannerEntity = GameEntity.CreateFromWeakEntity(bannerEntity);
        SetBannerItem!(controller, banner);
        AddBanner!(bannerLogic, controller, strongBannerEntity);
        OnBannerPickedUp!(controller, strongBannerEntity, bearer);
        UpdateAgentStats!(controller, true);
    }

    private static void Unregister(BannerBearerLogic bannerLogic, WeakGameEntity bannerEntity)
    {
        if (GetControllerOfBanner!(bannerLogic, bannerEntity) is not { } oldController) return;

        RemoveBanner!(bannerLogic, oldController, bannerEntity);
        UpdateAgentStats!(oldController, true);
    }

    // The enemy can be hidden during the deployment: new equipment must not make a soldier visible.
    private static void ChangeEquipment(Agent agent, Equipment equipment)
    {
        bool wasVisible = agent.AgentVisuals.GetVisible();
        agent.UpdateSpawnEquipmentAndRefreshVisuals(equipment);
        if (!wasVisible)
            agent.AgentVisuals.SetVisible(false);
    }

    private static object? GetOrCreateController(BannerBearerLogic bannerLogic, Formation formation)
    {
        object? controller = GetControllerOfFormation!(bannerLogic, formation);
        if (controller != null) return controller;

        // Without a banner this only creates the controller. The game also repeats the formation's current order, which clears its target.
        Formation? target = formation.TargetFormation;
        bannerLogic.SetFormationBanner(formation, null);
        if (target != null)
            formation.SetTargetFormation(target);

        return GetControllerOfFormation(bannerLogic, formation);
    }

    private static Equipment CreateBearerEquipment(Agent bearer, ItemObject banner)
    {
        Equipment equipment = new(bearer.SpawnEquipment);
        for (EquipmentIndex slot = EquipmentIndex.WeaponItemBeginSlot; slot < EquipmentIndex.ExtraWeaponSlot; slot++)
            equipment[slot] = default;

        ItemObject? weapon = MissionGameModels.Current.BattleBannerBearersModel.GetBannerBearerReplacementWeapon(bearer.Character);
        if (weapon != null)
            equipment[EquipmentIndex.WeaponItemBeginSlot] = new EquipmentElement(weapon);

        equipment[EquipmentIndex.ExtraWeaponSlot] = new EquipmentElement(banner);
        return equipment;
    }

    private static FastInvokeHandler? Find(Type? type, string methodName)
    {
        MethodInfo? method = type == null ? null : AccessTools.DeclaredMethod(type, methodName);
        return method == null ? null : MethodInvoker.GetHandler(method);
    }

    private static bool CheckSupport()
    {
        bool isSupported = GetControllerOfFormation != null && GetControllerOfBanner != null && AddBanner != null && RemoveBanner != null &&
                           SetBannerItem != null && OnBannerPickedUp != null && OnBannerDropped != null && UpdateAgentStats != null;
        if (!isSupported)
            BeawLog.Error("This game version keeps its banners differently. The mod does not change anything in battle.");

        return isSupported;
    }
}
