namespace Writer.Core.Entities.Public;

/// <summary>바둑 설정. 사용자(auth.users)에는 신원만 두고 여기에 따로 둔다.</summary>
public class BadukProfile
{
    public Guid UserId { get; set; }
    public string? DeclaredRank { get; set; }    // 18k ~ 9d (본인이 밝힌 기력)
    public string? PreferredLevel { get; set; }  // 상대 AI 급수 20k ~ 9d
    public string? PreferredColor { get; set; }  // B / W
    public DateTime UpdatedAt { get; set; }
}
