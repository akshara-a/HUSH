using System.Text.Json;
using System.Text.Json.Serialization;
using Hush.Application.Common.Interfaces;
using Hush.Application.Common.Models;

namespace Hush.Infrastructure.Support;

public sealed class SupportResourceCatalogue : ISupportResourceCatalogue
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly string _verificationNote;
    private readonly Dictionary<string, CountryEntry> _byCode;
    private readonly IReadOnlyList<CountryOptionDto> _countries;

    public SupportResourceCatalogue(string? customFilePath = null)
    {
        var path = customFilePath
            ?? Path.Combine(AppContext.BaseDirectory, "Support", "support-resources.json");

        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Support resource catalogue not found at '{path}'.", path);
        }

        var json = File.ReadAllText(path);
        var model = JsonSerializer.Deserialize<CatalogueFile>(json, JsonOptions)
            ?? throw new InvalidOperationException("Failed to deserialize support resource catalogue.");

        _verificationNote = model.VerificationNote;
        _byCode = model.Countries.ToDictionary(
            c => c.Code.ToUpperInvariant(),
            StringComparer.OrdinalIgnoreCase);
        _countries = model.Countries
            .Select(c => new CountryOptionDto(c.Code.ToUpperInvariant(), c.Name))
            .ToList();
    }

    public IReadOnlyList<CountryOptionDto> GetSupportedCountries() => _countries;

    public SupportCatalogueResponse GetResources(string? countryCode)
    {
        var requested = string.IsNullOrWhiteSpace(countryCode)
            ? "GLOBAL"
            : countryCode.Trim().ToUpperInvariant();

        var isFallback = false;
        if (!_byCode.TryGetValue(requested, out var entry))
        {
            isFallback = true;
            entry = _byCode["GLOBAL"];
        }

        return new SupportCatalogueResponse(
            CountryCode: entry.Code,
            CountryName: entry.Name,
            IsFallbackToGlobal: isFallback,
            VerificationNote: _verificationNote,
            Resources: entry.Resources,
            AvailableCountries: _countries);
    }

    private sealed class CatalogueFile
    {
        [JsonPropertyName("verificationNote")]
        public string VerificationNote { get; set; } = string.Empty;

        [JsonPropertyName("countries")]
        public List<CountryEntry> Countries { get; set; } = [];
    }

    private sealed class CountryEntry
    {
        [JsonPropertyName("code")]
        public string Code { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("resources")]
        public List<HelplineResourceDto> Resources { get; set; } = [];
    }
}
