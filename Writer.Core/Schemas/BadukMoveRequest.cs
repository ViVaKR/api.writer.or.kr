using System.ComponentModel.DataAnnotations;

namespace Writer.Core.Schemas;

/// <summary>예: { "moves": [["B","Q16"]], "komi": 6.5, "level": "6k" }</summary>
public record BadukMoveRequest : BadukAnalyzeRequest
{
    [Required]
    [RegularExpression(@"^(?:(?:20|1[0-9]|[1-9])k|[1-9]d)$", ErrorMessage = "급수는 20k ~ 9d 형식이어야 합니다.")]
    public string? Level { get; init; }
}
