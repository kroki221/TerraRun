internal static class Statistics
{
    public static double Average(double[] values)
    {
        return values.Length == 0 ? 0 : values.Average();
    }

    public static double Percentile(double[] sortedValues, double percentile)
    {
        if (sortedValues.Length == 0)
            return 0;

        var index = (int)Math.Ceiling(percentile / 100d * sortedValues.Length) - 1;
        return sortedValues[Math.Clamp(index, 0, sortedValues.Length - 1)];
    }
}
