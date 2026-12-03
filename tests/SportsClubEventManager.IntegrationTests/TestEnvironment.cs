using System.Runtime.CompilerServices;

namespace SportsClubEventManager.IntegrationTests;

/// <summary>
/// Provides the configuration the integration tests need, so they do not depend on User Secrets
/// being present on the machine that runs them.
/// </summary>
internal static class TestEnvironment
{
    private const string AdminPasswordVariable = "AdminUser__Password";

    /// <summary>
    /// Sets a disposable administrator password, required by the SeedAdministratorUser migration,
    /// unless the environment already provides one. Runs before any test in this assembly.
    /// </summary>
#pragma warning disable CA2255 // This is a test assembly, not a library consumed by other code.
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Initialize()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(AdminPasswordVariable)))
        {
            Environment.SetEnvironmentVariable(AdminPasswordVariable, $"Test-{Guid.NewGuid():N}!");
        }
    }
}
