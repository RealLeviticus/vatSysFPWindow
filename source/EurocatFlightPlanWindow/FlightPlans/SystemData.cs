using vatsys;

namespace EurocatFlightPlanWindow.FlightPlans;

/// <summary>
/// The label and system data of a flight plan (ASSR and OPDATA), as MOD changes it.
/// </summary>
public static class SystemData
{
    /// <summary>
    /// Checks the values, and returns an action that sets them. If a value is not valid, this method throws, and
    /// nothing changes.
    /// </summary>
    /// <param name="fdr">The flight plan.</param>
    /// <param name="assignedSsrCode">
    /// The new ASSR in octal, an empty string to remove the ASSR, or <c>null</c> to keep the ASSR.
    /// </param>
    /// <param name="opData">The new OPDATA, or <c>null</c> to keep the OPDATA.</param>
    /// <exception cref="FlightPlanFunctionException">A value is not valid.</exception>
    public static Action Prepare(FDP2.FDR fdr, string? assignedSsrCode, string? opData)
    {
        var ssr = assignedSsrCode?.Trim();
        var code = ssr is { Length: > 0 } ? ParseSsrCode(ssr) : (int?)null;
        var changesOpData = opData is not null && opData != fdr.LabelOpData;

        if ((ssr is not null || changesOpData) && !FlightPlanFunctionAvailability.IsSystemDataEditable(fdr))
            throw new FDRParseException(FDRParseException.CONT_FP_EXISTS, fdr.Callsign);

        return () =>
        {
            if (ssr is { Length: 0 })
                FDP2.SetASSR(fdr);
            else if (code is { } newCode && newCode != fdr.AssignedSSRCode)
                SetAssignedSsrCode(fdr, newCode);

            if (changesOpData)
                FDP2.SetLabelData(fdr, opData);
        };
    }

    /// <summary>
    /// The SSR code as the PSSR and ASSR fields show it: the mode A prefix and four octal digits (for example
    /// <c>A3412</c>).
    /// </summary>
    public static string FormatSsrCode(int code) => "A" + Convert.ToString(code, 8).PadLeft(4, '0');

    /// <summary>
    /// Reads an SSR code that the controller typed, with or without the mode A prefix (<c>A3412</c> or <c>3412</c>).
    /// </summary>
    /// <exception cref="FlightPlanFunctionException">The text is not an SSR code.</exception>
    public static int ParseSsrCode(string ssr)
    {
        var digits = ssr.Trim().ToUpperInvariant();
        if (digits.StartsWith("A", StringComparison.Ordinal))
            digits = digits.Substring(1);

        if (digits.Length != 4)
            throw new FlightPlanFunctionException("Invalid SSR code");

        try
        {
            return Convert.ToInt32(digits, 8);
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException or OverflowException)
        {
            throw new FlightPlanFunctionException("Invalid SSR code");
        }
    }

    static void SetAssignedSsrCode(FDP2.FDR fdr, int code)
    {
        try
        {
            FDP2.SetASSR(fdr, code);
        }
        catch (ArgumentException ex)
        {
            throw new FlightPlanFunctionException(ex.Message);
        }
    }
}
