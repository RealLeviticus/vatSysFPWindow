using System.Text.RegularExpressions;
using vatsys;

namespace EurocatFlightPlanWindow.FlightPlans;

/// <summary>
/// The levels of a flight plan, as the PRL and CFL functions show them.
/// </summary>
/// <remarks>
/// A level is three digits, in hundreds of feet (for example, <c>090</c>). The cleared level is <c>lll</c>, or
/// <c>lllBuuu</c> for a block clearance from the lower level <c>lll</c> to the upper level <c>uuu</c>.
/// </remarks>
public static class FlightPlanLevels
{
    static readonly Regex ClearedLevelFormat = new(@"^(?<lower>\d{3})(B(?<upper>\d{3}))?$", RegexOptions.Compiled);

    /// <summary>
    /// The last level that the pilot reported, in hundreds of feet (for example, <c>090</c>), or an empty string.
    /// </summary>
    public static string PresentLevel(FDP2.FDR fdr) => fdr.PRL > 0 ? (fdr.PRL / 100).ToString("D3") : "";

    /// <summary>
    /// The cleared level: <c>lll</c>, <c>lllBuuu</c> for a block clearance, or an empty string if there is none.
    /// </summary>
    public static string ClearedLevel(FDP2.FDR fdr)
    {
        int lower = fdr.CFLLower / 100, upper = fdr.CFLUpper / 100;
        if (lower <= 0 && upper <= 0)
            return "";

        if (lower <= 0 || upper <= lower)
            return Math.Max(lower, upper).ToString("D3");

        return $"{lower:D3}B{upper:D3}";
    }

    /// <summary>
    /// Reads a cleared level that the controller typed: <c>lll</c>, or <c>lllBuuu</c>. The levels are in feet.
    /// <c>Upper</c> is <c>null</c> for a level that is not a block.
    /// </summary>
    /// <exception cref="FlightPlanFunctionException">The text is not a cleared level.</exception>
    public static (int Lower, int? Upper) ParseClearedLevel(string text)
    {
        var level = text.Trim().ToUpperInvariant();
        if (level.Length == 0)
            throw new FlightPlanFunctionException("'CFL' : level required");

        var match = ClearedLevelFormat.Match(level);
        if (!match.Success)
            throw new FlightPlanFunctionException($"'{level}' : format is lll or lllBuuu");

        var lower = int.Parse(match.Groups["lower"].Value);
        if (!match.Groups["upper"].Success)
            return (lower * 100, null);

        var upper = int.Parse(match.Groups["upper"].Value);
        if (upper <= lower)
            throw new FlightPlanFunctionException($"'{level}' : upper level must be above the lower level");

        return (lower * 100, upper * 100);
    }
}
