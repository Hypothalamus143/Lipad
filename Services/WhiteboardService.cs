using Lipad.Models.Database;
using static Supabase.Postgrest.Constants;

namespace Lipad.Services;

public class WhiteboardService
{
    private readonly Supabase.Client _supabase;
    private readonly AuthService _authService;

    public WhiteboardService(Supabase.Client supabase, AuthService authService)
    {
        _supabase = supabase;
        _authService = authService;
    }

    public async Task<(WhiteboardSnapshot? Snapshot, string? Error)> SaveSnapshotAsync(
        Guid flightId,
        string title,
        string pngBase64DataUrl,
        string? canvasJson = null)
    {
        if (_authService.CurrentUserId is not Guid userId)
            return (null, "You must be logged in to save.");

        try
        {
            // Strip "data:image/png;base64," prefix
            var base64 = pngBase64DataUrl.Contains(',')
                ? pngBase64DataUrl.Split(',')[1]
                : pngBase64DataUrl;

            var bytes = Convert.FromBase64String(base64);
            var filePath = $"{flightId}/{Guid.NewGuid()}.png";

            await _supabase.Storage
                .From("whiteboards")
                .Upload(bytes, filePath, new Supabase.Storage.FileOptions
                {
                    ContentType = "image/png",
                    Upsert = true
                });

            var publicUrl = _supabase.Storage
                .From("whiteboards")
                .GetPublicUrl(filePath);

            var snapshot = new WhiteboardSnapshot
            {
                FlightId = flightId,
                SavedByUserId = userId,
                Title = title.Trim(),
                ImageUrl = publicUrl,
                CanvasDataJson = canvasJson,
                CreatedAt = DateTime.UtcNow
            };

            var inserted = await _supabase.From<WhiteboardSnapshot>().Insert(snapshot);
            return (inserted.Models.FirstOrDefault(), null);
        }
        catch (Exception ex)
        {
            return (null, ex.Message);
        }
    }

    public async Task<List<WhiteboardSnapshot>> GetFlightSnapshotsAsync(Guid flightId)
    {
        var response = await _supabase.From<WhiteboardSnapshot>()
            .Where(s => s.FlightId == flightId)
            .Order(s => s.CreatedAt, Ordering.Descending)
            .Get();

        return response.Models;
    }
    public async Task<List<WhiteboardSnapshot>> GetAllMySnapshotsAsync()
    {
        var response = await _supabase.From<WhiteboardSnapshot>()
            .Order(s => s.CreatedAt, Ordering.Descending)
            .Get();

        return response.Models;
    }
}