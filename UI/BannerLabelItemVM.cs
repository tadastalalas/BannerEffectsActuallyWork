using BannerEffectsActuallyWork.Missions;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace BannerEffectsActuallyWork.UI;

internal sealed class BannerLabelItemVM : ViewModel
{
    // Must match the item size in BEAW_BannerLabels.xml (unscaled units).
    private const float HalfWidth = 320f;
    private const float Height = 120f;

    // Metres: just above the flag of a bearer (from his eyes), and above a banner on the ground.
    private const float HeightAboveBearer = 2f;
    private const float HeightAboveGround = 0.8f;

    // At the greatest distance the text is invisible and small. It is fully there from this share of the distance on.
    private const float FullTextShare = 0.5f;
    private const float SmallestScale = 0.5f;

    private string _text = string.Empty;
    private string _color;
    private float _alpha;
    private float _x;
    private float _y;
    private bool _isVisible;

    internal BannerMarker Marker { get; private set; }

    // Size of the text, 1 = full. Not a font size: the game rounds those to whole pixels, so a growing text would jump.
    internal float Scale { get; private set; } = SmallestScale;

    // Keeps the bottom centre of the scaled text where it is, right above the banner.
    internal float ScaleOffsetX => HalfWidth * (1f - Scale);

    internal float ScaleOffsetY => Height * (1f - Scale);

    internal BannerLabelItemVM(BannerMarker marker, string color)
    {
        Marker = marker;
        _color = color;
        Update(marker, color);
    }

    internal void Update(BannerMarker marker, string color)
    {
        Marker = marker;
        Text = BannerLabelText.Describe(marker);
        Color = color;
    }

    // viewer: where the picture is taken from.
    internal void UpdatePosition(Camera camera, Vec3 viewer, float greatestDistance)
    {
        if (!TryGetPosition(out Vec3 position))
        {
            IsVisible = false;
            return;
        }

        float nearness = MathF.Clamp((greatestDistance - position.Distance(viewer)) / (greatestDistance * (1f - FullTextShare)), 0f, 1f);
        if (nearness <= 0f)
        {
            IsVisible = false;
            return;
        }

        float x = 0f, y = 0f, w = 0f;
        MBWindowManager.WorldToScreen(camera, position, ref x, ref y, ref w);

        // Behind the camera.
        if (w <= 0f)
        {
            IsVisible = false;
            return;
        }

        ScreenPositionX = x - HalfWidth;
        ScreenPositionY = y - Height;
        Alpha = nearness;
        Scale = MathF.Lerp(SmallestScale, 1f, nearness);
        IsVisible = true;
    }

    private bool TryGetPosition(out Vec3 position)
    {
        position = Vec3.Zero;
        if (Marker.Item != null)
        {
            if (Marker.Item.IsRemoved) return false;

            position = Marker.Item.GameEntity.GlobalPosition;
            position.z += HeightAboveGround;
            return true;
        }

        if (Marker.Bearer is not { } bearer || !bearer.IsActive()) return false;

        position = bearer.Position;
        position.z = bearer.GetEyeGlobalPosition().z + HeightAboveBearer;
        return true;
    }

    [DataSourceProperty]
    public string Text
    {
        get => _text;
        set
        {
            if (value == _text) return;
            _text = value;
            OnPropertyChangedWithValue(value, nameof(Text));
        }
    }

    [DataSourceProperty]
    public string Color
    {
        get => _color;
        set
        {
            if (value == _color) return;
            _color = value;
            OnPropertyChangedWithValue(value, nameof(Color));
        }
    }


    [DataSourceProperty]
    public float Alpha
    {
        get => _alpha;
        set
        {
            if (value == _alpha) return;
            _alpha = value;
            OnPropertyChangedWithValue(value, nameof(Alpha));
        }
    }

    [DataSourceProperty]
    public float ScreenPositionX
    {
        get => _x;
        set
        {
            if (value == _x) return;
            _x = value;
            OnPropertyChangedWithValue(value, nameof(ScreenPositionX));
        }
    }

    [DataSourceProperty]
    public float ScreenPositionY
    {
        get => _y;
        set
        {
            if (value == _y) return;
            _y = value;
            OnPropertyChangedWithValue(value, nameof(ScreenPositionY));
        }
    }

    [DataSourceProperty]
    public bool IsVisible
    {
        get => _isVisible;
        set
        {
            if (value == _isVisible) return;
            _isVisible = value;
            OnPropertyChangedWithValue(value, nameof(IsVisible));
        }
    }
}
