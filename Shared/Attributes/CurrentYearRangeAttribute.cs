using System.ComponentModel.DataAnnotations;

using Shared;

namespace Shared.Attributes;

public sealed class CurrentYearRangeAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        var maximumYear = VehicleYearLimits.Maximum;
        if (value is int year &&
            year >= VehicleYearLimits.Minimum &&
            year <= maximumYear)
        {
            return ValidationResult.Success;
        }

        return new ValidationResult(
            $"{validationContext.DisplayName} must be between {VehicleYearLimits.Minimum} and {maximumYear}.",
            validationContext.MemberName is { } memberName ? [memberName] : null);
    }
}
