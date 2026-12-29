using Viva.Chat;
using Writer.Shared.Constants;
using Writer.Shared.Extensions;
using Writer.Shared.Middlewares;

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
    options.AllowedSites = ["vivabm"];
    options.MaxMessageLength = 8_000;
    options.HistoryOnJoin = 50;
});

// *13. Baduk (KataGo)
builder.Services.AddBadukServices(builder.Configuration);

builder.Services.AddControllers();

builder.Services.AddHealthChecks();

var app = builder.Build();

// 순서가 중요: 접속자 IP 복원 → 오류 처리 → 라우팅 → CORS → 인증 → 처리율 제한 → 권한
app.UseForwardedHeaders();
app.UseMiddleware<GlobalResponseMiddleware>();
app.UseExceptionHandler();
app.UseRouting();
app.UseCors(AppInfrastructure.CorsPolicy);

// VivaKR.Chat 2
app.MapVivaChat();

app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/healthz");

app.Run();
