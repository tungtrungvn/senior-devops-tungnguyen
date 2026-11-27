using JtlDemo.Abstractions;

namespace JtlDemo.Rest.Server;

/// Modules available in every host.
public static class ApiModuleCatalog
{
    public static IReadOnlyList<IApiModule> BuildApiModules() =>
    [
        new ItemsModule(),
        new CustomersModule(),
        new StatsModule(),
    ];
}
