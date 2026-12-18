using System.Globalization;

namespace _4_Semester_Web_Shop.Extensions;

public static class PriceExtensions
{
    // Change this one line if the shop uses another currency/format.
    private static readonly CultureInfo PriceCulture = CultureInfo.GetCultureInfo("da-DK");

    public static string ToPrice(this decimal value) => value.ToString("C", PriceCulture);
}
