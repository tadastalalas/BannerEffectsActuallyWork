namespace BannerEffectsActuallyWork.Missions;

// Why a reinforcement soldier brings no banner to a formation that waits for one (report only).
// Sorted: the further down, the closer he was to bringing one.
internal enum NoBannerReason
{
    // The formation has a working banner, or it is one of the player's that never had one.
    NotWaiting,

    SwitchedOff,

    FormationTooSmall,

    // His party has no lord with a banner (the player's formations: he does not belong to the lord whose banner it was).
    NoLordWithBanner,

    // His lord brought a banner, but has fallen or fled.
    LordGone,

    // Somebody else carries his lord's banner.
    BannerInUse,

    // The bonus of his lord's banner does nothing for the formation.
    BonusUseless,

    // His lord could have sent one, but the soldier did not arrive the game's normal way (another mod).
    NotAsked
}