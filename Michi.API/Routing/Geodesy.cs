namespace Michi.API.Routing;

public readonly record struct GeoPoint(double Longitude, double Latitude);

public static class Geodesy
{
    private const double A = 6_378_137.0;
    private const double F = 1.0 / 298.257223563;
    private const double B = (1.0 - F) * A;
    private const double Epsilon = 1e-12;

    public static double DistanceKm(GeoPoint start, GeoPoint end) =>
        Inverse(start, end).DistanceMeters / 1000.0;

    public static IReadOnlyList<GeoPoint> Interpolate(
        GeoPoint start,
        GeoPoint end,
        int pointsCount = 60)
    {
        if (pointsCount < 1)
            throw new ArgumentOutOfRangeException(nameof(pointsCount));

        var inverse = Inverse(start, end);

        if (inverse.DistanceMeters < 1e-6)
            return Enumerable.Repeat(start, pointsCount + 1).ToArray();

        var points = new GeoPoint[pointsCount + 1];

        for (var i = 0; i <= pointsCount; i++)
        {
            var fraction = (double)i / pointsCount;
            points[i] = i == 0
                ? start
                : i == pointsCount
                    ? end
                    : Direct(start, inverse.InitialBearing, inverse.DistanceMeters * fraction);
        }

        return points;
    }

    private readonly record struct InverseResult(
        double DistanceMeters,
        double InitialBearing);

    private static InverseResult Inverse(GeoPoint start, GeoPoint end)
    {
        var phi1 = ToRadians(start.Latitude);
        var phi2 = ToRadians(end.Latitude);
        var longitudeDifference = ToRadians(end.Longitude - start.Longitude);

        var u1 = Math.Atan((1.0 - F) * Math.Tan(phi1));
        var u2 = Math.Atan((1.0 - F) * Math.Tan(phi2));
        var sinU1 = Math.Sin(u1);
        var cosU1 = Math.Cos(u1);
        var sinU2 = Math.Sin(u2);
        var cosU2 = Math.Cos(u2);

        var lambda = longitudeDifference;
        var sinSigma = 0.0;
        var cosSigma = 0.0;
        var sigma = 0.0;
        var sinAlpha = 0.0;
        var cosSqAlpha = 0.0;
        var cos2SigmaM = 0.0;
        var converged = false;

        for (var iteration = 0; iteration < 200; iteration++)
        {
            var sinLambda = Math.Sin(lambda);
            var cosLambda = Math.Cos(lambda);
            var first = cosU2 * sinLambda;
            var second = cosU1 * sinU2 - sinU1 * cosU2 * cosLambda;

            sinSigma = Math.Sqrt(first * first + second * second);

            if (sinSigma == 0.0)
                return new InverseResult(0.0, 0.0);

            cosSigma = sinU1 * sinU2 + cosU1 * cosU2 * cosLambda;
            sigma = Math.Atan2(sinSigma, cosSigma);
            sinAlpha = cosU1 * cosU2 * sinLambda / sinSigma;
            cosSqAlpha = 1.0 - sinAlpha * sinAlpha;

            cos2SigmaM = cosSqAlpha < 1e-15
                ? 0.0
                : cosSigma - 2.0 * sinU1 * sinU2 / cosSqAlpha;

            var c = F / 16.0 * cosSqAlpha *
                    (4.0 + F * (4.0 - 3.0 * cosSqAlpha));

            var previousLambda = lambda;

            lambda = longitudeDifference + (1.0 - c) * F * sinAlpha *
                (sigma + c * sinSigma *
                    (cos2SigmaM + c * cosSigma *
                        (-1.0 + 2.0 * cos2SigmaM * cos2SigmaM)));

            if (Math.Abs(lambda - previousLambda) < Epsilon)
            {
                converged = true;
                break;
            }
        }

        if (!converged)
            return SphericalInverse(start, end);

        var uSq = cosSqAlpha * (A * A - B * B) / (B * B);
        var coefficientA = 1.0 + uSq / 16384.0 *
            (4096.0 + uSq * (-768.0 + uSq * (320.0 - 175.0 * uSq)));

        var coefficientB = uSq / 1024.0 *
            (256.0 + uSq * (-128.0 + uSq * (74.0 - 47.0 * uSq)));

        var deltaSigma = coefficientB * sinSigma *
            (cos2SigmaM + coefficientB / 4.0 *
                (cosSigma * (-1.0 + 2.0 * cos2SigmaM * cos2SigmaM) -
                 coefficientB / 6.0 * cos2SigmaM *
                 (-3.0 + 4.0 * sinSigma * sinSigma) *
                 (-3.0 + 4.0 * cos2SigmaM * cos2SigmaM)));

        var bearing = Math.Atan2(
            cosU2 * Math.Sin(lambda),
            cosU1 * sinU2 - sinU1 * cosU2 * Math.Cos(lambda));

        return new InverseResult(
            B * coefficientA * (sigma - deltaSigma),
            bearing);
    }

