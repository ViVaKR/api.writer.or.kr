using Viva.Chat;
using Writer.Shared.Extensions;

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
// builder.Services.AddIdentityConfigration();

// *6. Jwt Authentication

// *7. Ai Vector

// *8. Middleware

// *9. Business Logic
// builder.Services.AddBusinessService();

// *10. Database

// *11. Redis

// *12. VivaKR.Chat

// [Test] : curl -k -x POST "https://api.vivabm.com/hubs/chat/negotiate?site=vivabm&negotiateVersion=1"
builder.Services.AddVivaChat(options =>
{
    options.HubPath = "/hubs/chat";
    options.DefaultSiteId = "writer";
    options.MaxMessageLength = 8_000;
    options.HistoryOnJoin = 50;
});

builder.Services.AddControllers();

builder.Services.AddHealthChecks();

var app = builder.Build();

app.MapControllers();
app.MapHealthChecks("/healthz");

app.Run();
