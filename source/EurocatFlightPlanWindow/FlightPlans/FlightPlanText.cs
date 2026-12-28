using System.Text.RegularExpressions;

namespace EurocatFlightPlanWindow.FlightPlans;

/// <summary>
/// Converts the text of the window fields to the text that vatSys stores in the flight plan.
/// </summary>
public static class FlightPlanText
{
    // The REG/ item in the remarks
    static readonly Regex RegistrationRegex = new(
        @"(?<![A-Z0-9])REG/(\S+)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    static readonly Regex LineBreakRegex = new(@"\s*[\r\n]+\s*", RegexOptions.Compiled);
    static readonly Regex RepeatedSpaceRegex = new(@"\s{2,}", RegexOptions.Compiled);

    /// <summary>
    /// The text on one line. The route and the remarks wrap in the window, but vatSys stores them on one line.
    /// </summary>
    public static string OneLine(string? text) => LineBreakRegex.Replace(text ?? "", " ").Trim();

    /// <summary>
    /// The registration in the REG/ item of the remarks, or an empty string.
    /// </summary>
    public static string ParseRegistration(string? remarks)
    {
        var match = RegistrationRegex.Match(remarks ?? "");
        return match.Success ? match.Groups[1].Value.ToUpperInvariant() : "";
    }

    /// <summary>
    /// The remarks with the REG/ item set to the registration. An empty registration removes the REG/ item.
    /// </summary>
    public static string ApplyRegistration(string? remarks, string? registration)
    {
        remarks ??= "";
        registration = (registration ?? "").Trim().ToUpperInvariant();
        if (registration == ParseRegistration(remarks))
            return remarks;

        if (registration == "")
            return RepeatedSpaceRegex.Replace(RegistrationRegex.Replace(remarks, ""), " ").Trim();

        if (RegistrationRegex.IsMatch(remarks))
            return RegistrationRegex.Replace(remarks, "REG/" + registration, 1);

        return (remarks.Trim() + " REG/" + registration).Trim();
    }

    /// <summary>
    /// The remarks that vatSys stores for the OTHER and REGN fields.
    /// </summary>
    public static string GetRemarks(FlightPlanFieldValues fields) =>
        ApplyRegistration(OneLine(fields.Other), fields.Regn);

    /// <summary>
    /// The callsign in the form that vatSys uses.
    /// </summary>
    public static string NormaliseCallsign(string? callsign) => (callsign ?? "").Trim().ToUpperInvariant();
}
