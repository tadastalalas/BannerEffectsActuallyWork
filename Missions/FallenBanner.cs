using System;
using BannerEffectsActuallyWork.Core;
using TaleWorlds.MountAndBlade;

namespace BannerEffectsActuallyWork.Missions;

// A banner lying on the ground and the soldier who was sent to pick it up.
internal sealed class FallenBanner(SpawnedItemEntity item, Formation formation, Agent? owner, float time)
{
    private static readonly int ObstacleCount = Enum.GetValues(typeof(PickUpObstacle)).Length;

    private readonly float[] _obstacleSeconds = new float[ObstacleCount];

    internal SpawnedItemEntity Item { get; } = item;

    // The formation whose men may pick it up.
    internal Formation Formation { get; set; } = formation;

    // The lord whose banner it is.
    internal Agent? Owner { get; } = owner;

    // Mission time when it fell.
    internal float DroppedAt { get; } = time;

    // Mission time from which somebody may risk his life for it.
    internal float NextRiskyTry { get; set; } = time + Balance.RiskyPickUpPause;

    // Its formation had no men left: from then on it belongs to whoever picks it up.
    internal bool IsAbandoned { get; set; }

    // The soldier this mod sent. He stays the runner until he holds the banner or gives up.
    internal Agent? Runner { get; set; }

    internal float RunnerDeadline { get; set; }

    // What the runner put away before he picked the banner up. He takes it back when something stops him.
    internal MissionWeapon[]? RunnerWeapons { get; set; }

    // Somebody is on his way to the banner or picking it up, sent by this mod or on his own.
    internal Agent? Fetcher => Runner ?? Item.UserAgent ?? Item.MovingAgent;

    internal void AddObstacle(PickUpObstacle obstacle, float seconds) => _obstacleSeconds[(int)obstacle] += seconds;

    internal float GetObstacleSeconds(PickUpObstacle obstacle) => _obstacleSeconds[(int)obstacle];
}