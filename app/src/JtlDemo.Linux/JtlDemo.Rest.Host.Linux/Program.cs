using JtlDemo.Rest.Server;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapApi(ApiModuleCatalog.BuildApiModules(), app.Configuration.GetConnectionString("Wawi"));
app.Run();

public partial class Program;
