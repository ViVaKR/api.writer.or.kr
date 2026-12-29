namespace Writer.Core.Options;

/// <summary>M1 의 바둑 중계(baduk-bridge) 설정. ApiKey 는 Secret 에서만 주입.</summary>
public class BadukConfig
{
    public const string SectionName = "Baduk";

    public string BaseUrl { get; set; } = string.Empty;

    public string ApiKey { get; set; } = string.Empty;

    public int TimeoutSeconds { get; set; } = 60;
}
