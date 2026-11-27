using JtlDemo.Rest.Host.Windows;
using JtlDemo.Rest.Server;
using JtlDemo.Tests.Shared;
using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace JtlDemo.Windows.Tests;

public class WindowsHostTests(WindowsHostFactory factory)
    : IClassFixture<WindowsHostFactory>
{
    [Fact]
    public void Catalog_composes_the_expected_modules()
    {
        var names = WindowsModuleCatalog.BuildApiModules().Select(module => module.Name);

        Assert.Contains("Items", names);
        Assert.Contains("Customers", names);
        Assert.Contains("Stats", names);
        Assert.Contains("Documents", names);
        Assert.Contains("Printers", names);
    }

    [Fact]
    public async Task Health_endpoint_reports_ok()
    {
        var response = await factory.CreateClient().GetAsync("/healthz");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<HealthResponse>();
        Assert.Equal("ok", body?.Status);
    }

    [Fact]
    public async Task Config_endpoint_reports_configured()
    {
        var response = await factory.CreateClient().GetAsync("/api/_config");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ConfigResponse>();
        Assert.True(body?.Configured);
    }

    [Fact]
    public async Task Document_preview_renders_a_png_with_gdi()
    {
        var response = await factory.CreateClient().GetAsync("/api/documents/1/preview");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("image/png", response.Content.Headers.ContentType?.MediaType);
        var bytes = await response.Content.ReadAsByteArrayAsync();
        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47 }, bytes[..4]);
    }

    [Fact]
    public async Task Printers_endpoint_is_mapped()
    {
        var response = await factory.CreateClient().GetAsync("/api/printers");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Items_endpoint_returns_catalog_items()
    {
        var response = await factory.CreateClient().GetAsync("/api/items");

        var items = await response.Content.ReadFromJsonAsync<Item[]>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new[] { new Item(1, "Widget"), new Item(2, "Gadget"), new Item(3, "Sprocket") },
            items);
    }

    [Fact]
    public async Task Customers_endpoint_returns_catalog_customers()
    {
        var response = await factory.CreateClient().GetAsync("/api/customers");

        var customers = await response.Content.ReadFromJsonAsync<Customer[]>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(
            new[] { new Customer(1, "Contoso"), new Customer(2, "Fabrikam") },
            customers);
    }

    [Fact]
    public async Task Stats_endpoint_returns_current_value()
    {
        var response = await factory.CreateClient().GetAsync("/api/stats");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<StatsResponse>();
        Assert.Equal(42, body?.Value);
    }
}

public sealed class WindowsHostFactory : HostFactory<Program>;
