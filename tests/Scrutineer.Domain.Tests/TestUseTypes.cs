namespace Scrutineer.Domain.Tests;

/// <summary>
/// Use types that exist only in tests. The app seeds only Track day, but the domain and the wording handle any
/// number of types, so tests use a light "sprint" to prove mixed use adds up.
/// </summary>
internal static class TestUseTypes
{
    public const int Sprint = 2;
    public const int Hillclimb = 3;
    public const int TestDay = 4;
}
