namespace Writer.Shared.Configurations;

public class SchemaMarkers
{
    /// <summary> Auth 스키마 (Auth) </summary>
    public interface IAuthConfiguration { }

    /// <summary> Comment 스키마 (댓글) </summary>
    public interface ICommentConfiguration { }

    /// <summary> Public 스키마 (Ollama) </summary>
    public interface IPublicConfiguration { }

    /// <summary> Log 스키마 (접속 로그, 변경 이력 등) </summary>
    public interface ILogConfiguration { }

    /// <summary> Archive 스키마 (역사적 기록, 아카이브 등) </summary>
    public interface IArchiveConfiguration { }

}
