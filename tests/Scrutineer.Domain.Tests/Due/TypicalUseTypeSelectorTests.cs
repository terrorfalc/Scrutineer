using Scrutineer.Domain.Due;
using Scrutineer.Domain.Usage;

namespace Scrutineer.Domain.Tests.Due;

public class TypicalUseTypeSelectorTests
{
    private readonly TypicalUseTypeSelector _sut = new();
    private static readonly DateOnly Today = TestData.D(2027, 6, 1);
    private static Use U(int y, int m, int type) => new(TestData.D(y, m, 1), type, Intensity.Typical);

    [Test] public void Defaults_to_track_day() => Assert.That(_sut.Select(Array.Empty<Use>(), Today), Is.EqualTo(UseTypeIds.TrackDay));

    [Test] public void Picks_the_most_logged_type_in_the_last_12_months()
        => Assert.That(_sut.Select(new[] { U(2027, 2, 2), U(2027, 3, 2), U(2027, 4, 1) }, Today), Is.EqualTo(TestUseTypes.Sprint));

    [Test] public void Ignores_uses_older_than_12_months()
        => Assert.That(_sut.Select(new[] { U(2026, 5, 2), U(2026, 5, 2), U(2026, 5, 2), U(2027, 4, 1) }, Today), Is.EqualTo(UseTypeIds.TrackDay));

    [Test] public void Breaks_ties_by_the_most_recent_use()
        => Assert.That(_sut.Select(new[] { U(2027, 3, 1), U(2027, 5, 2) }, Today), Is.EqualTo(TestUseTypes.Sprint));
}
