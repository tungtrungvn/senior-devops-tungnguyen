using JtlDemo.Abstractions;
using JtlDemo.Modules.Windows;
using JtlDemo.Rest.Server;

namespace JtlDemo.Rest.Host.Windows;

public static class WindowsModuleCatalog
{
    public static IReadOnlyList<IApiModule> BuildApiModules() =>
    [
        .. ApiModuleCatalog.BuildApiModules(),
        new DocumentExportModule(),
        new PrinterModule(),
    ];
}
