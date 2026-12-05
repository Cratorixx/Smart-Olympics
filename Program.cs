using SmartOlympics.Components;
using SmartOlympics.Services;

var builder = WebApplication.CreateBuilder(args);

// Add Razor Components with Interactive Server render mode
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Register Smart Olympics services (Singleton for shared live demo state across navigation)
builder.Services.AddSingleton<IAiJudgeService, OverkillAiJudgeService>();
builder.Services.AddSingleton<ISmartOlympicsService, SmartOlympicsService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
