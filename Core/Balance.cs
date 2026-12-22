namespace BannerEffectsActuallyWork.Core;

internal static class Balance
{
    // Seconds between two looks at every formation's banner (report only).
    internal const float BannerSampleInterval = 2f;

    // Seconds between two checks for formations without a banner, moved bearers and fallen banners.
    internal const float BannerCheckInterval = 1f;

    // Smaller AI formations get no lord's banner, and no smaller formation takes over an abandoned one: a handful of strays would waste it.
    internal const int MinTroopsForLordBanner = 10;

    // Metres. During the battle no banner is raised while an enemy is this close to its future bearer.
    internal const float RaiseBannerEnemyDistance = 40f;

    // Metres. Men this close to a fallen banner count as next to it. With an enemy among them, only those who risk it are sent (below).
    internal const float FallenBannerEnemyDistance = 10f;

    // Metres. A man whose own target is closer than this is fighting and only sent if he risks it (the game uses the same distance for picking up items).
    internal const float PickUpTargetDistance = 20f;

    // Metres. Somebody this close risks it in the middle of a fight. On foot only while enemies do not outnumber his side next to the banner; a rider does not stay there.
    internal const float MeleePickUpDistance = 8f;
    internal const float RiderPickUpDistance = 20f;

    // Seconds they have for it: they do not fight back on the way.
    internal const float MeleePickUpTime = 6f;
    internal const float RiderPickUpTime = 10f;

    // Seconds after a banner fell, or after a failed try, before somebody risks it. Otherwise men would die for it one after another.
    internal const float RiskyPickUpPause = 3f;

    // A soldier has this many seconds, plus the time for the distance at the slowest pace (metres per second), to reach a fallen banner.
    // Then somebody else is sent. The slowest one who made it so far ran 1.5 m/s.
    internal const float PickUpExtraTime = 10f;
    internal const float PickUpSlowestPace = 1f;
}