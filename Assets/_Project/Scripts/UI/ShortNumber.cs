using System;
using System.Globalization;

/// <summary>
/// The one place that turns points and prices into a short text: 950, 1.25K, 3.40M, 1.20Qa, 7.00UDc...
/// Every value a double can hold has its suffix, up to 179.76UCe (1.8e308).
/// </summary>
public static class ShortNumber
{
    // Units 1 to 10: 1e3 to 1e30. The next ones are built from a rank and a group of ten: Dc (1e33), UDc (1e36), DDc (1e39)
    private static readonly string[] _firstSuffixes = { "K", "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No" };
    private static readonly string[] _ranks = { "", "U", "D", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No" };
    private static readonly string[] _tens = { "", "Dc", "Vg", "Tg", "Qag", "Qig", "Sxg", "Spg", "Ocg", "Nog", "Ce" };

    /// <summary>
    /// Formats a value the same way in every system language.
    /// Extra digits are cut, not rounded, so the text never promises more than the value.
    /// </summary>
    /// <param name="value">The value to show.</param>
    public static string Format(double value)
    {
        if (!double.IsFinite(value))
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        double size = Math.Abs(value);
        if (size < 1e3)
        {
            return ((long)value).ToString(CultureInfo.InvariantCulture);
        }

        // The logarithm can miss by one near a limit, so start one unit lower and go up.
        // The decimal keeps 15 digits, which drops the noise of the division: 1e33 gives 1.00Dc, never 999.99No.
        int unit = (int)(Math.Log10(size) / 3d) - 1;
        decimal shown = (decimal)(value / Math.Pow(1e3, unit));
        while (Math.Abs(shown) >= 1000m)
        {
            shown /= 1000m;
            unit++;
        }

        decimal cut = Math.Truncate(shown * 100m) / 100m;
        return cut.ToString("0.00", CultureInfo.InvariantCulture) + GetSuffix(unit);
    }

    /// <summary>
    /// Returns the suffix of a power of 1000: 1 gives K, 2 gives M, 12 gives UDc.
    /// </summary>
    private static string GetSuffix(int unit)
    {
        if (unit <= _firstSuffixes.Length)
        {
            return _firstSuffixes[unit - 1];
        }

        // The million is the first "-illion", so its number is one less than the unit
        int illion = unit - 1;
        return _ranks[illion % 10] + _tens[illion / 10];
    }
}
