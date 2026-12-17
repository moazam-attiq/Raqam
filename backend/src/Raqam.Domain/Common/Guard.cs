namespace Raqam.Domain.Common;

/// <summary>Small input checks shared by the entities. Trims text before checking it.</summary>
internal static class Guard
{
    public static Guid NotEmpty(Guid value, string fieldName)
    {
        if (value == Guid.Empty)
            throw new DomainException($"{fieldName} is required.");

        return value;
    }

    public static string RequiredText(string? value, int maxLength, string fieldName)
    {
        var trimmed = value?.Trim();

        if (string.IsNullOrEmpty(trimmed))
            throw new DomainException($"{fieldName} is required.");

        if (trimmed.Length > maxLength)
            throw new DomainException($"{fieldName} must be at most {maxLength} characters.");

        return trimmed;
    }

    /// <summary>Returns null for null or whitespace; otherwise the trimmed text.</summary>
    public static string? OptionalText(string? value, int maxLength, string fieldName)
    {
        var trimmed = value?.Trim();

        if (string.IsNullOrEmpty(trimmed))
            return null;

        if (trimmed.Length > maxLength)
            throw new DomainException($"{fieldName} must be at most {maxLength} characters.");

        return trimmed;
    }

    /// <summary>A posted date follows D051's server tolerance for clients ahead of UTC.</summary>
    public static DateOnly PostedDate(DateOnly date, DateTime utcNow, string fieldName)
    {
        if (date == default)
            throw new DomainException($"{fieldName} is required.");
        if (date.DayNumber > DateOnly.FromDateTime(utcNow).DayNumber + 1)
            throw new DomainException($"{fieldName} cannot be in the future.");
        return date;
    }

    public static DateOnly? OptionalDate(DateOnly? date, string fieldName)
    {
        if (date.HasValue && date.Value == default)
            throw new DomainException($"{fieldName} is not valid.");
        return date;
    }
}
