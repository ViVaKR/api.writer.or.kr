using Viva.Chat;
using Writer.Shared.Constants;
using Writer.Shared.Extensions;
using Writer.Shared.Middlewares;
using Writer.Shared.Seeds;

// ==============================================================
// 1반: [빌드업 및 선수단 등록 센터] (var app = builder.Build(); 윗부분)
// ==============================================================
var builder = WebApplication.CreateBuilder(args);

// * 1 Data Protection
builder.Services.AddCommonDataProtection(builder.Configuration, builder.Environment, builder.Logging);

// *2. Configuration
builder.Services.AddApplicationOptions(builder.Configuration);

// *3. Infrastructure
builder.Services.AddInfrastructureConfigs();

// *4. Controller
builder.Services.AddControllerServices();

// *5. Identity
builder.Services.AddIdentityConfiguration();

// *6. Jwt Authentication
builder.Services.AddJwtAuthentication(builder.Configuration);

// *7. Ai Vector
builder.Services.AddAiServices(builder.Configuration);

// *8. Middleware
builder.Services.AddWriterMiddlewares();

// *9. Business Logic
builder.Services.AddBusinessService();

// *10. Database
builder.Services.AddDatabases(builder.Configuration);

// *11. Redis
builder.Services.AddRedisCaching(builder.Configuration);

// *12. VivaKR.Chat
// [Test] : curl -k -x POST "https://api.vivabm.com/hubs/chat/negotiate?site=vivabm&negotiateVersion=1"
builder.Services.AddVivaChat(options =>
{
    options.HubPath = "/hubs/chat";
    options.DefaultSiteId = "writer";
    options.AllowedSites = ["writer"];
    options.MaxMessageLength = 8_000;
    options.HistoryOnJoin = 50;
});

// *13. Baduk (KataGo)
builder.Services.AddBadukServices(builder.Configuration);

var app = builder.Build();

// 기본 역할 시드. DB 가 준비되지 않아도 바둑 등 다른 기능은 떠야 하므로 기록만 남긴다.
try
{
    await app.SeedRunAsync();
}
catch (Exception ex)
{
    app.Logger.LogError(ex, "역할 시드 실패: 가입이 동작하지 않습니다. DB 상태를 확인하세요.");
}

// 순서가 중요: 접속자 IP 복원 → 오류 처리 → 라우팅 → CORS → 인증 → 처리율 제한 → 권한
app.UseWriterMiddlewares(app.Environment);

app.MapControllers();
app.UseCommonHealthChecks();

app.MapVivaChat();

await app.RunAsync();
