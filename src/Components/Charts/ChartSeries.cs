namespace ReportingDashboard.Components.Charts;

// One named set of values drawn on a chart, one value per label.
public record ChartSeries(string Name, List<decimal> Values, string Color);

// Fixed series colors, always assigned in this order.
public static class ChartColors
{
    public const string Blue = "#2a78d6";
    public const string Orange = "#eb6834";
    public const string Aqua = "#1baf7a";
    public const string Yellow = "#eda100";

    public static readonly string[] Ordered = [Blue, Orange, Aqua, Yellow];
}
