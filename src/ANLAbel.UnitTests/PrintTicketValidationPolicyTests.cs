using ANLAbel.Core.Printing;
using Xunit;

namespace ANLAbel.UnitTests;

public sealed class PrintTicketValidationPolicyTests
{
    [Fact]
    public void SelectBestCandidateIndex_PrefersNoConflictWithMatchingMedia()
    {
        var candidates = new[]
        {
            new PrintTicketCandidate(HasValidTicket: true, IsNoConflict: false, MediaMatches: true),
            new PrintTicketCandidate(HasValidTicket: true, IsNoConflict: true, MediaMatches: false),
            new PrintTicketCandidate(HasValidTicket: true, IsNoConflict: true, MediaMatches: true)
        };

        Assert.Equal(2, PrintTicketValidationPolicy.SelectBestCandidateIndex(candidates));
    }

    [Fact]
    public void SelectBestCandidateIndex_AcceptsConflictResolved_WhenThermalDriverCoercesTicket()
    {
        // Deli DL-888B(NEW) and similar thermal drivers return ConflictResolved
        // with a valid ValidatedPrintTicket. Printing must proceed instead of throwing.
        var candidates = new[]
        {
            new PrintTicketCandidate(HasValidTicket: true, IsNoConflict: false, MediaMatches: false)
        };

        Assert.Equal(0, PrintTicketValidationPolicy.SelectBestCandidateIndex(candidates));
    }

    [Fact]
    public void SelectBestCandidateIndex_PrefersConflictResolvedWithMatchingMedia_OverNoConflictMismatchedMedia()
    {
        var candidates = new[]
        {
            new PrintTicketCandidate(HasValidTicket: true, IsNoConflict: true, MediaMatches: false),
            new PrintTicketCandidate(HasValidTicket: true, IsNoConflict: false, MediaMatches: true)
        };

        Assert.Equal(1, PrintTicketValidationPolicy.SelectBestCandidateIndex(candidates));
    }

    [Fact]
    public void SelectBestCandidateIndex_ReturnsMinusOne_WhenNoValidTicketExists()
    {
        var candidates = new[]
        {
            new PrintTicketCandidate(HasValidTicket: false, IsNoConflict: true, MediaMatches: true),
            new PrintTicketCandidate(HasValidTicket: false, IsNoConflict: false, MediaMatches: false)
        };

        Assert.Equal(-1, PrintTicketValidationPolicy.SelectBestCandidateIndex(candidates));
    }

    [Fact]
    public void IsThermalMediaSizeCompatible_Allows203DpiRoundingWithinTolerance()
    {
        // 40x30 mm label; driver rounds by ~1 mm (3.78 DIP) due to 203 DPI dot grid
        const double dipPerMm = 96.0 / 25.4;
        var widthDip = 41.0 * dipPerMm;
        var heightDip = 29.0 * dipPerMm;

        Assert.True(PrintTicketValidationPolicy.IsThermalMediaSizeCompatible(40, 30, widthDip, heightDip));
    }

    [Fact]
    public void IsThermalMediaSizeCompatible_RejectsClearlyDifferentDefaultRollSize()
    {
        const double dipPerMm = 96.0 / 25.4;
        var a4WidthDip = 210.0 * dipPerMm;
        var a4HeightDip = 297.0 * dipPerMm;

        Assert.False(PrintTicketValidationPolicy.IsThermalMediaSizeCompatible(40, 30, a4WidthDip, a4HeightDip));
    }
}
