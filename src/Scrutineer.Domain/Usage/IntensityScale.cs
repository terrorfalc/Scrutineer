namespace Scrutineer.Domain.Usage;

public sealed record IntensityScale(decimal Light, decimal Typical, decimal Heavy)
{
    public decimal Light { get; init; } = Guard.Positive(Light);
    public decimal Typical { get; init; } = Guard.Positive(Typical);
    public decimal Heavy { get; init; } = Guard.Positive(Heavy);

    public static IntensityScale Default { get; } = new(0.5m, 1m, 1.5m);

    public decimal MultiplierFor(Intensity intensity) => intensity switch
    {
        Intensity.Light => Light,
        Intensity.Typical => Typical,
        Intensity.Heavy => Heavy,
        _ => throw new ArgumentOutOfRangeException(nameof(intensity), intensity, null),
    };
}
