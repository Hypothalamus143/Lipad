using Lipad.Models.Constants;
using Lipad.Models.Database;
using static Supabase.Postgrest.Constants;

namespace Lipad.Services;

public class BoardingPassService
{
    private readonly Supabase.Client _supabase;
    private readonly AuthService _authService;

    public BoardingPassService(Supabase.Client supabase, AuthService authService)
    {
        _supabase = supabase;
        _authService = authService;
    }

    public async Task<BoardingPass?> IssuePassIfNotExistsAsync(Flight flight)
    {
        if (_authService.CurrentUserId is not Guid userId) return null;

        var existing = await _supabase.From<BoardingPass>()
            .Where(bp => bp.FlightId == flight.Id && bp.UserId == userId)
            .Single();

        if (existing != null) return existing;

        // Ensure passenger didn't bail out mid-flight
        var passenger = await _supabase.From<FlightPassenger>()
            .Where(p => p.FlightId == flight.Id && p.UserId == userId)
            .Single();

        if (passenger == null || passenger.Status == PassengerStatuses.BailedOut)
            return null;

        // Shared group fate: if the flight had any +30s delays, everyone gets TurbulentLanding
        var grade = flight.TotalDelaySeconds > 0
            ? LandingGrades.Turbulent
            : LandingGrades.Smooth;

        var pass = new BoardingPass
        {
            FlightId = flight.Id,
            UserId = userId,
            PassNumber = $"BP-{flight.FlightCode}-{Random.Shared.Next(100, 999)}",
            Topic = flight.Topic,
            OriginCode = flight.OriginCode,
            DestinationCode = flight.DestinationCode,
            FlightClass = flight.FlightClass,
            PlannedDurationMinutes = flight.PlannedDurationMinutes,
            GroupDelaySeconds = flight.TotalDelaySeconds,
            LandingGrade = grade,
            IssuedAt = DateTime.UtcNow
        };

        var inserted = await _supabase.From<BoardingPass>().Insert(pass);

        // Update user's lifetime stats
        var profile = await _authService.GetCurrentProfileAsync();
        if (profile != null)
        {
            await _supabase.From<Profile>()
                .Where(p => p.Id == userId)
                .Set(p => p.TotalFlightMinutes, profile.TotalFlightMinutes + flight.PlannedDurationMinutes)
                .Set(p => p.CompletedFlightsCount, profile.CompletedFlightsCount + 1)
                .Update();
        }

        return inserted.Models.FirstOrDefault();
    }

    public async Task<List<BoardingPass>> GetMyBoardingPassesAsync()
    {
        if (_authService.CurrentUserId is not Guid userId) return new();

        var response = await _supabase.From<BoardingPass>()
            .Where(bp => bp.UserId == userId)
            .Order(bp => bp.IssuedAt, Ordering.Descending)
            .Get();

        return response.Models;
    }
}