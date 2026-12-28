namespace Writer.Core.Options;

public class WebConfig
{
    public const string SectionName = nameof(WebConfig);

    public Dictionary<string, string[]> Sites { get; init; }
        = [with(StringComparer.OrdinalIgnoreCase)];

    public IEnumerable<string> AllUrls => Sites.Values.SelectMany(x => x);
}
