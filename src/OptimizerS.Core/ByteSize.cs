using System.Globalization;

namespace OptimizerS.Core;

public static class ByteSize
{
    private static readonly string[] Units = ["B", "KB", "MB", "GB", "TB", "PB", "EB"];
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public static string Format(long? value)
    {
        if (value is null or < 0) return "Bilinmiyor";
        decimal amount = value.Value;
        int index = 0;
        // Promote values that would otherwise round to "1000,0" in the smaller unit.
        while (amount >= 999.95m && index < Units.Length - 1)
        {
            amount /= 1000m;
            index++;
        }
        return amount.ToString(index == 0 ? "0" : "0.0", Turkish) + " " + Units[index];
    }
}
