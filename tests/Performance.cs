internal static class Performance
{
    public static double P95(IEnumerable<double> samples)
    {
        var sorted = samples.Order().ToArray();
        return sorted[(int)Math.Ceiling(0.95 * sorted.Length) - 1];
    }
    public static bool Meets(IEnumerable<double> samples, double budget)
    {
        var values = samples.ToArray();
        return values.Length >= 20 && values.All(v => double.IsFinite(v) && v >= 0) && P95(values) <= budget;
    }
}
