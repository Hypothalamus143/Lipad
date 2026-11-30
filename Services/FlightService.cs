using Lipad.Models.Constants;
using Lipad.Models.Database;
using Lipad.Models.Forms;
using static Supabase.Postgrest.Constants;

namespace Lipad.Services;

public class FlightService
{
    private readonly Supabase.Client _supabase;
    private readonly AuthService _authService;
    private readonly FlightRouteCatalog _routeCatalog;

    public FlightService(Supabase.Client supabase, AuthService authService, FlightRouteCatalog routeCatalog)
    {
        _supabase = supabase;
        _authService = authService;
        _routeCatalog = routeCatalog;
    }

    public async Task<(Flight? Flight, string? Error)> CreateFlightAsync(CreateFlightModel model)
    {
        if (_authService.CurrentUserId is not Guid userId)
            return (null, "You must be logged in to book a flight.");

        var route = _routeCatalog.ResolveRouteForDuration(model.DurationMinutes);

        var newFlight = new Flight
        {
            FlightCode = _routeCatalog.GenerateFlightCode(),
            HostUserId = userId,
            Topic = model.Topic.Trim(),
            OriginCode = route.OriginCode,
            DestinationCode = route.DestinationCode,
            DestinationCity = route.DestinationCity,
            DistanceKm = route.DistanceKm,
            FlightClass = route.FlightClass,
            PlannedDurationMinutes = model.DurationMinutes,
            TotalDelaySeconds = 0,
            MaxPassengers = model.MaxPassengers,
            Status = FlightStatuses.Boarding,
            StrictModeEnabled = model.StrictModeEnabled,
            TurbulenceShakeEnabled = model.TurbulenceShakeEnabled,
            CreatedAt = DateTime.UtcNow
        };

        var inserted = await _supabase.From<Flight>().Insert(newFlight);
        var created = inserted.Models.FirstOrDefault();
        if (created == null)
            return (null, "Could not create flight.");

        // Host automatically boards in Seat 1A
        await BoardFlightInternalAsync(created.Id, userId, "1A");
        return (created, null);
    }

    public async Task<(Flight? Flight, string? Error)> JoinFlightAsync(string rawCode)
    {
        if (_authService.CurrentUserId is not Guid userId)
            return (null, "You must be logged in to join a flight.");

        var code = rawCode.Trim().ToUpperInvariant();
        var flight = await _supabase.From<Flight>()
            .Where(f => f.FlightCode == code)
            .Single();

        if (flight == null)
            return (null, $"No flight found with code {code}.");

        if (flight.Status is FlightStatuses.Landed or FlightStatuses.Cancelled)
            return (null, "This flight has already ended.");

        var passengers = await GetPassengersAsync(flight.Id);
        var existing = passengers.FirstOrDefault(p => p.UserId == userId);

        if (existing != null)
        {
            if (existing.Status == PassengerStatuses.BailedOut)
                return (null, "You abandoned this flight mid-air and forfeited your seat.");

            // Already boarded: allow reconnecting on refresh during Boarding or InFlight
            return (flight, null);
        }

        // New passengers cannot board after takeoff
        if (flight.Status != FlightStatuses.Boarding)
            return (null, "Cabin doors are closed—this flight has already departed.");

        if (passengers.Count >= flight.MaxPassengers)
            return (null, "This flight is already full.");

        var seat = _routeCatalog.AssignSeatNumber(passengers.Count);
        await BoardFlightInternalAsync(flight.Id, userId, seat);

        return (flight, null);
    }

    public async Task<(bool BailedOut, DateTime? NewArrivalUtc, int NewTotalDelay)> LeaveOrBailOutAsync(Flight flight)
    {
        if (_authService.CurrentUserId is not Guid userId)
            return (false, flight.ExpectedArrivalAt?.ToUniversalTime(), flight.TotalDelaySeconds);

        if (flight.Status == FlightStatuses.Boarding)
        {
            await _supabase.From<FlightPassenger>()
                .Where(p => p.FlightId == flight.Id && p.UserId == userId)
                .Delete();

            if (flight.HostUserId == userId)
            {
                await _supabase.From<Flight>()
                    .Where(f => f.Id == flight.Id)
                    .Set(f => f.Status, FlightStatuses.Cancelled)
                    .Update();
            }

            return (false, null, flight.TotalDelaySeconds);
        }

        if (flight.Status == FlightStatuses.InFlight)
        {
            await _supabase.From<FlightPassenger>()
                .Where(p => p.FlightId == flight.Id && p.UserId == userId)
                .Set(p => p.Status, PassengerStatuses.BailedOut)
                .Update();

            // Check if any non-BailedOut passengers remain onboard
            var remaining = await _supabase.From<FlightPassenger>()
                .Where(p => p.FlightId == flight.Id && p.Status != PassengerStatuses.BailedOut)
                .Get();

            if (remaining.Models.Count == 0)
            {
                // Last passenger left: close out the flight cleanly
                await _supabase.From<Flight>()
                    .Where(f => f.Id == flight.Id)
                    .Set(f => f.Status, FlightStatuses.Cancelled)
                    .Update();

                return (false, null, flight.TotalDelaySeconds);
            }

            var (newArrival, newDelay) = await ApplyGroupDelayAsync(flight);
            return (true, newArrival, newDelay);
        }

        return (false, flight.ExpectedArrivalAt?.ToUniversalTime(), flight.TotalDelaySeconds);
    }

