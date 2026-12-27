using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Writer.Tests.Infrastructure;

/// <summary>시험용 Writer.Api 호스트. DB 교체 같은 설정은 여기에 모은다.</summary>
public sealed class WriterApiFactory : WebApplicationFactory<Program>
{
    public WriterApiFactory()
        => ClientOptions.BaseAddress = new Uri("https://localhost");
    protected override void ConfigureWebHost(IWebHostBuilder builder)
        => builder.UseEnvironment("Testing");
}
