namespace ANLAbel.Core.Printing;

public readonly record struct PrintTicketCandidate(
    bool HasValidTicket,
    bool IsNoConflict,
    bool MediaMatches);

/// <summary>
/// Selects the best validated PrintTicket candidate returned by a printer driver.
/// Thermal printer drivers (such as Deli DL-888B, Gprinter, Xprinter, TSC)
/// routinely return <c>ConflictStatus.ConflictResolved</c> when merging custom
/// <c>PageMediaSize</c> or DPI values with <c>UserPrintTicket</c>. A resolved
/// conflict still carries a valid effective ticket and must not block printing.
/// </summary>
public static class PrintTicketValidationPolicy
{
    public const double ThermalMediaToleranceDip = 6.0;

    public static int SelectBestCandidateIndex(IReadOnlyList<PrintTicketCandidate> candidates)
    {
        ArgumentNullException.ThrowIfNull(candidates);

        var bestIndex = -1;
        var bestScore = -1;
        for (var i = 0; i < candidates.Count; i++)
        {
            var candidate = candidates[i];
            if (!candidate.HasValidTicket)
            {
                continue;
            }

            var score = (candidate.IsNoConflict, candidate.MediaMatches) switch
            {
                (true, true) => 4,
                (false, true) => 3,
                (true, false) => 2,
                (false, false) => 1
            };

            if (score > bestScore)
            {
                bestScore = score;
                bestIndex = i;
                if (bestScore == 4)
                {
                    break;
                }
            }
        }

        return bestIndex;
    }

    public static bool IsThermalMediaSizeCompatible(
        double expectedWidthMm,
        double expectedHeightMm,
        double effectiveWidthDip,
        double effectiveHeightDip,
        double toleranceDip = ThermalMediaToleranceDip)
    {
        return MediaDimensionContract.Matches(
            expectedWidthMm,
            expectedHeightMm,
            effectiveWidthDip,
            effectiveHeightDip,
            toleranceDip);
    }
}
