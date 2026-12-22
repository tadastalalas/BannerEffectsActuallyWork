using System;

namespace BannerEffectsActuallyWork.Data;

// Shape of ModConfiguration.xml and the only place where defaults and ranges live (MCMSettings uses them too).
public class ModConfiguration
{
    public const bool AiFormationsCarryBannersDefault = true;
    public const bool ReinforcementsBringBannersDefault = true;
    public const int PickUpDistanceDefault = 30;
    public const int PickUpDistanceMin = 0;
    public const int PickUpDistanceMax = 100;
    public const string ShowBannersDefault = nameof(ShowBannersMode.WhileKeyHeld);
    public const bool ShowBannerTextsDefault = true;
    public const int ShowBannersDistanceDefault = 100;
    public const int ShowBannersDistanceMin = 20;
    public const int ShowBannersDistanceMax = 1000;
    public const bool LoggingEnabledDefault = false;

    public BannersInBattleSection BannersInBattle { get; set; } = new();

    public BannerMarkersSection BannerMarkers { get; set; } = new();

    // Always the last section.
    public TechnicalSettingsSection TechnicalSettings { get; set; } = new();

    internal void Clamp()
    {
        BannersInBattle.PickUpDistance = Clamp(BannersInBattle.PickUpDistance, PickUpDistanceMin, PickUpDistanceMax);
        BannerMarkers.ShowBannersDistance = Clamp(BannerMarkers.ShowBannersDistance, ShowBannersDistanceMin, ShowBannersDistanceMax);
    }

    private static int Clamp(int value, int min, int max) => Math.Min(Math.Max(value, min), max);

    public class BannersInBattleSection
    {
        public bool AiFormationsCarryBanners { get; set; } = AiFormationsCarryBannersDefault;
        public bool ReinforcementsBringBanners { get; set; } = ReinforcementsBringBannersDefault;

        // Metres, 0 = only the game's own rule.
        public int PickUpDistance { get; set; } = PickUpDistanceDefault;
    }

    public class BannerMarkersSection
    {
        // WhileKeyHeld, Always or Never.
        public string ShowBanners { get; set; } = ShowBannersDefault;
        public bool ShowBannerTexts { get; set; } = ShowBannerTextsDefault;

        // Metres from the camera.
        public int ShowBannersDistance { get; set; } = ShowBannersDistanceDefault;
    }

    public class TechnicalSettingsSection
    {
        // Always the last entry.
        public bool LoggingEnabled { get; set; } = LoggingEnabledDefault;
    }
}