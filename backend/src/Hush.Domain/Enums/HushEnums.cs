namespace Hush.Domain.Enums;

public enum LetterStatus
{
    Pending = 0,
    Published = 1,
    Held = 2,
    Rejected = 3
}

public enum ModerationDecision
{
    Publish = 0,
    Hold = 1,
    Reject = 2
}

public enum ModerationCategory
{
    SafeExpression = 0,
    SensitiveEmotions = 1,
    MentalHealthSupport = 2,
    PiiDetected = 3,
    HarmfulContent = 4,
    Spam = 5
}

public enum ModerationSeverity
{
    Low = 0,
    Moderate = 1,
    High = 2,
    Critical = 3
}

public enum SupportType
{
    None = 0,
    Emotional = 1,
    MentalHealth = 2,
    CrisisImmediate = 3
}

public enum ReactionType
{
    IHearYou = 0,
    SendingWarmth = 1,
    YouAreNotAlone = 2,
    ThisResonates = 3
}

public enum LetterMood
{
    Reflective = 0,
    Heavy = 1,
    Hopeful = 2,
    Grateful = 3,
    Anxious = 4,
    Grieving = 5,
    Lonely = 6,
    Frustrated = 7,
    QuietJoy = 8,
    Unspoken = 9
}

public static class ModerationCategoryMapper
{
    public static string ToWireValue(this ModerationCategory category) => category switch
    {
        ModerationCategory.SafeExpression => "safe_expression",
        ModerationCategory.SensitiveEmotions => "sensitive_emotions",
        ModerationCategory.MentalHealthSupport => "mental_health_support",
        ModerationCategory.PiiDetected => "pii_detected",
        ModerationCategory.HarmfulContent => "harmful_content",
        ModerationCategory.Spam => "spam",
        _ => throw new ArgumentOutOfRangeException(nameof(category), category, "Unknown moderation category.")
    };

    public static bool TryParseWireValue(string? value, out ModerationCategory category)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case "safe_expression":
                category = ModerationCategory.SafeExpression;
                return true;
            case "sensitive_emotions":
                category = ModerationCategory.SensitiveEmotions;
                return true;
            case "mental_health_support":
                category = ModerationCategory.MentalHealthSupport;
                return true;
            case "pii_detected":
                category = ModerationCategory.PiiDetected;
                return true;
            case "harmful_content":
                category = ModerationCategory.HarmfulContent;
                return true;
            case "spam":
                category = ModerationCategory.Spam;
                return true;
            default:
                category = default;
                return false;
        }
    }

    public static string ToWireValue(this ModerationDecision decision) => decision switch
    {
        ModerationDecision.Publish => "publish",
        ModerationDecision.Hold => "hold",
        ModerationDecision.Reject => "reject",
        _ => throw new ArgumentOutOfRangeException(nameof(decision), decision, "Unknown moderation decision.")
    };

    public static bool TryParseDecision(string? value, out ModerationDecision decision)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case "publish":
                decision = ModerationDecision.Publish;
                return true;
            case "hold":
                decision = ModerationDecision.Hold;
                return true;
            case "reject":
                decision = ModerationDecision.Reject;
                return true;
            default:
                decision = default;
                return false;
        }
    }

    public static string ToWireValue(this ModerationSeverity severity) => severity switch
    {
        ModerationSeverity.Low => "low",
        ModerationSeverity.Moderate => "moderate",
        ModerationSeverity.High => "high",
        ModerationSeverity.Critical => "critical",
        _ => throw new ArgumentOutOfRangeException(nameof(severity), severity, "Unknown moderation severity.")
    };

    public static bool TryParseSeverity(string? value, out ModerationSeverity severity)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case "low":
                severity = ModerationSeverity.Low;
                return true;
            case "moderate":
            case "medium":
                severity = ModerationSeverity.Moderate;
                return true;
            case "high":
                severity = ModerationSeverity.High;
                return true;
            case "critical":
                severity = ModerationSeverity.Critical;
                return true;
            default:
                severity = default;
                return false;
        }
    }

    public static string ToWireValue(this SupportType supportType) => supportType switch
    {
        SupportType.None => "none",
        SupportType.Emotional => "emotional",
        SupportType.MentalHealth => "mental_health",
        SupportType.CrisisImmediate => "crisis_immediate",
        _ => throw new ArgumentOutOfRangeException(nameof(supportType), supportType, "Unknown support type.")
    };

    public static bool TryParseSupportType(string? value, out SupportType supportType)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case "none":
            case null:
            case "":
                supportType = SupportType.None;
                return true;
            case "emotional":
                supportType = SupportType.Emotional;
                return true;
            case "mental_health":
                supportType = SupportType.MentalHealth;
                return true;
            case "crisis_immediate":
            case "crisis":
                supportType = SupportType.CrisisImmediate;
                return true;
            default:
                supportType = default;
                return false;
        }
    }
}
