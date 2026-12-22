namespace BannerEffectsActuallyWork.Missions;

internal enum BannerMarkerState
{
    Working,
    OnGround,

    // Carried in a formation that already has a working banner.
    Spare
}