    public async Task<Flight?> GetFlightByCodeAsync(string code)
    {
        return await _supabase.From<Flight>()
            .Where(f => f.FlightCode == code.Trim().ToUpperInvariant())
            .Single();
    }

    public async Task<List<FlightPassenger>> GetPassengersAsync(Guid flightId)
    {
        var response = await _supabase.From<FlightPassenger>()
            .Where(p => p.FlightId == flightId)
            .Order(p => p.JoinedAt, Ordering.Ascending)
            .Get();

        return response.Models;
    }

    public async Task<bool> StartTakeoffAsync(Flight flight)
    {
        if (_authService.CurrentUserId != flight.HostUserId) return false;
        if (flight.Status != FlightStatuses.Boarding) return false;

        var departure = DateTime.UtcNow;
        var arrival = departure.AddMinutes(flight.PlannedDurationMinutes);

        await _supabase.From<Flight>()
            .Where(f => f.Id == flight.Id)
            .Set(f => f.Status, FlightStatuses.InFlight)
            .Set(f => f.ActualDepartureAt!, departure)
            .Set(f => f.ExpectedArrivalAt!, arrival)
            .Update();

        await SendSystemMessageAsync(flight.Id, "Cabin doors closed. We have liftoff! Stay focused.");
        return true;
    }

    // Group-wide +30s delay (normalizes timestamps to UTC)
    public async Task<(DateTime? NewArrivalUtc, int NewTotalDelaySeconds)> ApplyGroupDelayAsync(Flight currentFlight)
    {
        if (_authService.CurrentUserId is not Guid userId)
            return (currentFlight.ExpectedArrivalAt?.ToUniversalTime(), currentFlight.TotalDelaySeconds);

        var newDelay = currentFlight.TotalDelaySeconds + 30;
        var baseArrivalUtc = currentFlight.ExpectedArrivalAt?.ToUniversalTime() ?? DateTime.UtcNow;
        var newArrival = baseArrivalUtc.AddSeconds(30);

        await _supabase.From<Flight>()
            .Where(f => f.Id == currentFlight.Id)
            .Set(f => f.TotalDelaySeconds, newDelay)
            .Set(f => f.ExpectedArrivalAt!, newArrival)
            .Update();

        var passenger = await _supabase.From<FlightPassenger>()
            .Where(p => p.FlightId == currentFlight.Id && p.UserId == userId)
            .Single();

        if (passenger != null)
        {
            await _supabase.From<FlightPassenger>()
                .Where(p => p.Id == passenger.Id)
                .Set(p => p.DistractionCount, passenger.DistractionCount + 1)
                .Update();
        }

        return (newArrival, newDelay);
    }

    public async Task LandFlightAsync(Flight flight)
    {
        if (flight.Status != FlightStatuses.InFlight) return;

        await _supabase.From<Flight>()
            .Where(f => f.Id == flight.Id)
            .Set(f => f.Status, FlightStatuses.Landed)
            .Update();

        if (_authService.CurrentUserId is Guid userId)
        {
            await _supabase.From<FlightPassenger>()
                .Where(p => p.FlightId == flight.Id
                         && p.UserId == userId
                         && p.Status != PassengerStatuses.BailedOut)
                .Set(p => p.Status, PassengerStatuses.Landed)
                .Set(p => p.LandedAt!, DateTime.UtcNow)
                .Update();
        }
    }

    public async Task<List<FlightMessage>> GetMessagesAsync(Guid flightId)
    {
        var response = await _supabase.From<FlightMessage>()
            .Where(m => m.FlightId == flightId)
            .Order(m => m.CreatedAt, Ordering.Ascending)
            .Get();

        return response.Models;
    }

    public async Task<(bool Success, string? Error)> SendMessageAsync(Guid flightId, string text)
    {
        if (_authService.CurrentUserId is not Guid userId)
            return (false, "Not logged in.");

        try
        {
            var msg = new FlightMessage
            {
                FlightId = flightId,
                UserId = userId,
                Content = text.Trim(),
                MessageType = MessageTypes.UserChat,
                CreatedAt = DateTime.UtcNow
            };

            await _supabase.From<FlightMessage>().Insert(msg);
            return (true, null);
        }
        catch
        {
            return (false, "Chat is locked during Strict Focus Mode.");
        }
    }

    public async Task SendSystemMessageAsync(Guid flightId, string text)
    {
        if (_authService.CurrentUserId is not Guid userId) return;

        var msg = new FlightMessage
        {
            FlightId = flightId,
            UserId = userId,
            Content = text,
            MessageType = MessageTypes.SystemAlert,
            CreatedAt = DateTime.UtcNow
        };

        await _supabase.From<FlightMessage>().Insert(msg);
    }

    private async Task BoardFlightInternalAsync(Guid flightId, Guid userId, string seatNumber)
    {
        var passenger = new FlightPassenger
        {
            FlightId = flightId,
            UserId = userId,
            SeatNumber = seatNumber,
            Status = PassengerStatuses.Boarded,
            JoinedAt = DateTime.UtcNow
        };

        await _supabase.From<FlightPassenger>().Insert(passenger);
    }
}