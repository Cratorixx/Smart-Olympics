using Microsoft.AspNetCore.HttpOverrides;
using SmartOlympics.Components;
using SmartOlympics.Services;

var builder = WebApplication.CreateBuilder(args);

// Bind to Render's injected PORT when deployed in a container
var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(port))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}

// Trust reverse-proxy headers (Render terminates HTTPS at the edge)
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

// Add Razor Components with Interactive Server render mode
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Register Smart Olympics competition service & self-hosted ML.NET AI Judge
builder.Services.AddSingleton<ISmartOlympicsService, SmartOlympicsService>();
builder.Services.AddSingleton<IAiJudgeService, MlNetAiJudgeService>();

var app = builder.Build();

app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

// Skip in-app HTTPS redirection when behind a cloud reverse proxy (e.g. Render)
if (string.IsNullOrWhiteSpace(port))
{
    app.UseHttpsRedirection();
}

app.UseStaticFiles();
app.UseAntiforgery();

app.MapGet("/health", () => Results.Ok("ok"));

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
