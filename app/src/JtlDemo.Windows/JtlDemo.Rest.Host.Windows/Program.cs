using JtlDemo.Rest.Host.Windows;
using JtlDemo.Rest.Server;
using Microsoft.Win32;
using System.Diagnostics;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var connectionString = app.Configuration.GetConnectionString("Wawi");
if (connectionString is null)
{
    // Legacy configuration: the connection profile comes from the Windows registry.
    // This throws on any non-Windows host, so the container cannot start as-is.
    using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\JTL\Wawi");
    connectionString = key?.GetValue("ConnectionString") as string;
}

// Legacy diagnostics: startup is written to the Windows Event Log.
if (!app.Environment.IsEnvironment("Testing"))
{
    EventLog.WriteEntry("Application", "JtlDemo REST host starting", EventLogEntryType.Information);
}

app.MapApi(WindowsModuleCatalog.BuildApiModules(), connectionString);
app.Run();

public partial class Program;
