using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using LoanReconciliation.Api.Data;
using LoanReconciliation.Api.Dtos;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;
using System.Text.Json.Serialization;
using LoanReconciliation.Core;
namespace LoanReconciliation.Tests;

public class AuthApiTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public AuthApiTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        db.Database.EnsureCreated();
    }

    [Fact]
    public async Task Login_ValidCreds_ReturnsToken()
    {
        var client = _factory.CreateClient();
        // seed data
        var username = "Admin1";
        var password = "Admin123!";

        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Username = username,
            Password = password
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains(""""token"""", body);
    }

    [Fact]
    public async Task Login_WrongPassword_Returns401()
    {
        var client = _factory.CreateClient();
        // Wrong seed data
        var username = "Admin1";
        var password = "Admin1233!";

        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Username = username,
            Password = password
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

    }

    [Fact]
    public async Task Login_UnknownUser_Returns401()
    {
        var client = _factory.CreateClient();
        // Wrong seed data
        var username = "Admin3";
        var password = "Admin123!";

        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Username = username,
            Password = password
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

    }

    [Fact]
    public async Task Register_ReturnsCreated()
    {
        var client = _factory.CreateClient();
        var username = $"test-{Guid.NewGuid():N}";
        var password = "1234qwer!";

        var response = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest { Username = username, Password = password });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Register_RepeatedUser_ReturnsConflict()
    {
        var client = _factory.CreateClient();
        var username = "User1";
        var password = "1234qwer!";

        var response = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest { Username = username, Password = password });
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Register_EmptyUsername_ReturnsBadRequest()
    {
        var client = _factory.CreateClient();
        var username = "";
        var password = "1234qwer!";

        var response = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest { Username = username, Password = password });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Register_InvalidCreds_ReturnsBadRequest()
    {
        var client = _factory.CreateClient();
        var username = "as";
        var password = "1234!";

        var response = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest { Username = username, Password = password });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Register_Success_ThenLogin_Success_ThenAccessExceptionListPage_ReturnsOk()
    {
        var client = _factory.CreateClient();
        var username = $"test-{Guid.NewGuid():N}";
        var password = "1234qwer!";

        await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest { Username = username, Password = password });
        //Login
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest { Username = username, Password = password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        jsonOptions.Converters.Add(new JsonStringEnumConverter());

        var login = await response.Content.ReadFromJsonAsync<LoginResponse>(jsonOptions);
        // Assign token to the client
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.Token);

        var response2 = await client.GetAsync("api/exceptions");
        Assert.Equal(HttpStatusCode.OK, response2.StatusCode);

    }

    [Fact]
    public async Task Register_Success_ThenLogin_Success_ThenDeleteNote_ReturnsForbidden()
    {
        var client = _factory.CreateClient();
        var username = $"test-{Guid.NewGuid():N}";
        var password = "1234qwer!";

        await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest { Username = username, Password = password });
        //Login
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest { Username = username, Password = password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        jsonOptions.Converters.Add(new JsonStringEnumConverter());

        var login = await response.Content.ReadFromJsonAsync<LoginResponse>(jsonOptions);
        // Assign token to the client
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.Token);

        var response2 = await client.DeleteAsync("api/exceptions/2/notes/1");
        Assert.Equal(HttpStatusCode.Forbidden, response2.StatusCode);

    }

    [Fact]
    public async Task Register_WithAdminRole_SuccessWithStillUserRole()
    {
        var client = _factory.CreateClient();
        var username = $"test-{Guid.NewGuid():N}";
        var password = "1234qwer!";
        var role = Role.Admin;

        await client.PostAsJsonAsync("/api/auth/register", new { Username = username, Password = password, Role = role });
        //Login
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest { Username = username, Password = password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        // Check if the new User's Role
        var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        jsonOptions.Converters.Add(new JsonStringEnumConverter());

        var login = await response.Content.ReadFromJsonAsync<LoginResponse>(jsonOptions);

        var actualRole = login!.Role;
        Assert.Equal(Role.User, actualRole);

    }


}