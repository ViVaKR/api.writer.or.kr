using System.Net;
using System.Net.Http.Json;
using Writer.Tests.Infrastructure;

namespace Writer.Tests.Api;

public sealed class WeatherForecastTests(WriterApiFactory factory)
    : IClassFixture<WriterApiFactory>
{
    // 서버 형식을 참조하지 않고 응답 계약만 따로 적는다.
    private sealed record Forecast(DateOnly Date, int TemperatureC, int TemperatureF, string? Summary);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact(DisplayName = "일기예보는 다섯 날을 돌려준다")]
    public async Task Get_returns_five_forecasts()
    {
        using var client = factory.CreateClient();

        var forecasts = await client.GetFromJsonAsync<Forecast[]>("/weatherforecast", Token);

        Assert.NotNull(forecasts);
        Assert.Equal(5, forecasts.Length);
        Assert.All(forecasts, f => Assert.False(string.IsNullOrWhiteSpace(f.Summary)));
    }

    [Fact(DisplayName = "없는 길은 404로 답한다")]
    public async Task Unknown_route_returns_not_found()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/no-such-path", Token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
