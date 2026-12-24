namespace Hush.Infrastructure.AI;

public sealed class OllamaOptions
{
    public const string SectionName = "Ollama";

    public string BaseUrl { get; set; } = "http://localhost:11434";
    public string Model { get; set; } = "gemma4:e4b";
    public int TimeoutSeconds { get; set; } = 30;
    public string PromptVersion { get; set; } = "moderation_v2";
    public double Temperature { get; set; } = 0.0;
}
