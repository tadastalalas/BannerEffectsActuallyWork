namespace BannerEffectsActuallyWork.Missions;

internal enum BannerState
{
    // The game never gave this formation a banner.
    None,

    // The formation has a banner, but nobody in it carries it: no bonus.
    Inactive,

    // A bearer carries it: the bonus works.
    Active
}
