using Writer.Core.EnumTypes;

namespace Writer.Core.Entities.Public;

/// <summary>저장한 기보. 계가는 화면에서 하므로 Result 는 연습 기록용이다. (승급·순위에 쓰지 않는다)</summary>
public class BadukGame
{
    public long Id { get; set; }
    public Guid UserId { get; set; }
    public required string MyColor { get; set; }       // B / W
    public required string OpponentLevel { get; set; }
    public decimal Komi { get; set; }
    public required string Sgf { get; set; }
    public int MoveCount { get; set; }
    public BadukGameStatus Status { get; set; } = BadukGameStatus.Playing;
    public string? Result { get; set; }                // SGF RE 표기 (예: B+3.5, W+R)
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
