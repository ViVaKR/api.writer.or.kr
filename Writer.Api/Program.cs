// using Writer.Shared.Extensions;

var builder = WebApplication.CreateBuilder(args);

// * 1 Data Protection
// builder.Services.AddCommonDataProtection(builder.Configuration, builder.Environment);

builder.Services.AddControllers();

// builder.Services.AddConnections();
builder.Services.AddHealthChecks();

var app = builder.Build();

app.MapControllers();
app.MapHealthChecks("/healthz");

app.Run();
