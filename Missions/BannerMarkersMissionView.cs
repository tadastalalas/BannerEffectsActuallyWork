using System.Collections.Generic;
using BannerEffectsActuallyWork.Core;
using BannerEffectsActuallyWork.Data;
using BannerEffectsActuallyWork.UI;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.GauntletUI.BaseTypes;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.View;
using TaleWorlds.MountAndBlade.View.MissionViews;

namespace BannerEffectsActuallyWork.Missions;

// BEAW-FEATURE: outlines every banner on the battlefield and shows its bonus, formation and lord above it: green helps the player's side, red the enemy, grey is not working (with the reason); the text fades in and grows until half the distance | gate: setting:ShowBanners, setting:ShowBannerTexts, setting:ShowBannersDistance
[DefaultView]
public class BannerMarkersMissionView : MissionView
{
    private const string LayerName = "BEAWBannerLabels";
    private const string MovieName = "BEAW_BannerLabels";
    private const int LayerOrder = 1;

    // The widget in BEAW_BannerLabels.xml that holds one child per text.
    private const string LabelListId = "BannerLabelList";

    // Seconds between two looks at the banners. The texts follow their banners every frame.
    private const float RefreshInterval = 0.25f;

    private const string FriendlyHex = "#00D91AFF";
    private const string EnemyHex = "#FF0000FF";
    private const string NotWorkingHex = "#B3B3B3FF";
    private static readonly uint FriendlyColor = new Color(0f, 0.85f, 0.1f).ToUnsignedInteger();
    private static readonly uint EnemyColor = new Color(1f, 0f, 0f).ToUnsignedInteger();
    private static readonly uint NotWorkingColor = new Color(0.7f, 0.7f, 0.7f).ToUnsignedInteger();

    private readonly List<BannerMarker> _found = [];
    private readonly List<BannerMarker> _shown = [];
    private LordBannersMissionBehavior? _lordBanners;
    private GauntletLayer? _layer;
    private GauntletMovieIdentifier? _movie;
    private BannerLabelsVM? _labels;
    private float _sinceLastRefresh;
    private bool _isShowing;

    public override void OnMissionScreenTick(float dt)
    {
        base.OnMissionScreenTick(dt);

        if (!IsWanted() || FindLordBanners() is not { IsActive: true } lordBanners)
        {
            Hide();
            return;
        }

        _sinceLastRefresh += dt;
        if (!_isShowing || _sinceLastRefresh >= RefreshInterval)
        {
            _sinceLastRefresh = 0f;
            _isShowing = true;
            Refresh(lordBanners);
        }

        _labels?.UpdatePositions(MissionScreen.CombatCamera, Mission.Scene.LastFinalRenderCameraPosition, ModSettings.ShowBannersDistance);
        ScaleTexts();
    }

    // The finished text is stretched when it is drawn, so its size can change by any fraction.
    private void ScaleTexts()
    {
        if (_labels == null || _movie?.Movie?.RootWidget?.GetFirstInChildrenRecursive(static widget => widget.Id == LabelListId) is not { } list) return;

        MBBindingList<BannerLabelItemVM> labels = _labels.Labels;
        for (int i = 0; i < labels.Count && i < list.ChildCount; i++)
        {
            Widget text = list.GetChild(i).GetChild(0);
            text.AreaRect.SetVisualScale(labels[i].Scale, labels[i].Scale);
            text.AreaRect.SetVisualOffset(labels[i].ScaleOffsetX, labels[i].ScaleOffsetY);
        }
    }

    // At once, not at the next refresh: a fallen bearer must not stay outlined.
    public override void OnAgentRemoved(Agent affectedAgent, Agent affectorAgent, AgentState agentState, KillingBlow blow)
    {
        base.OnAgentRemoved(affectedAgent, affectorAgent, agentState, blow);

        for (int i = _shown.Count - 1; i >= 0; i--)
        {
            if (_shown[i].Bearer != affectedAgent) continue;

            SetBodyOutline(affectedAgent, null);
            _shown.RemoveAt(i);
        }
    }

    public override void OnMissionScreenFinalize()
    {
        Hide();
        if (_layer != null)
        {
            if (_movie != null) _layer.ReleaseMovie(_movie);
            MissionScreen.RemoveLayer(_layer);
        }

        _labels?.OnFinalize();
        _layer = null;
        _movie = null;
        _labels = null;
        base.OnMissionScreenFinalize();
    }

