
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Portfolio.Domain.Entities;
using Portfolio.Infrastructure.Identity;
using Portfolio.Infrastructure.Persistence;
using Portfolio.IntegrationTests.Infrastructure;

namespace Portfolio.IntegrationTests;

public sealed class ContactMessagesApiTests
{
    private const string TestPassword = "IntegrationAdmin123!";

    private const string Endpoint = "/api/admin/contact-messages";

    private static async Task<PortfolioApiFactory> CreateFactoryAsync()
    {
        var factory = new PortfolioApiFactory();

        await factory.InitializeDatabaseAsync();

        return factory;
    }

    private static async Task<HttpClient> CreateAuthenticatedClientAsync(
        PortfolioApiFactory factory,
        string role = IdentitySeeder.AdminRole)
    {
        const string email = "contact-tests@example.com";

        using (var scope = factory.Services.CreateScope())
        {
            var services = scope.ServiceProvider;

            var roleManager = services
                .GetRequiredService<RoleManager<IdentityRole<Guid>>>();

            var userManager = services
                .GetRequiredService<UserManager<ApplicationUser>>();

            if (!await roleManager.RoleExistsAsync(role))
            {
                var roleResult = await roleManager.CreateAsync(
                    new IdentityRole<Guid>(role));

                Assert.True(roleResult.Succeeded);
            }

            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };

            var createResult = await userManager.CreateAsync(
                user,
                TestPassword);

            Assert.True(
                createResult.Succeeded,
                string.Join("; ", createResult.Errors.Select(x => x.Description)));

            var addRoleResult = await userManager.AddToRoleAsync(user, role);

            Assert.True(addRoleResult.Succeeded);
        }

