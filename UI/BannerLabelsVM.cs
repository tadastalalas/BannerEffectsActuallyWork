using System;
using System.Collections.Generic;
using BannerEffectsActuallyWork.Missions;
using TaleWorlds.Engine;
using TaleWorlds.Library;

namespace BannerEffectsActuallyWork.UI;

internal sealed class BannerLabelsVM : ViewModel
{
    private readonly MBBindingList<BannerLabelItemVM> _labels = [];
    private bool _isEnabled;

    internal void Sync(List<BannerMarker> markers, Func<BannerMarker, string> getColor)
    {
        for (int i = _labels.Count - 1; i >= 0; i--)
        {
            if (FindMarker(markers, _labels[i].Marker) == null)
                _labels.RemoveAt(i);
        }

        for (int i = 0; i < markers.Count; i++)
        {
            BannerMarker marker = markers[i];
            BannerLabelItemVM? label = FindLabel(marker);
            if (label == null)
                _labels.Add(new BannerLabelItemVM(marker, getColor(marker)));
            else
                label.Update(marker, getColor(marker));
        }

        IsEnabled = true;
    }

    internal void UpdatePositions(Camera camera, Vec3 viewer, float greatestDistance)
    {
        for (int i = 0; i < _labels.Count; i++)
            _labels[i].UpdatePosition(camera, viewer, greatestDistance);
    }

    internal void Clear()
    {
        IsEnabled = false;
        _labels.Clear();
    }

    private BannerLabelItemVM? FindLabel(BannerMarker marker)
    {
        for (int i = 0; i < _labels.Count; i++)
        {
            if (_labels[i].Marker.IsSameBanner(marker)) return _labels[i];
        }

        return null;
    }

    private static BannerMarker? FindMarker(List<BannerMarker> markers, BannerMarker marker)
    {
        for (int i = 0; i < markers.Count; i++)
        {
            if (markers[i].IsSameBanner(marker)) return markers[i];
        }

        return null;
    }

    [DataSourceProperty]
    public MBBindingList<BannerLabelItemVM> Labels => _labels;

    [DataSourceProperty]
    public bool IsEnabled
    {
        get => _isEnabled;
        set
        {
            if (value == _isEnabled) return;
            _isEnabled = value;
            OnPropertyChangedWithValue(value, nameof(IsEnabled));
        }
    }
}
