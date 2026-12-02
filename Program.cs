using Lipad;
using Lipad.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.AspNetCore.Components.Authorization;
using Supabase;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Read Supabase config from wwwroot/appsettings.json
var supabaseUrl = builder.Configuration["Supabase:Url"]
    ?? throw new InvalidOperationException("Supabase:Url is missing in wwwroot/appsettings.json");
var supabaseKey = builder.Configuration["Supabase:Key"]
    ?? throw new InvalidOperationException("Supabase:Key is missing in wwwroot/appsettings.json");

// Register Session Handler & Supabase Client
builder.Services.AddScoped<BrowserSessionHandler>();
builder.Services.AddScoped<Client>(sp =>
{
    var options = new SupabaseOptions
    {
        AutoRefreshToken = true,
        AutoConnectRealtime = true,
        SessionHandler = sp.GetRequiredService<BrowserSessionHandler>()
    };

    return new Client(supabaseUrl, supabaseKey, options);
});
builder.Services.AddAuthorizationCore();
builder.Services.AddScoped<SupabaseAuthStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp =>
    sp.GetRequiredService<SupabaseAuthStateProvider>());

builder.Services.AddScoped<AuthService>();
builder.Services.AddSingleton<FlightRouteCatalog>();
builder.Services.AddScoped<FlightService>();
builder.Services.AddScoped<BoardingPassService>();
builder.Services.AddScoped<FlightRealtimeService>();
builder.Services.AddScoped<WhiteboardService>();
builder.Services.AddScoped<DistractionService>();
builder.Services.AddScoped<AmbientAudioService>();
builder.Services.AddScoped<VoiceService>();
var host = builder.Build();

// Initialize Supabase (restores saved session & connects Realtime WebSocket)
var supabase = host.Services.GetRequiredService<Client>();
try
{
    await supabase.InitializeAsync();
}
catch (Exception ex)
{
    // Prevents total app crash if user opens app temporarily offline
    Console.WriteLine($"Supabase initialization warning: {ex.Message}");
}

await host.RunAsync();