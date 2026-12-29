using System;
using System.IO;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Serialization;
using BannerEffectsActuallyWork.Data;
using BannerEffectsActuallyWork.Diagnostics;

namespace BannerEffectsActuallyWork.Core;

// The only place mod code reads settings from. MCM loaded -> MCM. MCM not loaded -> ModConfiguration.xml.
internal static class ModSettings
{
    private static ModConfiguration _xml = new();
    private static XmlSerializer? _serializer;
    private static McmBridge? _mcm;

    // The xml stores a name; it is parsed once per Reload. In MCM mode it holds the default (fallback value).
    private static ShowBannersMode _xmlShowBanners;

    #region Banners in battle
    internal static bool AiFormationsCarryBanners => _mcm != null ? _mcm.AiFormationsCarryBanners() : _xml.BannersInBattle.AiFormationsCarryBanners;

    internal static bool ReinforcementsBringBanners => _mcm != null ? _mcm.ReinforcementsBringBanners() : _xml.BannersInBattle.ReinforcementsBringBanners;

    internal static int PickUpDistance => _mcm != null ? _mcm.PickUpDistance() : _xml.BannersInBattle.PickUpDistance;
    #endregion

    #region Banner outlines and texts
    internal static ShowBannersMode ShowBanners => _mcm != null ? _mcm.ShowBanners() ?? _xmlShowBanners : _xmlShowBanners;

    internal static bool ShowBannerTexts => _mcm != null ? _mcm.ShowBannerTexts() : _xml.BannerMarkers.ShowBannerTexts;

    internal static int ShowBannersDistance => _mcm != null ? _mcm.ShowBannersDistance() : _xml.BannerMarkers.ShowBannersDistance;
    #endregion

    #region Technical settings
    internal static bool LoggingEnabled => _mcm != null ? _mcm.LoggingEnabled() : _xml.TechnicalSettings.LoggingEnabled;
    #endregion

    private static XmlSerializer Serializer => _serializer ??= new XmlSerializer(typeof(ModConfiguration));

    // Called on every game start (campaign or custom battle).
    internal static void Reload()
    {
        _mcm = null;
        _xml = new ModConfiguration();

        if (McmBridge.Current is { } mcm)
        {
            if (mcm.HasSettings())
                _mcm = mcm;
            else
                BeawLog.Warn("MCM is loaded but returned no settings for this mod. Using " + ModInfo.ConfigurationFileName + " instead.");
        }

        if (_mcm == null)
            _xml = LoadFromFile();

        ParseShowBanners();
    }

    // An unknown name falls back to the default in memory only; the file keeps what the player typed.
    private static void ParseShowBanners()
    {
        string? value = _xml.BannerMarkers.ShowBanners;
        if (ShowBannersOption.TryParse(value, out _xmlShowBanners)) return;

        BeawLog.Warn(ModInfo.ConfigurationFileName + ": unknown ShowBanners value '" + value + "'. Using the default " + ModConfiguration.ShowBannersDefault + ".");
        ShowBannersOption.TryParse(ModConfiguration.ShowBannersDefault, out _xmlShowBanners);
    }

    #region MCM reads
    #endregion

    private static ModConfiguration LoadFromFile()
    {
        string path = Path.Combine(ModInfo.ModuleRoot, ModInfo.ConfigurationFileName);
        ModConfiguration configuration = new();

        if (!File.Exists(path))
        {
            BeawLog.Warn(ModInfo.ConfigurationFileName + " was missing. Created it with the default settings.");
            TryWrite(path, configuration);
            return configuration;
        }

        try
        {
            configuration = Read(path);
            if (!HasEverySetting(path, configuration))
            {
                BeawLog.Warn(ModInfo.ConfigurationFileName + " had missing settings. Added them with their default values.");
                TryWrite(path, configuration);
            }
        }
        catch (Exception ex) when (ex is InvalidOperationException or XmlException)
        {
            BeawLog.Warn(ModInfo.ConfigurationFileName + " was broken and was replaced with the default settings. Reason: " + (ex.InnerException?.Message ?? ex.Message));
            configuration = new ModConfiguration();
            TryWrite(path, configuration);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            BeawLog.Warn(ModInfo.ConfigurationFileName + " could not be opened. Using the default settings. Reason: " + ex.Message);
            configuration = new ModConfiguration();
        }

        // Out-of-range values are corrected in memory only; the file keeps what the player typed.
        configuration.Clamp();
        return configuration;
    }

    private static ModConfiguration Read(string path)
    {
        using FileStream stream = File.OpenRead(path);
        return Serializer.Deserialize(stream) as ModConfiguration ?? new ModConfiguration();
    }

    private static void TryWrite(string path, ModConfiguration configuration)
    {
        try
        {
            XmlWriterSettings writerSettings = new() { Indent = true, Encoding = Encoding.UTF8 };
            using XmlWriter writer = XmlWriter.Create(path, writerSettings);
            Serializer.Serialize(writer, configuration, NoNamespaces());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            BeawLog.Warn(ModInfo.ConfigurationFileName + " could not be written. The settings are kept in memory for this session. Reason: " + ex.Message);
        }
    }

    private static bool HasEverySetting(string path, ModConfiguration configuration)
    {
        XDocument complete = new();
        using (XmlWriter writer = complete.CreateWriter())
        {
            Serializer.Serialize(writer, configuration, NoNamespaces());
        }

        XElement? fileRoot = XDocument.Load(path).Root;
        return fileRoot != null && complete.Root != null && ContainsEveryElement(fileRoot, complete.Root);
    }

    private static bool ContainsEveryElement(XElement actual, XElement expected)
    {
        foreach (XElement expectedChild in expected.Elements())
        {
            XElement? actualChild = actual.Element(expectedChild.Name);
            if (actualChild == null || !ContainsEveryElement(actualChild, expectedChild)) return false;
        }

        return true;
    }

    private static XmlSerializerNamespaces NoNamespaces()
    {
        XmlSerializerNamespaces namespaces = new();
        namespaces.Add(string.Empty, string.Empty);
        return namespaces;
    }
}
