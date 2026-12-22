namespace BannerEffectsActuallyWork.Missions;

// What this mod did for one team during a battle (report only).
internal sealed class BannerCounters
{
    // Lords' banners raised in formations that had none.
    internal int Raised { get; set; }

    // Banners that went with their bearer into another formation.
    internal int Followed { get; set; }

    // Soldiers sent to pick up a fallen banner.
    internal int Sent { get; set; }

    // Those of them who grabbed it in the middle of a fight, on foot and on horseback.
    internal int SentIntoMelee { get; set; }

    internal int SentRidingPast { get; set; }

    // Fallen banners given to another formation because their own had no men left.
    internal int TakenOver { get; set; }

    // Fallen banners removed by another mod before anybody fetched them. The game itself leaves them on the ground.
    internal int Vanished { get; set; }

    // New banners brought by reinforcements.
    internal int Brought { get; set; }
}
