using System.Net;
using System.Net.Http.Json;
using LoanReconciliation.Api.Data;
using Microsoft.Extensions.DependencyInjection;

public class ExceptionApiTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public ExceptionApiTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Database.EnsureCreated();
    }

    [Fact]
    public async Task GetAll_ReturnsOkAndSeededExceptions()
    {
        var response = await _client.GetAsync("/api/exceptions");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains(""""status":"Open"""", body);
    }

    [Fact]
    public async Task Resolve_OpenException_ReturnsOk()
    {
        var response = await _client.PostAsJsonAsync("/api/exceptions/1/resolve", new { note = "Verified" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains(""""status":"Resolved"""", body);

    }

    [Fact]
    public async Task Resolve_BlankNote_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync("/api/exceptions/2/resolve", new { note = " " });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Resolve_AlreaydResolved_ReturnsConflict()
    {
        var response = await _client.PostAsJsonAsync("/api/exceptions/3/resolve", new { note = "Verified again" });
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

    }
}