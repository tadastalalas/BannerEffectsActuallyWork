namespace BannerEffectsActuallyWork.Missions;

// Why nobody goes for a fallen banner (report only). Sorted: the further down, the closer somebody was to going.
internal enum PickUpObstacle
{
    None,

    // Its own formation has no men left, and no other one is big enough, without a banner and helped by the bonus.
    NoFormationNeedsIt,

    NobodyWithinReach,

    // Heroes, men who strike, block, flee or hold something already, men without a one-handed weapon.
    NobodySuitable,

    // Nobody fights next to it, but every suitable man has an enemy close to him and is too far away to risk it.
    SuitableMenFighting,

    // Enemies are next to it, and every suitable man is too far away to risk it.
    EnemyNearby,

    // Somebody on foot is close enough, but more enemies than own men are next to it.
    Outnumbered,

    // Somebody is about to risk it.
    TooEarly
}
