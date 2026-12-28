namespace Writer.Core.Options;

public class StorageConfig
{
    public const string SectionName = nameof(StorageConfig);

    public string BasePath { get; set; } = string.Empty;
}
