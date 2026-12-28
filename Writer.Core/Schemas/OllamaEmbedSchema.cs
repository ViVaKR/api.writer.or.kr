namespace Writer.Core.Schemas;

public record OllamaEmbedSchema(string Model, List<float[]> Embedding);
