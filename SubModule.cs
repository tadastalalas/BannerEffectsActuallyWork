using BannerEffectsActuallyWork.Core;
using BannerEffectsActuallyWork.Missions;
using HarmonyLib;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;
// ReSharper disable UnusedType.Global

namespace BannerEffectsActuallyWork;

public class SubModule : MBSubModuleBase
{
    protected override void OnSubModuleLoad()
    {
        base.OnSubModuleLoad();
        McmBridge.Load();

        Harmony harmony = new(ModInfo.HarmonyId);
        harmony.PatchAll(typeof(SubModule).Assembly);
    }

    // Any game type (campaign, custom battle).
    protected override void OnGameStart(Game game, IGameStarter gameStarterObject)
    {
        base.OnGameStart(game, gameStarterObject);
        ModSettings.Reload();
    }

    // The outlines and texts (BannerMarkersMissionView) are added by the game itself through [DefaultView].
    public override void OnMissionBehaviorInitialize(Mission mission)
    {
        base.OnMissionBehaviorInitialize(mission);
        mission.AddMissionBehavior(new LordBannersMissionBehavior());
        mission.AddMissionBehavior(new BannerReportMissionBehavior());
    }
}
