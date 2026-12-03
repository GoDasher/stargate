namespace StargateAPI.Specs.TestSupport;

/// <summary>
/// Trait values used with <c>[Trait("Category", ...)]</c>, so groups of tests can be run or excluded:
/// <c>dotnet test --filter "Category!=KnownBug"</c>.
/// </summary>
internal static class TestCategories
{
    /// <summary>
    /// The test describes the correct behavior and fails against the original code, because
    /// of a known bug. It should pass once the bug is fixed; the trait is then removed.
    /// </summary>
    public const string KnownBug = "KnownBug";

    /// <summary>The test runs the whole API in memory through HTTP.</summary>
    public const string Integration = "Integration";
}
