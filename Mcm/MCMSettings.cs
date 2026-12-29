using BannerEffectsActuallyWork.Core;
using BannerEffectsActuallyWork.Data;
using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;
using MCM.Common;

namespace BannerEffectsActuallyWork.Mcm;

// Compiled into BannerEffectsActuallyWork.MCM.dll (Mcm.targets), which is loaded only when MCM is active. MCM types belong only in this folder.
internal class MCMSettings : AttributeGlobalSettings<MCMSettings>
{
    private const string SaveFormat = "json2";
    private const string DistanceFormat = "0 m";

    public override string Id => ModInfo.ModuleId;

    public override string DisplayName => Texts.ModName.ToString();

    public override string FolderName => ModInfo.ModuleId;

    public override string FormatType => SaveFormat;

    #region Banners in battle
    [SettingPropertyBool(Texts.Ids.AiFormationsCarryBanners, Order = 0, RequireRestart = false, HintText = Texts.Ids.AiFormationsCarryBannersHint)]
    [SettingPropertyGroup(Texts.Ids.GroupBannersInBattle, GroupOrder = 0)]
    public bool AiFormationsCarryBanners { get; set; } = ModConfiguration.AiFormationsCarryBannersDefault;

    [SettingPropertyBool(Texts.Ids.ReinforcementsBringBanners, Order = 1, RequireRestart = false, HintText = Texts.Ids.ReinforcementsBringBannersHint)]
    [SettingPropertyGroup(Texts.Ids.GroupBannersInBattle, GroupOrder = 0)]
    public bool ReinforcementsBringBanners { get; set; } = ModConfiguration.ReinforcementsBringBannersDefault;

    [SettingPropertyInteger(Texts.Ids.PickUpDistance, ModConfiguration.PickUpDistanceMin, ModConfiguration.PickUpDistanceMax, DistanceFormat, Order = 2, RequireRestart = false, HintText = Texts.Ids.PickUpDistanceHint)]
    [SettingPropertyGroup(Texts.Ids.GroupBannersInBattle, GroupOrder = 0)]
    public int PickUpDistance { get; set; } = ModConfiguration.PickUpDistanceDefault;
    #endregion

    #region Banner outlines and texts
    [SettingPropertyDropdown(Texts.Ids.ShowBanners, Order = 0, RequireRestart = false, HintText = Texts.Ids.ShowBannersHint)]
    [SettingPropertyGroup(Texts.Ids.GroupBannerMarkers, GroupOrder = 1)]
    public Dropdown<ShowBannersOption> ShowBanners { get; set; } = new Dropdown<ShowBannersOption>(ShowBannersOption.All, ShowBannersOption.IndexOf(ModConfiguration.ShowBannersDefault));

    [SettingPropertyBool(Texts.Ids.ShowBannerTexts, Order = 1, RequireRestart = false, HintText = Texts.Ids.ShowBannerTextsHint)]
    [SettingPropertyGroup(Texts.Ids.GroupBannerMarkers, GroupOrder = 1)]
    public bool ShowBannerTexts { get; set; } = ModConfiguration.ShowBannerTextsDefault;

    [SettingPropertyInteger(Texts.Ids.ShowBannersDistance, ModConfiguration.ShowBannersDistanceMin, ModConfiguration.ShowBannersDistanceMax, DistanceFormat, Order = 2, RequireRestart = false, HintText = Texts.Ids.ShowBannersDistanceHint)]
    [SettingPropertyGroup(Texts.Ids.GroupBannerMarkers, GroupOrder = 1)]
    public int ShowBannersDistance { get; set; } = ModConfiguration.ShowBannersDistanceDefault;
    #endregion

    // "Technical settings" is always the last group and "Logging for debugging" its last entry.

    [SettingPropertyBool(Texts.Ids.LoggingEnabled, Order = 0, RequireRestart = false, HintText = Texts.Ids.LoggingEnabledHint)]
    [SettingPropertyGroup(Texts.Ids.GroupTechnical, GroupOrder = 2)]
    public bool LoggingEnabled { get; set; } = ModConfiguration.LoggingEnabledDefault;
}