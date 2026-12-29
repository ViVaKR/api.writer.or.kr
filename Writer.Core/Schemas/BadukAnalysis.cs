namespace Writer.Core.Schemas;

/// <summary>
/// 형세 판단 결과. 프론트의 IAnalysis 와 같은 모양.
/// ScoreLead 는 양수면 흑 우세, Winrate 는 흑 기준, Ownership 은 A19 부터 행 순서 361개.
/// </summary>
public record BadukAnalysis(double ScoreLead, double Winrate, string Best, double[] Ownership);
