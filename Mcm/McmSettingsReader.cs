using BannerEffectsActuallyWork.Core;
using BannerEffectsActuallyWork.Data;

namespace BannerEffectsActuallyWork.Mcm;

// Created by McmBridge.Load. Reads the live values, players change them in the middle of a game.
internal sealed class McmSettingsReader : McmBridge
{
    internal override bool HasSettings() => MCMSettings.Instance != null;

    internal override bool AiFormationsCarryBanners() => MCMSettings.Instance?.AiFormationsCarryBanners ?? ModConfiguration.AiFormationsCarryBannersDefault;

    internal override bool ReinforcementsBringBanners() => MCMSettings.Instance?.ReinforcementsBringBanners ?? ModConfiguration.ReinforcementsBringBannersDefault;

    internal override int PickUpDistance() => MCMSettings.Instance?.PickUpDistance ?? ModConfiguration.PickUpDistanceDefault;

    internal override ShowBannersMode? ShowBanners() => MCMSettings.Instance?.ShowBanners?.SelectedValue?.Mode;

    internal override bool ShowBannerTexts() => MCMSettings.Instance?.ShowBannerTexts ?? ModConfiguration.ShowBannerTextsDefault;

    internal override int ShowBannersDistance() => MCMSettings.Instance?.ShowBannersDistance ?? ModConfiguration.ShowBannersDistanceDefault;

    internal override bool LoggingEnabled() => MCMSettings.Instance?.LoggingEnabled ?? ModConfiguration.LoggingEnabledDefault;
}
