using Lipad.Models.Constants;
using Lipad.Models.Realtime;

namespace Lipad.Services;

public class FlightRouteCatalog
{
    public IReadOnlyList<FlightRoutePreset> Presets { get; } = new List<FlightRoutePreset>
    {
        new() { SuggestedMinutes = 25,  Label = "Quick Hop",    OriginCode = "MNL", DestinationCode = "CEB", DestinationCity = "Cebu",        DistanceKm = 572,   FlightClass = FlightClasses.Economy },
        new() { SuggestedMinutes = 30,  Label = "Harbor Dash",  OriginCode = "MNL", DestinationCode = "HKG", DestinationCity = "Hong Kong",   DistanceKm = 1130,  FlightClass = FlightClasses.Economy },
        new() { SuggestedMinutes = 45,  Label = "Lion Sprint",  OriginCode = "MNL", DestinationCode = "SIN", DestinationCity = "Singapore",   DistanceKm = 2385,  FlightClass = FlightClasses.Economy },
        new() { SuggestedMinutes = 60,  Label = "Deep Focus",   OriginCode = "MNL", DestinationCode = "NRT", DestinationCity = "Tokyo",       DistanceKm = 3050,  FlightClass = FlightClasses.Business },
        new() { SuggestedMinutes = 90,  Label = "Desert Cruise",OriginCode = "MNL", DestinationCode = "DXB", DestinationCity = "Dubai",       DistanceKm = 6900,  FlightClass = FlightClasses.Business },
        new() { SuggestedMinutes = 120, Label = "Southern Arc", OriginCode = "MNL", DestinationCode = "SYD", DestinationCity = "Sydney",      DistanceKm = 6260,  FlightClass = FlightClasses.FirstClass },
        new() { SuggestedMinutes = 180, Label = "Transpacific", OriginCode = "MNL", DestinationCode = "LAX", DestinationCity = "Los Angeles", DistanceKm = 11750, FlightClass = FlightClasses.FirstClass }
    };

    public FlightRoutePreset ResolveRouteForDuration(int durationMinutes)
    {
        // Pick the closest preset matching the duration
        return Presets
            .OrderBy(p => Math.Abs(p.SuggestedMinutes - durationMinutes))
            .First();
    }

    public string GenerateFlightCode()
    {
        return $"LP-{Random.Shared.Next(1000, 10000)}";
    }

    public string AssignSeatNumber(int currentPassengerCount)
    {
        string[] letters = { "A", "B", "C", "D" };
        int row = (currentPassengerCount / letters.Length) + 1;
        string seatLetter = letters[currentPassengerCount % letters.Length];
        return $"{row}{seatLetter}";
    }
}