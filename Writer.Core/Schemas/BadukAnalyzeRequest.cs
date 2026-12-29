using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace Writer.Core.Schemas;

/// <summary>예: { "moves": [["B","Q16"],["W","pass"]], "komi": 6.5 }</summary>
public partial record BadukAnalyzeRequest : IValidatableObject
{
    private const int MaxMoves = 500;

    [Required]
    public string[][]? Moves { get; init; }

    public double Komi { get; init; } = 6.5;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        // KataGo 는 정수 또는 반집 단위의 덤만 받는다.
        if (!double.IsFinite(Komi) || Math.Abs(Komi) > 150 || Komi * 2 != Math.Floor(Komi * 2))
            yield return new ValidationResult("덤은 -150 ~ 150 사이의 0.5 단위여야 합니다.", [nameof(Komi)]);

        if (Moves is null) yield break;

        if (Moves.Length > MaxMoves)
        {
            yield return new ValidationResult($"수순은 {MaxMoves}수까지입니다.", [nameof(Moves)]);
            yield break;
        }

        if (Moves.Any(m => m is not [("B" or "W"), { } point] || !Point().IsMatch(point)))
            yield return new ValidationResult("수는 [\"B\"|\"W\", 좌표|\"pass\"] 형식이어야 합니다.", [nameof(Moves)]);
    }

    // 19줄 GTP 좌표 (I 열은 없음)
    [GeneratedRegex(@"^(?:[A-HJ-T](?:1[0-9]|[1-9])|pass)\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Point();
}