    private static InverseResult SphericalInverse(GeoPoint start, GeoPoint end)
    {
        const double meanEarthRadius = 6_371_008.8;

        var phi1 = ToRadians(start.Latitude);
        var phi2 = ToRadians(end.Latitude);
        var deltaLambda = ToRadians(end.Longitude - start.Longitude);
        var deltaPhi = phi2 - phi1;

        var h = Math.Pow(Math.Sin(deltaPhi / 2.0), 2) +
                Math.Cos(phi1) * Math.Cos(phi2) *
                Math.Pow(Math.Sin(deltaLambda / 2.0), 2);

        var centralAngle = 2.0 * Math.Atan2(
            Math.Sqrt(Math.Clamp(h, 0.0, 1.0)),
            Math.Sqrt(Math.Max(1.0 - h, 0.0)));

        var bearing = Math.Atan2(
            Math.Sin(deltaLambda) * Math.Cos(phi2),
            Math.Cos(phi1) * Math.Sin(phi2) -
            Math.Sin(phi1) * Math.Cos(phi2) * Math.Cos(deltaLambda));

        return new InverseResult(meanEarthRadius * centralAngle, bearing);
    }

    private static GeoPoint Direct(
        GeoPoint start,
        double bearing,
        double distanceMeters)
    {
        var phi1 = ToRadians(start.Latitude);
        var lambda1 = ToRadians(start.Longitude);

        var tanU1 = (1.0 - F) * Math.Tan(phi1);
        var cosU1 = 1.0 / Math.Sqrt(1.0 + tanU1 * tanU1);
        var sinU1 = tanU1 * cosU1;
        var sinAlpha1 = Math.Sin(bearing);
        var cosAlpha1 = Math.Cos(bearing);
        var sigma1 = Math.Atan2(tanU1, cosAlpha1);
        var sinAlpha = cosU1 * sinAlpha1;
        var cosSqAlpha = 1.0 - sinAlpha * sinAlpha;

        var uSq = cosSqAlpha * (A * A - B * B) / (B * B);
        var coefficientA = 1.0 + uSq / 16384.0 *
            (4096.0 + uSq * (-768.0 + uSq * (320.0 - 175.0 * uSq)));

        var coefficientB = uSq / 1024.0 *
            (256.0 + uSq * (-128.0 + uSq * (74.0 - 47.0 * uSq)));

        var sigma = distanceMeters / (B * coefficientA);
        double cos2SigmaM;
        double sinSigma;
        double cosSigma;

        for (var iteration = 0; iteration < 100; iteration++)
        {
            cos2SigmaM = Math.Cos(2.0 * sigma1 + sigma);
            sinSigma = Math.Sin(sigma);
            cosSigma = Math.Cos(sigma);

            var deltaSigma = coefficientB * sinSigma *
                (cos2SigmaM + coefficientB / 4.0 *
                    (cosSigma * (-1.0 + 2.0 * cos2SigmaM * cos2SigmaM) -
                     coefficientB / 6.0 * cos2SigmaM *
                     (-3.0 + 4.0 * sinSigma * sinSigma) *
                     (-3.0 + 4.0 * cos2SigmaM * cos2SigmaM)));

            var nextSigma = distanceMeters / (B * coefficientA) + deltaSigma;

            if (Math.Abs(nextSigma - sigma) < Epsilon)
            {
                sigma = nextSigma;
                break;
            }

            sigma = nextSigma;
        }

        cos2SigmaM = Math.Cos(2.0 * sigma1 + sigma);
        sinSigma = Math.Sin(sigma);
        cosSigma = Math.Cos(sigma);

        var tmp = sinU1 * sinSigma - cosU1 * cosSigma * cosAlpha1;

        var phi2 = Math.Atan2(
            sinU1 * cosSigma + cosU1 * sinSigma * cosAlpha1,
            (1.0 - F) *
            Math.Sqrt(sinAlpha * sinAlpha + tmp * tmp));

        var lambda = Math.Atan2(
            sinSigma * sinAlpha1,
            cosU1 * cosSigma - sinU1 * sinSigma * cosAlpha1);

        var c = F / 16.0 * cosSqAlpha *
                (4.0 + F * (4.0 - 3.0 * cosSqAlpha));

        var l = lambda - (1.0 - c) * F * sinAlpha *
            (sigma + c * sinSigma *
                (cos2SigmaM + c * cosSigma *
                    (-1.0 + 2.0 * cos2SigmaM * cos2SigmaM)));

        return new GeoPoint(
            ToDegrees(lambda1 + l),
            ToDegrees(phi2));
    }

    private static double ToRadians(double degrees) =>
        degrees * Math.PI / 180.0;

    private static double ToDegrees(double radians) =>
        radians * 180.0 / Math.PI;
}