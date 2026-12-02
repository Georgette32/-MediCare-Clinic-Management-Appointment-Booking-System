using System.Globalization;
using MediCare.Web.Models;

namespace MediCare.Tests;

/// <summary>Under the Arabic request culture numbers stay Latin with "." decimals, so model binding and the client scripts keep working.</summary>
public sealed class LanguageCultureTests
{
    private static readonly CultureInfo Arabic = SupportedLanguages.ArabicEgypt;

    [Fact]
    public void Arabic_culture_is_egyptian_arabic_for_dates()
    {
        Assert.Equal("ar-EG", Arabic.Name);
        Assert.False(Arabic.IsReadOnly);
        Assert.NotEqual("January", new DateTime(2026, 1, 5).ToString("MMMM", Arabic));
    }

    [Fact]
    public void Integers_and_decimals_format_with_latin_digits_and_a_dot()
    {
        Assert.Equal("1234", 1234.ToString(Arabic));
        Assert.Equal("1,234.5", 1234.5.ToString("N1", Arabic));
        Assert.Equal("1.5", 1.5.ToString(Arabic));
        Assert.Equal("0123", 123.ToString("D4", Arabic));
        Assert.Equal("12.50", 12.5m.ToString("F2", Arabic));
    }

    [Fact]
    public void Decimals_parse_with_a_dot()
    {
        Assert.Equal(1.5, double.Parse("1.5", Arabic));
        Assert.Equal(12.5m, decimal.Parse("12.5", Arabic));
        Assert.Equal(1234, int.Parse("1234", Arabic));
        Assert.True(double.TryParse("1.5", NumberStyles.Float, Arabic, out var value) && value == 1.5);
    }
}
