namespace BannerEffectsActuallyWork.Missions;

internal enum PickUpKind
{
    // Nobody fights next to the banner, and the man who fetches it has no enemy close to him.
    Calm,

    // A man on foot grabs a banner a few steps away in the middle of a fight.
    Melee,

    // A rider grabs it while he rides past.
    RidingPast
}
