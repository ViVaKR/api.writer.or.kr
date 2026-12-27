using System.Xml.Linq;

namespace Writer.Tests.Architecture;

public sealed class DependencyRuleTests
{
    [Theory(DisplayName = "아래층은 위층을 참조하지 않는다")]
    [InlineData("Writer.Core", "Writer.Shared")]        // 추가: Core의 순혈 수호
    [InlineData("Writer.Core", "Writer.Api")]
    [InlineData("Writer.Core", "Writer.Migrations")]
    [InlineData("Writer.Shared", "Writer.Api")]
    [InlineData("Writer.Shared", "Writer.Migrations")]
    [InlineData("Writer.Migrations", "Writer.Api")]     // 추가: Api는 맨 위층
    public void Lower_layer_does_not_reference_upper_layer(string project, string forbidden)
    {
        var path = Path.Combine(SolutionRoot(), project, $"{project}.csproj");

        var references = XDocument.Load(path)
            .Descendants("ProjectReference")
            .Select(e => ((string?)e.Attribute("Include") ?? "").Replace('\\', '/'))
            .Select(Path.GetFileNameWithoutExtension);

        Assert.DoesNotContain(forbidden, references);
    }

    private static string SolutionRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Writer.slnx")))
                return dir.FullName;
        }

        throw new InvalidOperationException("Writer.slnx를 찾지 못했습니다.");
    }
}
