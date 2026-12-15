using System.Net;

using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;

namespace Michi.API.IntegrationTests;

public sealed class HealthTests(MichiWebApplicationFactory factory)
    : IClassFixture<MichiWebApplicationFactory>
{
    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task HealthStatus_ShouldReturnHttp200(string endpoint)
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync(endpoint);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task OpenApi_InDevelopment_ShouldReturnHttp200()
    {
        using var devFactory = factory.WithWebHostBuilder(b =>
            b.UseEnvironment(Environments.Development)
        );
        var client = devFactory.CreateClient();

        var response = await client.GetAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task OpenApi_InProduction_ShouldReturnNotFound()
    {
        using var prodFactory = factory.WithWebHostBuilder(b =>
        {
            b.UseEnvironment(Environments.Production);
            b.UseSetting("ConnectionStrings:Default", factory.ConnectionString);
            b.UseSetting("Jwt:Key", "TestSecretKeyMinimum32CharactersLong123!");
            b.UseSetting("Jwt:Issuer", "Michi.API");
            b.UseSetting("Jwt:Audience", "Michi.Client");
            b.UseSetting("Client:BaseUrl", "http://localhost:5173");
        });

        var client = prodFactory.CreateClient();
        var response = await client.GetAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}