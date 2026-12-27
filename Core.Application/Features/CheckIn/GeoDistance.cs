namespace Core.Application.Features.CheckIn;

/// <summary>Distance between two points on the earth, for the check-in radius.</summary>
public static class GeoDistance
{
    private const double EarthRadiusMeters = 6_371_000;

    /// <summary>Great-circle (haversine) distance in whole metres, rounded to the nearest metre.</summary>
    public static int Meters(double latitudeA, double longitudeA, double latitudeB, double longitudeB)
    {
        var dLat = ToRadians(latitudeB - latitudeA);
        var dLon = ToRadians(longitudeB - longitudeA);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
                + Math.Cos(ToRadians(latitudeA)) * Math.Cos(ToRadians(latitudeB)) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return (int)Math.Round(EarthRadiusMeters * c);
    }

    private static double ToRadians(double degrees) => degrees * Math.PI / 180;
}
