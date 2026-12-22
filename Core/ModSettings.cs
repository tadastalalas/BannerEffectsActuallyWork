using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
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
    private const string McmAssemblyName = "MCMv5";

    private static ModConfiguration _xml = new();
    private static XmlSerializer? _serializer;
    private static bool _useMcm;

    // The xml stores a name; it is parsed once per Reload. In MCM mode it holds the default (fallback value).
    private static ShowBannersMode _xmlShowBanners;

    #region Banners in battle
    internal static bool AiFormationsCarryBanners => _useMcm ? McmAiFormationsCarryBanners() : _xml.BannersInBattle.AiFormationsCarryBanners;

    internal static bool ReinforcementsBringBanners => _useMcm ? McmReinforcementsBringBanners() : _xml.BannersInBattle.ReinforcementsBringBanners;

    internal static int PickUpDistance => _useMcm ? McmPickUpDistance() : _xml.BannersInBattle.PickUpDistance;
    #endregion

    #region Banner outlines and texts
    internal static ShowBannersMode ShowBanners => _useMcm ? McmShowBanners() : _xmlShowBanners;

    internal static bool ShowBannerTexts => _useMcm ? McmShowBannerTexts() : _xml.BannerMarkers.ShowBannerTexts;

    internal static int ShowBannersDistance => _useMcm ? McmShowBannersDistance() : _xml.BannerMarkers.ShowBannersDistance;
    #endregion

    #region Technical settings
    internal static bool LoggingEnabled => _useMcm ? McmLoggingEnabled() : _xml.TechnicalSettings.LoggingEnabled;
    #endregion

    private static XmlSerializer Serializer => _serializer ??= new XmlSerializer(typeof(ModConfiguration));

    // Called on every game start (campaign or custom battle).
    internal static void Reload()
    {
        _useMcm = false;
        _xml = new ModConfiguration();

        if (IsMcmLoaded())
        {
            if (McmHasSettings())
                _useMcm = true;
            else
                BeawLog.Warn("MCM is loaded but returned no settings for this mod. Using " + ModInfo.ConfigurationFileName + " instead.");
        }

        if (!_useMcm)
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

    private static bool IsMcmLoaded()
    {
        Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
        for (int i = 0; i < assemblies.Length; i++)
        {
            if (assemblies[i].GetName().Name == McmAssemblyName) return true;
        }

        return false;
    }

    // Every method that touches MCMSettings must be NoInlining and may only be called when MCM is loaded.
    // Otherwise the game tries to load MCM's classes and crashes when MCM is not installed.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmHasSettings() => MCMSettings.Instance != null;

    #region MCM reads
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmAiFormationsCarryBanners() => MCMSettings.Instance?.AiFormationsCarryBanners ?? ModConfiguration.AiFormationsCarryBannersDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmReinforcementsBringBanners() => MCMSettings.Instance?.ReinforcementsBringBanners ?? ModConfiguration.ReinforcementsBringBannersDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int McmPickUpDistance() => MCMSettings.Instance?.PickUpDistance ?? ModConfiguration.PickUpDistanceDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static ShowBannersMode McmShowBanners() => MCMSettings.Instance?.ShowBanners?.SelectedValue?.Mode ?? _xmlShowBanners;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmShowBannerTexts() => MCMSettings.Instance?.ShowBannerTexts ?? ModConfiguration.ShowBannerTextsDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int McmShowBannersDistance() => MCMSettings.Instance?.ShowBannersDistance ?? ModConfiguration.ShowBannersDistanceDefault;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool McmLoggingEnabled() => MCMSettings.Instance?.LoggingEnabled ?? ModConfiguration.LoggingEnabledDefault;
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
