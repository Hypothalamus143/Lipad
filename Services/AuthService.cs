using Lipad.Models.Database;
using Lipad.Models.Forms;
using Supabase.Gotrue;
using static Supabase.Gotrue.Constants;

namespace Lipad.Services;

public class AuthService
{
    private readonly Supabase.Client _supabase;
    private readonly SupabaseAuthStateProvider _authStateProvider;

    public AuthService(Supabase.Client supabase, SupabaseAuthStateProvider authStateProvider)
    {
        _supabase = supabase;
        _authStateProvider = authStateProvider;
    }

    public bool IsAuthenticated => _supabase.Auth.CurrentUser != null;

    public Guid? CurrentUserId =>
        Guid.TryParse(_supabase.Auth.CurrentUser?.Id, out var id) ? id : null;

    public async Task<(bool Success, string? Error)> RegisterAsync(UserRegisterModel model)
    {
        try
        {
            var existing = await _supabase.From<Profile>()
                .Where(p => p.Username == model.Username)
                .Get();

            if (existing.Models.Count > 0)
                return (false, "That username is already taken.");

            var signUpOptions = new SignUpOptions
            {
                Data = new Dictionary<string, object>
                {
                    { "username", model.Username }
                }
            };

            var signedUp = await _supabase.Auth.SignUpAsync(
                SignUpType.Email,
                model.Email,
                model.Password,
                signUpOptions);

            if (signedUp?.User == null || !Guid.TryParse(signedUp.User.Id, out var userId))
                return (false, "Registration failed. Please check your details.");

            var profile = new Profile
            {
                Id = userId,
                Username = model.Username,
                DisplayName = model.Username,
                AvatarKey = "pilot_01",
                CreatedAt = DateTime.UtcNow
            };

            await _supabase.From<Profile>().Insert(profile);
            _authStateProvider.NotifyAuthChanged();
            return (true, null);
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    public async Task<(bool Success, string? Error)> LoginAsync(UserLoginModel model)
    {
        try
        {
            var session = await _supabase.Auth.SignIn(model.Email, model.Password);
            if (session?.User == null)
                return (false, "Invalid email or password.");

            _authStateProvider.NotifyAuthChanged();
            return (true, null);
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    public async Task LogoutAsync()
    {
        await _supabase.Auth.SignOut();
        _authStateProvider.NotifyAuthChanged();
    }

    public async Task<Profile?> GetCurrentProfileAsync()
    {
        if (CurrentUserId is not Guid userId) return null;

        return await _supabase.From<Profile>()
            .Where(p => p.Id == userId)
            .Single();
    }

    public async Task<bool> UpdateProfileAsync(ProfileEditModel model)
    {
        if (CurrentUserId is not Guid userId) return false;

        await _supabase.From<Profile>()
            .Where(p => p.Id == userId)
            .Set(p => p.DisplayName, model.DisplayName.Trim())
            .Set(p => p.AvatarKey, model.SelectedAvatarKey)
            .Update();

        return true;
    }
}