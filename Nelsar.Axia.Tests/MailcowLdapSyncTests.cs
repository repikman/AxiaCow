using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using Nelsar.Axia.Application.Configuration;
using Nelsar.Axia.Application.Interfaces;
using Nelsar.Axia.Contracts.Abstractions;
using Nelsar.Axia.Contracts.Common;
using Nelsar.Axia.Contracts.Requests;
using Nelsar.Axia.Domain.Authorization;
using Nelsar.Axia.Domain.Entities;

namespace Nelsar.Axia.Tests;

public class MailcowLdapSyncTests
{
    [Fact]
    public async Task Availability_IsForbidden_WithoutUsersCreate()
    {
        using var factory = new ApiTestFactory(services =>
        {
            services.RemoveAll(typeof(IPermissionResolver));
            services.AddScoped<IPermissionResolver>(_ => new FixedPermissionResolver(Permissions.UsersRead));
        });

        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", TestAuth.GenerateToken(UserRoles.User));

        var response = await client.GetAsync("/api/v1/users/mailcow-sync");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithoutTheFlag_DoesNotCallMailcow()
    {
        var mailcow = new Mock<IMailcowClient>(MockBehavior.Strict);
        var ldap = NewUserDirectory();

        using var factory = Factory(ldap, mailcow);
        var client = AdminClient(factory);
        await EnableMailcow(client);

        var response = await client.PostAsJsonAsync("/api/v1/users", new UserCreateRequest
        {
            Email = "new.user@example.org",
            Name = "New User",
            Password = "Password123!",
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        mailcow.VerifyNoOtherCalls();
        ldap.Verify(x => x.CreateUserAsync("New User", "new.user@example.org", "Password123!"), Times.Once);
    }

    [Fact]
    public async Task Create_WithTheFlag_RequestsSyncAndWaitsForTheMailbox()
    {
        var mailcow = new Mock<IMailcowClient>();
        mailcow
            .Setup(x => x.RequestIdentitySyncAsync(
                "https://mail.example.org", "stored-key", true, 15, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        mailcow
            .Setup(x => x.MailboxExistsAsync(
                "https://mail.example.org", "stored-key", true, 15, "new.user@example.org",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var ldap = NewUserDirectory();
        using var factory = Factory(ldap, mailcow);
        var client = AdminClient(factory);
        await EnableMailcow(client);

        var response = await client.PostAsJsonAsync("/api/v1/users", new UserCreateRequest
        {
            Email = "new.user@example.org",
            Name = "New User",
            Password = "Password123!",
            SyncMailcow = true,
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        mailcow.Verify(x => x.RequestIdentitySyncAsync(
            "https://mail.example.org", "stored-key", true, 15, It.IsAny<CancellationToken>()), Times.Once);
        ldap.Verify(x => x.CreateUserAsync("New User", "new.user@example.org", "Password123!"), Times.Once);
    }

    [Fact]
    public async Task Create_WithTheFlag_RefusesBeforeWriting_WhenMailcowIsOff()
    {
        var mailcow = new Mock<IMailcowClient>(MockBehavior.Strict);
        var ldap = NewUserDirectory();

        using var factory = Factory(ldap, mailcow);
        var client = AdminClient(factory);

        var response = await client.PostAsJsonAsync("/api/v1/users", new UserCreateRequest
        {
            Email = "new.user@example.org",
            Name = "New User",
            Password = "Password123!",
            SyncMailcow = true,
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        ldap.Verify(x => x.CreateUserAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        mailcow.VerifyNoOtherCalls();
    }

    private static Mock<ILdapService> NewUserDirectory()
    {
        var ldap = new Mock<ILdapService>();
        ldap.Setup(x => x.GetUserDetailsAsync("new.user@example.org")).ReturnsAsync((LdapUserInfo?)null);
        ldap.Setup(x => x.CreateUserAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);
        ldap.Setup(x => x.GetUserRoleAsync(It.IsAny<LdapUserInfo>())).ReturnsAsync(UserRoles.User);
        return ldap;
    }

    private static ApiTestFactory Factory(Mock<ILdapService> ldap, Mock<IMailcowClient> mailcow) =>
        new(services =>
        {
            services.RemoveAll(typeof(ILdapService));
            services.AddSingleton(ldap.Object);
            services.RemoveAll(typeof(IMailcowClient));
            services.AddSingleton(mailcow.Object);
        });

    private static HttpClient AdminClient(ApiTestFactory factory)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", TestAuth.GenerateToken(UserRoles.Admin));
        return client;
    }

    private static async Task EnableMailcow(HttpClient client)
    {
        var saved = await client.PutAsJsonAsync("/api/v1/mailcow/settings", new MailcowSettingsUpdateRequest
        {
            BaseUrl = "https://mail.example.org",
            ApiKey = "stored-key",
            SkipTlsVerify = true,
            TimeoutSeconds = 15,
            Enabled = true,
        });
        saved.EnsureSuccessStatusCode();
    }
}
