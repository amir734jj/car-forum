namespace Shared;

public static class VehicleYearLimits
{
    public const int Minimum = 1900;

    public static int Maximum => DateTime.UtcNow.Year;
}
