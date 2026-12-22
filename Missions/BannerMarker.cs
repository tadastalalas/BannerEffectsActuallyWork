using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace BannerEffectsActuallyWork.Missions;

// One banner on the field as the player sees it: carried by a bearer, or lying on the ground as an item.
internal sealed class BannerMarker(Agent? bearer, SpawnedItemEntity? item, ItemObject banner, Formation formation, Agent? owner, BannerMarkerState state)
{
    internal Agent? Bearer { get; } = bearer;

    internal SpawnedItemEntity? Item { get; } = item;

    internal ItemObject Banner { get; } = banner;

    internal Formation Formation { get; } = formation;

    // The lord whose banner it is.
    internal Agent? Owner { get; } = owner;

    internal BannerMarkerState State { get; } = state;

    internal bool IsSameBanner(BannerMarker other) => Bearer == other.Bearer && Item == other.Item;
}
