using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Supabase.Gotrue;

namespace Lipad.Services;

public class SupabaseAuthStateProvider : AuthenticationStateProvider
{
    private readonly Supabase.Client _supabase;

    public SupabaseAuthStateProvider(Supabase.Client supabase)
    {
        _supabase = supabase;
        _supabase.Auth.AddStateChangedListener((_, _) => NotifyAuthChanged());
    }

    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var user = _supabase.Auth.CurrentUser;
        if (user == null || string.IsNullOrEmpty(user.Id))
        {
            return Task.FromResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity())));
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Email, user.Email ?? string.Empty),
            new(ClaimTypes.Name, user.UserMetadata?.TryGetValue("username", out var uname) == true
                ? uname?.ToString() ?? user.Email ?? "Passenger"
                : user.Email ?? "Passenger")
        };

        var identity = new ClaimsIdentity(claims, "SupabaseAuth");
        return Task.FromResult(new AuthenticationState(new ClaimsPrincipal(identity)));
    }

    public void NotifyAuthChanged()
    {
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }
}