namespace Lipad.Models.Realtime;

public class FlightRoutePreset
{
    public int SuggestedMinutes { get; set; }
    public string Label { get; set; } = string.Empty;
    public string OriginCode { get; set; } = "MNL";
    public string DestinationCode { get; set; } = string.Empty;
    public string DestinationCity { get; set; } = string.Empty;
    public int DistanceKm { get; set; }
    public string FlightClass { get; set; } = string.Empty;
}