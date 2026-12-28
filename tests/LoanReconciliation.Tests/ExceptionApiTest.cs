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
        Assert.Contains(""""status":"Resolved"""", body);
    }

    [Fact]
    public async Task Resolve_OpenException_ReturnsOk()
    {
        using var client = await CreateAuthenticatedClientAsync();
        //Need to check the current Version
        var exception = await client.GetAsync("api/exceptions/1");

        var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        jsonOptions.Converters.Add(new JsonStringEnumConverter());

        var result = await exception.Content.ReadFromJsonAsync<ReconciliationException>(jsonOptions);
        var version = result!.Version;

        var response = await client.PostAsJsonAsync("/api/exceptions/1/resolve", new { note = "Verified", version });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains(""""status":"Resolved"""", body);

    }

    [Fact]
    public async Task Resolve_BlankNote_ReturnsBadRequest()
    {
        using var client = await CreateAuthenticatedClientAsync();
        var exception = await client.GetAsync("api/exceptions/1");

        var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        jsonOptions.Converters.Add(new JsonStringEnumConverter());

        var result = await exception.Content.ReadFromJsonAsync<ReconciliationException>(jsonOptions);
        var version = result!.Version;

        var response = await client.PostAsJsonAsync("/api/exceptions/2/resolve", new { note = " ", version });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Resolve_AlreaydResolved_ReturnsConflict()
    {
        using var client = await CreateAuthenticatedClientAsync();
        var exception = await client.GetAsync("api/exceptions/1");

        var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        jsonOptions.Converters.Add(new JsonStringEnumConverter());

        var result = await exception.Content.ReadFromJsonAsync<ReconciliationException>(jsonOptions);
        var version = result!.Version;

        var response = await client.PostAsJsonAsync("/api/exceptions/3/resolve", new { note = "Verified again", version });
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

    }

    [Fact]
    public async Task Resolve_ThenReopenWithOldVersion_ReturnsConflict()
    {
        using var client = await CreateAuthenticatedClientAsync();
        var exceptionId = 2;
        var exception = await client.GetAsync($"api/exceptions/{exceptionId}");

        var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        jsonOptions.Converters.Add(new JsonStringEnumConverter());

        var result = await exception.Content.ReadFromJsonAsync<ReconciliationException>(jsonOptions);
        var version = result!.Version;

        await client.PostAsJsonAsync($"/api/exceptions/{exceptionId}/resolve", new { note = "Verified again", version });
        //Use the old version to reopen it
        var response = await client.PostAsJsonAsync($"/api/exceptions/{exceptionId}/reopen", new { note = "Test", version });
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

    [Fact]
    public async Task Patch_AuthorUpdates_ReturnsNoContent()
    {
        // Register a new user, login, get the token, post a note
        // Then update the note
        var client = await CreateAuthenticatedClientAsync();

        var note = "Testing";
        var exceptionId = 2;
        var postNote = await client.PostAsJsonAsync($"/api/exceptions/{exceptionId}/notes", new PostNoteRequest { Note = note });

        var exceptionNoteResponse = await postNote.Content.ReadFromJsonAsync<PostNoteResponse>();
        var noteId = exceptionNoteResponse.ExceptionNote.Id;
        var newNote = "Testing again";
        var patchResponse = await client.PatchAsJsonAsync($"/api/exceptions/{exceptionId}/notes/{noteId}", new PatchNoteRequest { Note = newNote });

        Assert.Equal(HttpStatusCode.NoContent, patchResponse.StatusCode);
    }

    [Fact]
    public async Task Patch_NonAuthorUpdates_ReturnsForbidden()
    {
        using var client = await CreateAuthenticatedClientAsync();

        var note = "Testing";
        var exceptionId = 2;
        var postNote = await client.PostAsJsonAsync($"/api/exceptions/{exceptionId}/notes", new PostNoteRequest { Note = note });

        var exceptionNoteResponse = await postNote.Content.ReadFromJsonAsync<PostNoteResponse>();
        var noteId = exceptionNoteResponse.ExceptionNote.Id;
        var newNote = "Testing again";

        // Use another user to update
        using var client2 = await CreateAuthenticatedClientAsync();
        var patchResponse = await client2.PatchAsJsonAsync($"/api/exceptions/{exceptionId}/notes/{noteId}", new PatchNoteRequest { Note = newNote });

        Assert.Equal(HttpStatusCode.Forbidden, patchResponse.StatusCode);
    }

    [Fact]
    public async Task Patch_AdminUpdates_ThenAuthorUpdates_ReturnsNoContent()
    {
        using var client = await CreateAuthenticatedClientAsync();

        var note = "Testing";
        var exceptionId = 2;
        var postNote = await client.PostAsJsonAsync($"/api/exceptions/{exceptionId}/notes", new PostNoteRequest { Note = note });

        var exceptionNoteResponse = await postNote.Content.ReadFromJsonAsync<PostNoteResponse>();
        var noteId = exceptionNoteResponse.ExceptionNote.Id;
        var newNote = "Testing again";

        // Use seed Admin user to update
        using var client2 = _factory.CreateClient();
        var username2 = "Admin1";
        var password2 = "Admin123!";

        var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        jsonOptions.Converters.Add(new JsonStringEnumConverter());

        var response2 = await client2.PostAsJsonAsync("/api/auth/login", new LoginRequest { Username = username2, Password = password2 });

        var login2 = await response2.Content.ReadFromJsonAsync<LoginResponse>(jsonOptions);

        client2.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login2!.Token);

        var patchResponse = await client2.PatchAsJsonAsync($"/api/exceptions/{exceptionId}/notes/{noteId}", new PatchNoteRequest { Note = newNote });

        Assert.Equal(HttpStatusCode.NoContent, patchResponse.StatusCode);

        var patchResponse2 = await client.PatchAsJsonAsync($"/api/exceptions/{exceptionId}/notes/{noteId}", new PatchNoteRequest { Note = note });
        Assert.Equal(HttpStatusCode.NoContent, patchResponse2.StatusCode);

    }

    [Fact]
    public async Task Patch_NoNote_ReturnsBadRequest()
    {
        var client = await CreateAuthenticatedClientAsync();

        var note = "Testing";
        var exceptionId = 2;
        var postNote = await client.PostAsJsonAsync($"/api/exceptions/{exceptionId}/notes", new PostNoteRequest { Note = note });

        var exceptionNoteResponse = await postNote.Content.ReadFromJsonAsync<PostNoteResponse>();
        var noteId = exceptionNoteResponse.ExceptionNote.Id;
        var newNote = "";
        var patchResponse = await client.PatchAsJsonAsync($"/api/exceptions/{exceptionId}/notes/{noteId}", new PatchNoteRequest { Note = newNote });

        Assert.Equal(HttpStatusCode.BadRequest, patchResponse.StatusCode);
    }

    [Fact]
    public async Task Patch_DifferentExceptionId_ReturnsNotFound()
    {

        using var client = await CreateAuthenticatedClientAsync();

        var note = "Testing";
        var exceptionId = 2;
        var postNote = await client.PostAsJsonAsync($"/api/exceptions/{exceptionId}/notes", new PostNoteRequest { Note = note });

        var exceptionNoteResponse = await postNote.Content.ReadFromJsonAsync<PostNoteResponse>();
        var noteId = exceptionNoteResponse.ExceptionNote.Id;
        var newNote = "Testing again";
        var newExceptionId = 3;
        var patchResponse = await client.PatchAsJsonAsync($"/api/exceptions/{newExceptionId}/notes/{noteId}", new PatchNoteRequest { Note = newNote });

        Assert.Equal(HttpStatusCode.NotFound, patchResponse.StatusCode);
    }
}