    private bool IsWanted() => ModSettings.ShowBanners switch
    {
        ShowBannersMode.Always => true,
        ShowBannersMode.WhileKeyHeld => Input.IsGameKeyDown(GenericGameKeyContext.ShowIndicators),
        _ => false
    };

    private LordBannersMissionBehavior? FindLordBanners() => _lordBanners ??= Mission.GetMissionBehavior<LordBannersMissionBehavior>();

    private void Refresh(LordBannersMissionBehavior lordBanners)
    {
        lordBanners.CollectMarkers(_found);
        RemoveDistantBanners();

        for (int i = 0; i < _shown.Count; i++)
        {
            if (!IsFound(_shown[i]))
                SetOutline(_shown[i], null);
        }

        _shown.Clear();
        for (int i = 0; i < _found.Count; i++)
        {
            SetOutline(_found[i], GetColor(_found[i]));
            _shown.Add(_found[i]);
        }

        if (!ModSettings.ShowBannerTexts)
        {
            _labels?.Clear();
            return;
        }

        if (_labels == null)
            CreateLabels();

        _labels?.Sync(_shown, GetHexColor);
    }

    // The render camera works with every camera mod. A banner in the player's own hands needs no outline.
    private void RemoveDistantBanners()
    {
        Vec3 camera = Mission.Scene.LastFinalRenderCameraPosition;
        float distance = ModSettings.ShowBannersDistance;
        for (int i = _found.Count - 1; i >= 0; i--)
        {
            Agent? bearer = _found[i].Bearer;
            Vec3 position = _found[i].Item?.GameEntity.GlobalPosition ?? bearer?.Position ?? camera;
            if (bearer is not { IsMainAgent: true } && position.DistanceSquared(camera) <= distance * distance) continue;

            // Just picked up: the banner still has the outline it had on the ground.
            SetBannerOutline(_found[i], null);
            _found.RemoveAt(i);
        }
    }

    private bool IsFound(BannerMarker marker)
    {
        for (int i = 0; i < _found.Count; i++)
        {
            if (_found[i].IsSameBanner(marker)) return true;
        }

        return false;
    }

    private void CreateLabels()
    {
        _labels = new BannerLabelsVM();
        _layer = new GauntletLayer(LayerName, LayerOrder);
        _movie = _layer.LoadMovie(MovieName, _labels);
        MissionScreen.AddLayer(_layer);
    }

    private void Hide()
    {
        if (!_isShowing) return;

        for (int i = 0; i < _shown.Count; i++)
            SetOutline(_shown[i], null);

        // A banner can have fallen or been picked up since the last refresh and still has its outline.
        _lordBanners?.CollectMarkers(_found);
        for (int i = 0; i < _found.Count; i++)
            SetOutline(_found[i], null);

        _shown.Clear();
        _labels?.Clear();
        _isShowing = false;
    }

    private static uint GetColor(BannerMarker marker) =>
        marker.State != BannerMarkerState.Working ? NotWorkingColor : IsFriendly(marker) ? FriendlyColor : EnemyColor;

    private static string GetHexColor(BannerMarker marker) =>
        marker.State != BannerMarkerState.Working ? NotWorkingHex : IsFriendly(marker) ? FriendlyHex : EnemyHex;

    private static bool IsFriendly(BannerMarker marker) => marker.Formation.Team is { } team && (team.IsPlayerTeam || team.IsPlayerAlly);

    private static void SetOutline(BannerMarker marker, uint? color)
    {
        SetBannerOutline(marker, color);

        // All Heroes Are Visible In Battle outlines captains in its own colour: two mods on one body would flicker.
        if (marker.Bearer is { } bearer && (color == null || bearer.Formation?.Captain != bearer))
            SetBodyOutline(bearer, color);
    }

    private static void SetBannerOutline(BannerMarker marker, uint? color)
    {
        if (marker.Item != null)
        {
            if (!marker.Item.IsRemoved)
                marker.Item.GameEntity.SetContourColor(color);

            return;
        }

        // Asking the game for the entity of an empty slot crashes it.
        if (marker.Bearer is not { Banner: not null } bearer || !bearer.IsActive()) return;

        WeakGameEntity banner = bearer.GetWeaponEntityFromEquipmentSlot(EquipmentIndex.ExtraWeaponSlot);
        if (banner.IsValid)
            banner.SetContourColor(color);
    }

    private static void SetBodyOutline(Agent agent, uint? color)
    {
        MBAgentVisuals visuals = agent.AgentVisuals;
        if (visuals != null && visuals.IsValid())
            visuals.SetContourColor(color);
    }
}
