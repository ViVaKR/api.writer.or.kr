namespace Writer.Core.Options;

public class Ollama
{
    public const string SectionName = nameof(Ollama);

    public required string BaseUrl { get; set; }
    public required string Model { get; set; }
}
