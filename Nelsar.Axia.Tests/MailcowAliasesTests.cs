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
using Nelsar.Axia.Contracts.Responses;
using Nelsar.Axia.Domain.Authorization;
using Nelsar.Axia.Domain.Entities;

namespace Nelsar.Axia.Tests;

public class MailcowAliasesTests
{
    [Fact]
    public async Task Get_ReturnsForbidden_WithoutUsersUpdate()
    {
        using var factory = new ApiTestFactory(services =>
        {
            services.RemoveAll(typeof(IPermissionResolver));
            services.AddScoped<IPermissionResolver>(_ => new FixedPermissionResolver(Permissions.UsersRead));
        });

        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", TestAuth.GenerateToken(UserRoles.User));

        var response = await client.GetAsync($"/api/v1/users/{Guid.NewGuid()}/mailcow-aliases");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Get_ReportsUnavailable_WhenMailcowIsOff()
    {
        var ldap = AliceDirectory();
        using var factory = Factory(ldap, new Mock<IMailcowClient>());
        var client = AdminClient(factory);
        var userId = await AliceId(client);

        var dto = await client.GetFromJsonAsync<UserMailcowAliasesDto>($"/api/v1/users/{userId}/mailcow-aliases");

        Assert.NotNull(dto);
        Assert.False(dto.Available);
        Assert.Equal("alice@example.com", dto.Mailbox);
        Assert.Empty(dto.Aliases);
    }

    [Fact]
    public async Task Get_ReturnsOnlyAliasesThatDeliverSolelyToThisMailbox()
    {
        var mailcow = new Mock<IMailcowClient>();
        mailcow
            .Setup(x => x.ListAliasesAsync(
                "https://mail.example.org",
                "stored-key",
                true,
                15,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new MailcowAlias("1", "sales@example.com", "alice@example.com", true),
                new MailcowAlias("2", "shared@example.com", "alice@example.com,bob@example.com", true),
                new MailcowAlias("3", "@example.com", "alice@example.com", true),
                new MailcowAlias("4", "other@example.com", "bob@example.com", true),
            ]);

        var ldap = AliceDirectory();
        using var factory = Factory(ldap, mailcow);
        var client = AdminClient(factory);
        await EnableMailcow(client);
        var userId = await AliceId(client);

        var dto = await client.GetFromJsonAsync<UserMailcowAliasesDto>($"/api/v1/users/{userId}/mailcow-aliases");

        Assert.NotNull(dto);
        Assert.True(dto.Available);
        Assert.Equal(["sales@example.com"], dto.Aliases);
    }

    [Fact]
    public async Task Put_WithoutAliases_DoesNotCallMailcow()
    {
        var mailcow = new Mock<IMailcowClient>(MockBehavior.Strict);
        var ldap = AliceDirectory();
        ldap.Setup(x => x.UpdateUserAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        using var factory = Factory(ldap, mailcow);
        var client = AdminClient(factory);
        await EnableMailcow(client);
        var userId = await AliceId(client);

        var response = await client.PutAsJsonAsync($"/api/v1/users/{userId}", new UserUpdateRequest
        {
            Name = "Alice Updated",
        });

        response.EnsureSuccessStatusCode();
        mailcow.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Put_AddsAndRemovesOwnedAliases()
    {
        var mailcow = new Mock<IMailcowClient>();
        mailcow
            .Setup(x => x.ListAliasesAsync(
                "https://mail.example.org",
                "stored-key",
                true,
                15,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([new MailcowAlias("7", "sales@example.com", "alice@example.com", true)]);
        mailcow
            .Setup(x => x.DeleteAliasesAsync(
                "https://mail.example.org",
                "stored-key",
                true,
                15,
                It.Is<IReadOnlyList<string>>(ids => ids.SequenceEqual(new[] { "7" })),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        mailcow
            .Setup(x => x.AddAliasAsync(
                "https://mail.example.org",
                "stored-key",
                true,
                15,
                "info@example.com",
                "alice@example.com",
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var ldap = AliceDirectory();
        ldap.Setup(x => x.UpdateUserAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        using var factory = Factory(ldap, mailcow);
        var client = AdminClient(factory);
        await EnableMailcow(client);
        var userId = await AliceId(client);

        var response = await client.PutAsJsonAsync($"/api/v1/users/{userId}", new UserUpdateRequest
        {
            Name = "Alice",
            Aliases = ["info@example.com"],
        });

        response.EnsureSuccessStatusCode();
        mailcow.Verify(x => x.DeleteAliasesAsync(
            "https://mail.example.org", "stored-key", true, 15,
            It.Is<IReadOnlyList<string>>(ids => ids.SequenceEqual(new[] { "7" })),
            It.IsAny<CancellationToken>()), Times.Once);
        mailcow.Verify(x => x.AddAliasAsync(
            "https://mail.example.org", "stored-key", true, 15,
            "info@example.com", "alice@example.com",
            It.IsAny<CancellationToken>()), Times.Once);
    }

    private static Mock<ILdapService> AliceDirectory()
    {
        var ldap = new Mock<ILdapService>();
        ldap.Setup(x => x.GetAllUsersAsync())
            .ReturnsAsync(DirectoryUserListing.Complete(
            [
                new LdapUserInfo
                {
                    Dn = "cn=alice,ou=users,dc=example,dc=com",
                    Email = "alice@example.com",
                    DisplayName = "Alice",
                },
            ]));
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

    private static async Task<Guid> AliceId(HttpClient client)
    {
        var listing = await client.GetFromJsonAsync<UserListingResponse>("/api/v1/users");
        Assert.NotNull(listing);
        return listing.Items.Single().Id;
    }
}
