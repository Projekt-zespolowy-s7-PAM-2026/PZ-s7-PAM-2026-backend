namespace Airports.Contracts;

public sealed record AirportSearchResponse(
    Guid Id,
    string Name,
    string IataCode,
    string? IcaoCode,
    string City,
    string Country,
    double Latitude,
    double Longitude
);
