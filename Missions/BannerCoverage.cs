using System;
using System.Text;

namespace BannerEffectsActuallyWork.Missions;

// How long one team's troops fought with an active, inactive or no banner. Unit: troops x seconds.
internal sealed class BannerCoverage
{
    private static readonly FormationRole[] Roles = (FormationRole[])Enum.GetValues(typeof(FormationRole));
    private static readonly int StateCount = Enum.GetValues(typeof(BannerState)).Length;

    private readonly float[,] _troopSeconds = new float[Roles.Length, StateCount];

    internal int Drops { get; set; }

    internal int PickUps { get; set; }

    // Soldiers who arrived after the battle had started.
    internal int Reinforcements { get; set; }

    internal void Add(FormationRole role, BannerState state, int troops, float seconds) =>
        _troopSeconds[(int)role, (int)state] += troops * seconds;

    internal void AppendTo(StringBuilder report, BannerCounters? counters)
    {
        // The general's own formation is one man without a banner by design: listed, but not part of the total.
        float[] total = new float[StateCount];
        for (int r = 0; r < Roles.Length; r++)
        {
            if (Roles[r] == FormationRole.General) continue;
            for (int s = 0; s < StateCount; s++) total[s] += _troopSeconds[r, s];
        }

        AppendLine(report, "All troops", total);
        for (int r = 0; r < Roles.Length; r++)
        {
            float[] role = new float[StateCount];
            for (int s = 0; s < StateCount; s++) role[s] = _troopSeconds[r, s];
            AppendLine(report, Roles[r].ToString(), role);
        }

        report.AppendLine().Append($"    Banner dropped {Drops}x, picked up {PickUps}x, reinforcements {Reinforcements}");
        if (counters != null)
        {
            report.AppendLine().Append($"    This mod: lords' banners raised {counters.Raised}x, banners gone with their bearer {counters.Followed}x, " +
                                       $"soldiers sent to a fallen banner {counters.Sent}x (in a melee {counters.SentIntoMelee}x, riding past {counters.SentRidingPast}x), fallen banners given to another formation {counters.TakenOver}x, " +
                                       $"fallen banners vanished {counters.Vanished}x, new banners brought by reinforcements {counters.Brought}x");
        }
    }

    private static void AppendLine(StringBuilder report, string label, float[] states)
    {
        float sum = 0f;
        for (int s = 0; s < states.Length; s++) sum += states[s];
        if (sum <= 0f) return;

        report.AppendLine().Append($"    {label}: active {Percent(states[(int)BannerState.Active], sum)}, " +
                                   $"inactive {Percent(states[(int)BannerState.Inactive], sum)}, " +
                                   $"never had one {Percent(states[(int)BannerState.None], sum)}");
    }

    private static string Percent(float part, float whole) => BannerLogText.Percent(part / whole);
}
