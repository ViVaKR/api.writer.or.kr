using Writer.Core.EnumTypes;

namespace Writer.Shared.Exceptions;

public class WriterException(RsCode rsCode, string message) : Exception(message)
{
    public RsCode Code { get; } = rsCode;
}
