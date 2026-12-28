using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using vatsys;
using VatSysExtensions.Core;

namespace EurocatFlightPlanWindow.Settings;

/// <summary>
/// Keeps the selection of the Flight Plan Window (the window of this extension, or the vatSys window) in a file, so
/// that vatSys starts with the same window the next time.
/// </summary>
/// <remarks>
/// The file is in the vatSys files folder, and not in the profile. Thus, the selection is the same for all profiles,
/// and a profile update does not remove it.
/// </remarks>
public class FlightPlanWindowSettings(IErrorWindow errorWindow, ILogger<FlightPlanWindowSettings> logger)
{
    const string DirectoryName = "EurocatFlightPlanWindow";
    const string FileName = "Settings.json";

    // The key in the file
    const string IsEurocatWindowEnabledKey = "enabled";

    static readonly JsonSerializerOptions WriteOptions = new() { WriteIndented = true };

    /// <summary>
    /// The path of the file in the vatSys files folder.
    /// </summary>
    public static string FilePath => Path.Combine(Helpers.GetFilesFolder(), DirectoryName, FileName);

    /// <summary>
    /// Reads the selection. If there is no file, or the file cannot be read, the window of this extension is selected.
    /// </summary>
    /// <returns><c>true</c> if the window of this extension is selected.</returns>
    public bool LoadIsEurocatWindowEnabled()
    {
        try
        {
            return ReadFile()?[IsEurocatWindowEnabledKey]?.GetValue<bool>() ?? true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Cannot read {FilePath}", FilePath);
            errorWindow.Show($"Cannot read {FilePath}: {ex.Message}");
            return true;
        }
    }

    /// <summary>
    /// Writes the selection. The other keys in the file do not change.
    /// </summary>
    /// <param name="isEurocatWindowEnabled"><c>true</c> if the window of this extension is selected.</param>
    public void SaveIsEurocatWindowEnabled(bool isEurocatWindowEnabled)
    {
        try
        {
            var settings = TryReadFile() ?? new JsonObject();
            settings[IsEurocatWindowEnabledKey] = isEurocatWindowEnabled;

            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, settings.ToJsonString(WriteOptions));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Cannot write {FilePath}", FilePath);
            errorWindow.Show($"Cannot write {FilePath}: {ex.Message}");
        }
    }

    static JsonObject? ReadFile()
    {
        if (!File.Exists(FilePath))
            return null;

        return JsonNode.Parse(File.ReadAllText(FilePath)) as JsonObject;
    }

    // If the file is not correct JSON, write a new file
    static JsonObject? TryReadFile()
    {
        try
        {
            return ReadFile();
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