        var client = factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                HandleCookies = true
            });
        client.DefaultRequestHeaders.Add(
            "Origin",
            "http://localhost:5173");
        using var loginResponse = await client.PostAsJsonAsync(
            "/api/auth/login",
            new
            {
                Email = email,
                Password = TestPassword
            });

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        var loginResult = await loginResponse.Content
            .ReadFromJsonAsync<JsonElement>();

        var accessToken = loginResult
            .GetProperty("accessToken")
            .GetString();

        Assert.False(string.IsNullOrWhiteSpace(accessToken));

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", accessToken);

        return client;
    }

    private static async Task SeedMessagesAsync(
        PortfolioApiFactory factory)
    {
        using var scope = factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var firstMessage = new ContactMessage(
            "First User",
            "first@example.com",
            "First Subject",
            "First test message.");

        var secondMessage = new ContactMessage(
            "Second User",
            "second@example.com",
            "Second Subject",
            "Second test message.");

        var thirdMessage = new ContactMessage(
            "Third User",
            "third@example.com",
            "Third Subject",
            "Third test message.");

        secondMessage.MarkAsRead();

        dbContext.ContactMessages.AddRange(
            firstMessage,
            secondMessage,
            thirdMessage);

        await dbContext.SaveChangesAsync();
    }

    [Fact]
    public async Task Create_WithValidRequest_SavesMessageAndReturnsOk()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

        var request = new
        {
            Name = "  Test User  ",
            Email = "  test@example.com  ",
            Subject = "  Test Subject  ",
            Message = "  This is a test message.  "
        };

        using var response = await client.PostAsJsonAsync(
            "/api/contact",
            request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var scope = factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var savedMessage = await dbContext.ContactMessages
            .SingleAsync(message => message.Email == "test@example.com");

        Assert.Equal("Test User", savedMessage.Name);
        Assert.Equal("test@example.com", savedMessage.Email);
        Assert.Equal("Test Subject", savedMessage.Subject);
        Assert.Equal("This is a test message.", savedMessage.Message);
        Assert.False(savedMessage.IsRead);
    }

    [Theory]
    [InlineData("", "test@example.com", "Test Subject", "Test message.")]
    [InlineData("Test User", "invalid-email", "Test Subject", "Test message.")]
    [InlineData("Test User", "test@example.com", " ", "Test message.")]
    [InlineData("Test User", "test@example.com", "Test Subject", " ")]
    public async Task Create_WithInvalidRequest_ReturnsBadRequestWithoutSaving(
    string name,
    string email,
    string subject,
    string message)
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

        var request = new
        {
            Name = name,
            Email = email,
            Subject = subject,
            Message = message
        };

        using var response = await client.PostAsJsonAsync(
            "/api/contact",
            request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var scope = factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var messageCount = await dbContext.ContactMessages.CountAsync();

        Assert.Equal(0, messageCount);
    }

    [Fact]
    public async Task Create_WithOverlengthFields_ReturnsBadRequestWithoutSaving()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

        var request = new
        {
            Name = new string('N', 101),
            Email = new string('a', 243) + "@example.com",
            Subject = new string('S', 151),
            Message = new string('M', 5001)
        };

        using var response = await client.PostAsJsonAsync(
            "/api/contact",
            request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var scope = factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        Assert.Equal(
            0,
            await dbContext.ContactMessages.CountAsync());
    }

    [Fact]
    public async Task Create_WithOverlengthEmail_ReturnsBadRequestWithoutSaving()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

        var request = new
        {
            Name = "Test User",
            Email = new string('a', 243) + "@example.com",
            Subject = "Test Subject",
            Message = "Test message."
        };

        Assert.Equal(255, request.Email.Length);

        using var response = await client.PostAsJsonAsync(
            "/api/contact",
            request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var scope = factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        Assert.Equal(
            0,
            await dbContext.ContactMessages.CountAsync());
    }

    [Fact]
    public async Task Create_WhenRateLimitExceeded_ReturnsTooManyRequests()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

        var request = new
        {
            Name = "Rate Limit User",
            Email = "rate-limit@example.com",
            Subject = "Rate Limit Test",
            Message = "Testing contact rate limiting."
        };

        for (var i = 0; i < 3; i++)
        {
            using var response = await client.PostAsJsonAsync(
                "/api/contact",
                request);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        using var rejectedResponse = await client.PostAsJsonAsync(
            "/api/contact",
            request);

        Assert.Equal(
            HttpStatusCode.TooManyRequests,
            rejectedResponse.StatusCode);
    }

    [Fact]
    public async Task GetAll_WithoutToken_ReturnsUnauthorized()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(Endpoint);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task GetAll_WithNonAdminRole_ReturnsForbidden()
    {
        using var factory = await CreateFactoryAsync();

        using var client = await CreateAuthenticatedClientAsync(
            factory,
            role: "Editor");

        using var response = await client.GetAsync(Endpoint);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Fact]
    public async Task GetAll_WithAdmin_ReturnsPagedMessages()
    {
        using var factory = await CreateFactoryAsync();

        await SeedMessagesAsync(factory);

        using var client = await CreateAuthenticatedClientAsync(factory);

        using var response = await client.GetAsync(
            $"{Endpoint}?page=1&pageSize=2");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.Equal(2, result.GetProperty("items").GetArrayLength());
        Assert.Equal(1, result.GetProperty("page").GetInt32());
        Assert.Equal(2, result.GetProperty("pageSize").GetInt32());
        Assert.Equal(3, result.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, result.GetProperty("totalPages").GetInt32());
    }

    [Fact]
    public async Task GetAll_WithSecondPage_ReturnsRemainingMessage()
    {
        using var factory = await CreateFactoryAsync();

        await SeedMessagesAsync(factory);

        using var client = await CreateAuthenticatedClientAsync(factory);

        using var response = await client.GetAsync(
            $"{Endpoint}?page=2&pageSize=2");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.Equal(1, result.GetProperty("items").GetArrayLength());
        Assert.Equal(3, result.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, result.GetProperty("totalPages").GetInt32());
    }

    [Fact]
    public async Task GetAll_WithIsReadFalse_ReturnsUnreadMessages()
    {
        using var factory = await CreateFactoryAsync();

        await SeedMessagesAsync(factory);

        using var client = await CreateAuthenticatedClientAsync(factory);

        using var response = await client.GetAsync(
            $"{Endpoint}?isRead=false");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.Equal(2, result.GetProperty("totalCount").GetInt32());

        foreach (var item in result.GetProperty("items").EnumerateArray())
        {
            Assert.False(item.GetProperty("isRead").GetBoolean());
        }
    }

    [Fact]
    public async Task GetAll_WithIsReadTrue_ReturnsReadMessages()
    {
        using var factory = await CreateFactoryAsync();

        await SeedMessagesAsync(factory);

        using var client = await CreateAuthenticatedClientAsync(factory);

        using var response = await client.GetAsync(
            $"{Endpoint}?isRead=true");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.Equal(1, result.GetProperty("totalCount").GetInt32());

        foreach (var item in result.GetProperty("items").EnumerateArray())
        {
            Assert.True(item.GetProperty("isRead").GetBoolean());
        }
    }

    [Fact]
    public async Task GetAll_WithInvalidPagination_ReturnsBadRequest()
    {
        using var factory = await CreateFactoryAsync();

        using var client = await CreateAuthenticatedClientAsync(factory);

        using var response = await client.GetAsync(
            $"{Endpoint}?page=0&pageSize=500");

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task GetAll_WithoutMessages_ReturnsEmptyPage()
    {
        using var factory = await CreateFactoryAsync();
        using var client = await CreateAuthenticatedClientAsync(factory);

        using var response = await client.GetAsync(Endpoint);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.Empty(result.GetProperty("items").EnumerateArray());
        Assert.Equal(1, result.GetProperty("page").GetInt32());
        Assert.Equal(10, result.GetProperty("pageSize").GetInt32());
        Assert.Equal(0, result.GetProperty("totalCount").GetInt32());
        Assert.Equal(0, result.GetProperty("totalPages").GetInt32());
    }

    [Fact]
    public async Task GetById_WithExistingMessage_ReturnsMessageDetails()
    {
        using var factory = await CreateFactoryAsync();
        await SeedMessagesAsync(factory);

        Guid messageId;

        using (var scope = factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            messageId = dbContext.ContactMessages
                .Where(message => message.Name == "First User")
                .Select(message => message.Id)
                .Single();
        }

        using var client = await CreateAuthenticatedClientAsync(factory);
        using var response = await client.GetAsync($"{Endpoint}/{messageId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(messageId, result.GetProperty("id").GetGuid());
        Assert.Equal("First User", result.GetProperty("name").GetString());
        Assert.Equal("first@example.com", result.GetProperty("email").GetString());
        Assert.Equal("First Subject", result.GetProperty("subject").GetString());
        Assert.Equal("First test message.", result.GetProperty("message").GetString());
        Assert.False(result.GetProperty("isRead").GetBoolean());
    }

    [Fact]
    public async Task GetById_WithNonExistingMessage_ReturnsNotFound()
    {
        using var factory = await CreateFactoryAsync();
        using var client = await CreateAuthenticatedClientAsync(factory);

        using var response = await client.GetAsync(
            $"{Endpoint}/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task MarkAsRead_WithUnreadMessage_ReturnsNoContentAndUpdatesMessage()
    {
        using var factory = await CreateFactoryAsync();
        await SeedMessagesAsync(factory);

        Guid messageId;

        using (var scope = factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            messageId = dbContext.ContactMessages
                .Where(message => message.Name == "First User")
                .Select(message => message.Id)
                .Single();
        }

        using var client = await CreateAuthenticatedClientAsync(factory);

        using var response = await client.PatchAsync(
            $"{Endpoint}/{messageId}/read",
            content: null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        using var verificationScope = factory.Services.CreateScope();

        var verificationDb = verificationScope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var message = verificationDb.ContactMessages
            .Single(message => message.Id == messageId);

        Assert.True(message.IsRead);
    }

    [Fact]
    public async Task MarkAsRead_WithAlreadyReadMessage_ReturnsNoContent()
    {
        using var factory = await CreateFactoryAsync();
        await SeedMessagesAsync(factory);

        Guid messageId;

        using (var scope = factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            messageId = dbContext.ContactMessages
                .Where(message => message.Name == "Second User")
                .Select(message => message.Id)
                .Single();
        }

        using var client = await CreateAuthenticatedClientAsync(factory);

        using var response = await client.PatchAsync(
            $"{Endpoint}/{messageId}/read",
            content: null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        using var verificationScope = factory.Services.CreateScope();

        var verificationDb = verificationScope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var message = await verificationDb.ContactMessages
            .SingleAsync(message => message.Id == messageId);

        Assert.True(message.IsRead);
    }

    [Fact]
    public async Task MarkAsRead_WithNonExistingMessage_ReturnsNotFound()
    {
        using var factory = await CreateFactoryAsync();
        using var client = await CreateAuthenticatedClientAsync(factory);

        using var response = await client.PatchAsync(
            $"{Endpoint}/{Guid.NewGuid()}/read",
            content: null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Delete_WithExistingMessage_ReturnsNoContentAndRemovesMessage()
    {
        using var factory = await CreateFactoryAsync();
        await SeedMessagesAsync(factory);

        Guid messageId;

        using (var scope = factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            messageId = dbContext.ContactMessages
                .Where(message => message.Name == "First User")
                .Select(message => message.Id)
                .Single();
        }

        using var client = await CreateAuthenticatedClientAsync(factory);

        using var response = await client.DeleteAsync(
            $"{Endpoint}/{messageId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        using var verificationScope = factory.Services.CreateScope();

        var verificationDb = verificationScope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var exists = verificationDb.ContactMessages
            .Any(message => message.Id == messageId);

        Assert.False(exists);
    }

    [Fact]
    public async Task Delete_WithNonExistingMessage_ReturnsNotFound()
    {
        using var factory = await CreateFactoryAsync();
        using var client = await CreateAuthenticatedClientAsync(factory);

        using var response = await client.DeleteAsync(
            $"{Endpoint}/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task AllEndpoints_WithNonAdminRole_ReturnForbidden()
    {
        using var factory = await CreateFactoryAsync();

        using var client = await CreateAuthenticatedClientAsync(
            factory,
            role: "Editor");

        var messageId = Guid.NewGuid();

        var requests = new[]
        {
        new HttpRequestMessage(HttpMethod.Get, Endpoint),
        new HttpRequestMessage(HttpMethod.Get, $"{Endpoint}/{messageId}"),
        new HttpRequestMessage(HttpMethod.Patch, $"{Endpoint}/{messageId}/read"),
        new HttpRequestMessage(HttpMethod.Delete, $"{Endpoint}/{messageId}")
    };

        try
        {
            foreach (var request in requests)
            {
                using var response = await client.SendAsync(request);

                Assert.Equal(
                    HttpStatusCode.Forbidden,
                    response.StatusCode);
            }
        }
        finally
        {
            foreach (var request in requests)
            {
                request.Dispose();
            }
        }
    }
}
