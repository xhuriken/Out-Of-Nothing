using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using NUnit.Framework;

/// <summary>
/// Checks the short text used for the points and the shop prices.
/// </summary>
public class ShortNumberTests
{
    /// <summary>
    /// The text stays short, never rounds up, and never uses the comma of a French system.
    /// </summary>
    [TestCase(0d, "0")]
    [TestCase(-0.4d, "0")]
    [TestCase(999d, "999")]
    [TestCase(999.6d, "999")]
    [TestCase(1000d, "1.00K")]
    [TestCase(1150d, "1.15K")]
    [TestCase(1259d, "1.25K")]
    [TestCase(999999d, "999.99K")]
    [TestCase(1000000d, "1.00M")]
    [TestCase(3400000d, "3.40M")]
    [TestCase(1200000000d, "1.20B")]
    [TestCase(999999999999999d, "999.99T")]
    [TestCase(1e15, "1.00Qa")]
    [TestCase(1.2e18, "1.20Qi")]
    [TestCase(1e33, "1.00Dc")]
    [TestCase(7e36, "7.00UDc")]
    [TestCase(1e63, "1.00Vg")]
    [TestCase(-2.5e66, "-2.50UVg")]
    [TestCase(1e303, "1.00Ce")]
    [TestCase(double.MaxValue, "179.76UCe")]
    [TestCase(double.PositiveInfinity, "Infinity")]
    [TestCase(-5d, "-5")]
    [TestCase(-1250d, "-1.25K")]
    public void Format_GivesAShortText(double value, string expected)
    {
        CultureInfo previous = Thread.CurrentThread.CurrentCulture;
        Thread.CurrentThread.CurrentCulture = new CultureInfo("fr-FR");
        try
        {
            Assert.AreEqual(expected, ShortNumber.Format(value));
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = previous;
        }
    }

    /// <summary>
    /// Every power of 1000 a double can hold starts a new unit, and no two units share a suffix.
    /// </summary>
    [Test]
    public void Format_GivesEachUnitItsOwnSuffix()
    {
        HashSet<string> texts = new HashSet<string>();
        for (int exponent = 3; exponent <= 306; exponent += 3)
        {
            double value = double.Parse($"1e{exponent}", CultureInfo.InvariantCulture);
            string text = ShortNumber.Format(value);

            StringAssert.StartsWith("1.00", text, $"1e{exponent}");
            Assert.IsTrue(texts.Add(text), $"1e{exponent} has the suffix of another unit: {text}");
        }
    }
}
