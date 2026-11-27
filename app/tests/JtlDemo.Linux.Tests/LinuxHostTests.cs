using System.Net;
using System.Net.Http.Json;
using JtlDemo.Rest.Server;
using JtlDemo.Tests.Shared;
using Xunit;

namespace JtlDemo.Linux.Tests;

public class LinuxHostTests(LinuxHostFactory factory) : IClassFixture<LinuxHostFactory>
{
    [Fact]
    public void Catalog_composes_the_expected_modules()
    {
        var names = ApiModuleCatalog.BuildApiModules().Select(module => module.Name).ToArray();

        Assert.Equal(new[] { "Customers", "Items", "Stats" }, names.Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task Health_endpoint_reports_ok()
    {
        var response = await factory.CreateClient().GetAsync("/healthz");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("ok", (await response.Content.ReadFromJsonAsync<HealthResponse>())?.Status);
    }

    [Fact]
    public async Task Config_endpoint_reports_configured()
    {
        var response = await factory.CreateClient().GetAsync("/api/_config");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True((await response.Content.ReadFromJsonAsync<ConfigResponse>())?.Configured);
    }

    [Fact]
    public async Task Items_endpoint_returns_catalog_items()
    {
        var response = await factory.CreateClient().GetAsync("/api/items");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new[] { new Item(1, "Widget"), new Item(2, "Gadget"), new Item(3, "Sprocket") },
            await response.Content.ReadFromJsonAsync<Item[]>());
    }

    [Fact]
    public async Task Customers_endpoint_returns_catalog_customers()
    {
        var response = await factory.CreateClient().GetAsync("/api/customers");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new[] { new Customer(1, "Contoso"), new Customer(2, "Fabrikam") },
            await response.Content.ReadFromJsonAsync<Customer[]>());
    }

    [Fact]
    public async Task Stats_endpoint_returns_current_value()
    {
        var response = await factory.CreateClient().GetAsync("/api/stats");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(42, (await response.Content.ReadFromJsonAsync<StatsResponse>())?.Value);
    }
}

public sealed class LinuxHostFactory : HostFactory<Program>;
