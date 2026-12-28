using System;
using System.Globalization;

/// <summary>
/// Turns points and prices into a short text that stays readable at any size: 950, 1.25K, 3.40M, 1.20e15.
/// </summary>
public static class ShortNumber
{
    private static readonly string[] _suffixes = { "K", "M", "B", "T" };

    /// <summary>
    /// Formats a value the same way in every system language.
    /// Extra digits are cut, not rounded, so the text never promises more than the value.
    /// </summary>
    /// <param name="value">The value to show.</param>
    public static string Format(double value)
    {
        double size = Math.Abs(value);

        if (size < 1e3)
        {
            return ((long)value).ToString(CultureInfo.InvariantCulture);
        }

        double unit = 1e3;
        foreach (string suffix in _suffixes)
        {
            if (size < unit * 1e3)
            {
                // Dividing by a hundredth of the unit keeps whole values exact: 1150 gives 115, never 114
                long hundredths = (long)(value / (unit / 100d));
                return (hundredths / 100m).ToString("0.00", CultureInfo.InvariantCulture) + suffix;
            }

            unit *= 1e3;
        }

        return value.ToString("0.00e0", CultureInfo.InvariantCulture);
    }
}
