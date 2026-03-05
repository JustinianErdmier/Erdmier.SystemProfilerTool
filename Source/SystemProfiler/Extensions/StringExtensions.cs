namespace Erdmier.SystemProfiler.Extensions;

/// <summary>Provides extension methods for string manipulation.</summary>
public static class StringExtensions
{
    /// <summary>Truncates the specified string to the given maximum length and appends an ellipsis (“…”) if truncation occurs.</summary>
    /// <param name="value">The string to be truncated.</param>
    /// <param name="maxLength">The maximum allowed length of the string, including the ellipsis if added.</param>
    /// <returns>The truncated string if its length exceeds <paramref name="maxLength" />, otherwise the original string.</returns>
    public static string Truncate(this string value, int maxLength)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value;
        }

        return value.Length <= maxLength ? value : value[..(maxLength - 1)] + "…";
    }
}
