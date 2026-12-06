using System.Globalization;
using Scrutineer.Domain.Usage;

namespace Scrutineer.Web.Features.Items;

/// <summary>The owner-facing line explaining how much each "how hard" choice counts.</summary>
public static class DescribeHowHard
{
    public static string Execute(IntensityScale scale)
        => $"Light outings count {Times(scale.Light)}, typical {Times(scale.Typical)}, heavy {Times(scale.Heavy)}";

    private static string Times(decimal multiplier) => multiplier.ToString("0.##", CultureInfo.InvariantCulture) + "×";
}
