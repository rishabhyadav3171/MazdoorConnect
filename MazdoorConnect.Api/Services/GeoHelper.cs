namespace MazdoorConnect.Api.Services;

public static class GeoHelper
{
    private const double EarthRadiusKm = 6371.0;

    // Do jagah ke beech seedhi doori (kilometre me)
    public static double DistanceKm(double lat1, double lon1, double lat2, double lon2)
    {
        var dLat = ToRadians(lat2 - lat1);
        var dLon = ToRadians(lon2 - lon1);

        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
              + Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2))
              * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

        return 2 * EarthRadiusKm * Math.Asin(Math.Sqrt(a));
    }

    // Ek chhota "dabba" jiske bahar ka kuch bhi radius me nahi aa sakta.
    // Isse database se sirf kaam ki rows aati hain.
    public static (double MinLat, double MaxLat, double MinLon, double MaxLon) BoundingBox(
        double lat, double lon, double radiusKm)
    {
        var latDelta = radiusKm / 111.0;
        var lonDelta = radiusKm / (111.0 * Math.Cos(ToRadians(lat)));
        return (lat - latDelta, lat + latDelta, lon - lonDelta, lon + lonDelta);
    }

    private static double ToRadians(double degrees) => degrees * Math.PI / 180.0;
}