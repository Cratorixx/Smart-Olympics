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

// Register Smart Olympics data service (Supabase PostgreSQL when env vars are set, in-memory fallback otherwise)
var supabaseUrl = Environment.GetEnvironmentVariable("SUPABASE_URL") ?? builder.Configuration["Supabase:Url"];
var supabaseAnonKey = Environment.GetEnvironmentVariable("SUPABASE_ANON_KEY") ?? builder.Configuration["Supabase:AnonKey"];

if (!string.IsNullOrWhiteSpace(supabaseUrl) && !string.IsNullOrWhiteSpace(supabaseAnonKey))
{
    builder.Services.AddHttpClient<ISmartOlympicsService, SupabaseSmartOlympicsService>();
}
else
{
    builder.Services.AddSingleton<ISmartOlympicsService, SmartOlympicsService>();
}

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
