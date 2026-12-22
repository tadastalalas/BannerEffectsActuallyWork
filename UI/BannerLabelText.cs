using BannerEffectsActuallyWork.Core;
using BannerEffectsActuallyWork.Missions;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace BannerEffectsActuallyWork.UI;

// The text above a banner: bonus, formation and lord, and why it is not working.
internal static class BannerLabelText
{
    private const string NewLine = "\n";
    private const string LordSeparator = " - ";
    private const float PercentFactor = 100f;

    internal static string Describe(BannerMarker marker)
    {
        string text = DescribeBonus(marker.Banner) + NewLine + DescribeFormation(marker);
        return marker.State switch
        {
            BannerMarkerState.OnGround => text + NewLine + Texts.BannerOnGround,
            BannerMarkerState.Spare => text + NewLine + Texts.BannerSpare,
            _ => text
        };
    }

    // The bonus is described by its name: the game's own long description of "less ranged damage" shows the text of the morale bonus.
    // TODO-BEAW: the game's name "Increased Morale Shock" is misleading: the bearer's side gains more morale, enemies do not lose more.
    private static string DescribeBonus(ItemObject banner)
    {
        BannerComponent? component = banner.BannerComponent;
        return component?.BannerEffect == null
            ? banner.Name.ToString()
            : $"{component.BannerEffect.Name} {MathF.Round(MathF.Abs(component.GetBannerEffectBonus()) * PercentFactor)}%";
    }

    // The number is the key that selects the formation.
    private static string DescribeFormation(BannerMarker marker)
    {
        string formation = $"{FormationRoles.GetTroopTypeName(FormationRoles.GetMainTroopType(marker.Formation))} {marker.Formation.Index + 1}";
        return marker.Owner == null ? formation : formation + LordSeparator + marker.Owner.Name;
    }
}
