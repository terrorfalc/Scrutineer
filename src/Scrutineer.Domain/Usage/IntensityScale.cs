namespace Scrutineer.Domain.Usage;

public sealed record IntensityScale(decimal Light, decimal Typical, decimal Heavy)
{
    public static IntensityScale Default { get; } = new(0.5m, 1m, 1.5m);

    public decimal MultiplierFor(Intensity intensity) => intensity switch
    {
        Intensity.Light => Light,
        Intensity.Typical => Typical,
        Intensity.Heavy => Heavy,
        _ => throw new ArgumentOutOfRangeException(nameof(intensity), intensity, null),
    };
}
