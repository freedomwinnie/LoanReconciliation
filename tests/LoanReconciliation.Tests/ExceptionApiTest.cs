using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using LoanReconciliation.Api.Data;
using LoanReconciliation.Api.Dtos;
using LoanReconciliation.Core;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Identity.Client;
namespace LoanReconciliation.Tests;

public class ExceptionApiTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public ExceptionApiTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        db.Database.EnsureCreated();
    }

    private async Task<HttpClient> CreateAuthenticatedClientAsync()
    {
        const string password = "Test123!";

        var user = new User
        {
            Username = $"test-{Guid.NewGuid():N}",
            Role = Role.User
        };
        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, password);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Users.Add(user);
            await db.SaveChangesAsync();
        }

        var client = _factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/auth/login", new
        {
            username = user.Username,
            password
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        // For User.Role enum
        var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        jsonOptions.Converters.Add(new JsonStringEnumConverter());

        var login = Assert.IsType<LoginResponse>(
            await response.Content.ReadFromJsonAsync<LoginResponse>(jsonOptions));

        Assert.False(string.IsNullOrWhiteSpace(login.Token));

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.Token);

        return client;
    }

    [Fact]
    public async Task GetAll_ReturnsOkAndSeededExceptions()
    {
        using var client = await CreateAuthenticatedClientAsync();
        var response = await client.GetAsync("/api/exceptions");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains(""""status":"Open"""", body);
    }

    [Fact]
    public async Task Resolve_OpenException_ReturnsOk()
    {
        using var client = await CreateAuthenticatedClientAsync();

        var response = await client.PostAsJsonAsync("/api/exceptions/1/resolve", new { note = "Verified" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains(""""status":"Resolved"""", body);

    }

    [Fact]
    public async Task Resolve_BlankNote_ReturnsBadRequest()
    {
        using var client = await CreateAuthenticatedClientAsync();

        var response = await client.PostAsJsonAsync("/api/exceptions/2/resolve", new { note = " " });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Resolve_AlreaydResolved_ReturnsConflict()
    {
        using var client = await CreateAuthenticatedClientAsync();

        var response = await client.PostAsJsonAsync("/api/exceptions/3/resolve", new { note = "Verified again" });
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

    }

    [Fact]
    public async Task GetAll_WithoutToken_ReturnsUnauthorized()
    {
        using var client = _factory.CreateClient();
        using var response = await client.GetAsync("/api/exceptions");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task DeleteNote_UserRole_ReturnsForbidden()
    {
        using var client = await CreateAuthenticatedClientAsync();
        var response = await client.DeleteAsync("/api/exceptions/2/notes/1");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);


    }
}