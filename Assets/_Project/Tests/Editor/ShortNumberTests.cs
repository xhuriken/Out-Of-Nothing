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
    [TestCase(1.2e15, "1.20e15")]
    [TestCase(double.MaxValue, "1.80e308")]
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
}
