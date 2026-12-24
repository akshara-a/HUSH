using Hush.Infrastructure.Privacy;
using Hush.Infrastructure.Support;
using Xunit;

namespace Hush.UnitTests;

public sealed class PrivacyAndSupportTests
{
    private readonly RegexPiiDetector _detector = new();

    [Fact]
    public void AnalyzeAndRedact_EmailAndIndianPhone_RedactsBoth()
    {
        var input = "Please reach me at alex.sample@example.com or +91 9876543210 if you want to talk.";
        var result = _detector.AnalyzeAndRedact(input);

        Assert.True(result.HasPii);
        Assert.Contains("email", result.DetectedTypes);
        Assert.Contains("phone", result.DetectedTypes);
        Assert.DoesNotContain("alex.sample@example.com", result.RedactedText);
        Assert.DoesNotContain("9876543210", result.RedactedText);
        Assert.Contains("[email removed]", result.RedactedText);
        Assert.Contains("[phone removed]", result.RedactedText);
    }

    [Fact]
    public void AnalyzeAndRedact_OrdinaryEmotionalLetter_DoesNotFlagPii()
    {
        var input = "Tonight felt quiet and heavy after work. I walked home for 20 minutes and just missed my grandmother.";
        var result = _detector.AnalyzeAndRedact(input);

        Assert.False(result.HasPii);
        Assert.Empty(result.DetectedTypes);
        Assert.Equal(input, result.RedactedText);
    }

    [Fact]
    public void AnalyzeAndRedact_SocialHandleAndUrl_RedactsBoth()
    {
        var input = "Find me on @quiet_writer_99 or https://example.org/profile";
        var result = _detector.AnalyzeAndRedact(input);

        Assert.True(result.HasPii);
        Assert.Contains("social_handle", result.DetectedTypes);
        Assert.Contains("url", result.DetectedTypes);
        Assert.DoesNotContain("@quiet_writer_99", result.RedactedText);
        Assert.DoesNotContain("https://example.org/profile", result.RedactedText);
    }

    [Fact]
    public void OwnerTokenService_HashesAndVerifiesConstantly()
    {
        var service = new OwnerTokenService();
        var token = service.GenerateToken();
        var hash = service.HashToken(token);

        Assert.NotEqual(token, hash);
        Assert.True(service.VerifyToken(token, hash));
        Assert.False(service.VerifyToken(token + "x", hash));
        Assert.False(service.VerifyToken("", hash));
    }

    [Fact]
    public void SupportResourceCatalogue_IndiaContainsVerifiedTeleManasAnd112()
    {
        var catalogue = new SupportResourceCatalogue();
        var india = catalogue.GetResources("IN");

        Assert.Equal("IN", india.CountryCode);
        Assert.False(india.IsFallbackToGlobal);
        Assert.Contains(india.Resources, r => r.Name == "Tele-MANAS" && r.Phone == "14416" && r.TollFree == "1-800-891-4416");
        Assert.Contains(india.Resources, r => r.IsEmergency && r.Phone == "112");
    }

    [Fact]
    public void SupportResourceCatalogue_UnknownCountryFallsBackToGlobal()
    {
        var catalogue = new SupportResourceCatalogue();
        var response = catalogue.GetResources("ZZ");

        Assert.Equal("GLOBAL", response.CountryCode);
        Assert.True(response.IsFallbackToGlobal);
    }
}
