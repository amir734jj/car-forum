using System.ComponentModel.DataAnnotations;

namespace Shared.Attributes;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class MaxArrayLengthAttribute(int maximumLength) : ValidationAttribute
{
    public int MaximumLength { get; } = maximumLength;

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is not Array array)
        {
            return ValidationResult.Success;
        }

        if (array.Length <= MaximumLength)
        {
            return ValidationResult.Success;
        }

        return new ValidationResult(
            $"{validationContext.DisplayName} must contain no more than {MaximumLength} items.",
            validationContext.MemberName is { } memberName ? [memberName] : null);
    }
}
