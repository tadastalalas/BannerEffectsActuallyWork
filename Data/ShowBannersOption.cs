using System;
using BannerEffectsActuallyWork.Core;
using TaleWorlds.Localization;

namespace BannerEffectsActuallyWork.Data;

// MCM dropdown item. Public because MCM shows it through reflection (ToString).
public sealed class ShowBannersOption
{
    // MCM saves the dropdown index: APPEND-ONLY, never reorder or remove entries.
    internal static readonly ShowBannersOption[] All =
    [
        new ShowBannersOption(ShowBannersMode.WhileKeyHeld, Texts.Ids.ShowBannersWhileKeyHeld),
        new ShowBannersOption(ShowBannersMode.Always, Texts.Ids.ShowBannersAlways),
        new ShowBannersOption(ShowBannersMode.Never, Texts.Ids.ShowBannersNever)
    ];

    private readonly TextObject _text;

    internal ShowBannersMode Mode { get; }

    private ShowBannersOption(ShowBannersMode mode, string text)
    {
        Mode = mode;
        _text = new TextObject(text);
    }

    public override string ToString() => _text.ToString();

    // Xml value: WhileKeyHeld, Always or Never, any case.
    internal static bool TryParse(string? value, out ShowBannersMode mode) =>
        Enum.TryParse(value?.Trim(), true, out mode) && Enum.IsDefined(typeof(ShowBannersMode), mode);

    internal static int IndexOf(string name)
    {
        if (!TryParse(name, out ShowBannersMode mode))
            return 0;

        for (int i = 0; i < All.Length; i++)
        {
            if (All[i].Mode == mode)
                return i;
        }

        return 0;
    }
}
