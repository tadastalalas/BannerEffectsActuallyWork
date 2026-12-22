namespace BannerEffectsActuallyWork.Missions;

// What happens around a fallen banner right now.
internal readonly struct PickUpSituation(bool isCalm, bool isOutnumbered, bool isTooEarly)
{
    // No enemy who can still fight is next to it.
    internal bool IsCalm { get; } = isCalm;

    // More enemies than own men are next to it.
    internal bool IsOutnumbered { get; } = isOutnumbered;

    // It has just fallen, or somebody has just failed to get it: nobody takes a risk for it yet.
    internal bool IsTooEarly { get; } = isTooEarly;
}
