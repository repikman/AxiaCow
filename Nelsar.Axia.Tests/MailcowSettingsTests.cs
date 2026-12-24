using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using Nelsar.Axia.Application.Interfaces;
using Nelsar.Axia.Contracts.Common;
using Nelsar.Axia.Contracts.Requests;
using Nelsar.Axia.Application.Configuration;
using Nelsar.Axia.Contracts.Abstractions;
using Nelsar.Axia.Domain.Authorization;
using Nelsar.Axia.Domain.Entities;
using Nelsar.Axia.Domain.Exceptions;

namespace Nelsar.Axia.Tests;

public class MailcowSettingsTests
{
    [Fact]
    public void Enabling_RequiresAnAddressAndAKey()
    {
        var settings = MailcowSettings.CreateEmpty();

        Assert.Throws<DomainValidationException>(() =>
            settings.Replace("https://mail.example.org", Domain.ValueObjects.EncryptedSecret.None, false, 15, true));

        Assert.Throws<DomainValidationException>(() =>
            settings.Replace("", Domain.ValueObjects.EncryptedSecret.FromCipherText("enc:x"), false, 15, true));
    }

    [Fact]
    public void Address_MustBeHttpWithoutCredentials()
    {
        Assert.Throws<DomainValidationException>(() => MailcowSettings.NormalizeBaseUrl("ftp://mail.example.org"));
        Assert.Throws<DomainValidationException>(() => MailcowSettings.NormalizeBaseUrl("https://user:pass@mail.example.org"));
        Assert.Equal("https://mail.example.org", MailcowSettings.NormalizeBaseUrl("https://mail.example.org/"));
    }

    [Fact]
    public async Task Get_ReturnsForbidden_WithoutThePermission()
    {
        using var factory = new ApiTestFactory(services =>
        {
            services.RemoveAll(typeof(IPermissionResolver));
            services.AddScoped<IPermissionResolver>(_ => new FixedPermissionResolver(Permissions.UsersRead));
        });

        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", TestAuth.GenerateToken(UserRoles.User));

        var response = await client.GetAsync("/api/v1/mailcow/settings");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task PutAndGet_NeverReturnTheApiKey()
    {
        using var factory = new ApiTestFactory(_ => { });
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", TestAuth.GenerateToken(UserRoles.Admin));

        var saved = await client.PutAsJsonAsync("/api/v1/mailcow/settings", new MailcowSettingsUpdateRequest
        {
            BaseUrl = "https://mail.example.org",
            ApiKey = "super-secret-mailcow-key",
            SkipTlsVerify = true,
            TimeoutSeconds = 20,
            Enabled = true,
        });
        saved.EnsureSuccessStatusCode();

        var body = await saved.Content.ReadAsStringAsync();
        Assert.DoesNotContain("super-secret-mailcow-key", body, StringComparison.Ordinal);

        var dto = JsonSerializer.Deserialize<MailcowSettingsDto>(body, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
        });
        Assert.NotNull(dto);
        Assert.True(dto.ApiKeySet);
        Assert.Equal("https://mail.example.org", dto.BaseUrl);
        Assert.True(dto.Enabled);

        var loaded = await client.GetFromJsonAsync<MailcowSettingsDto>("/api/v1/mailcow/settings");
        Assert.NotNull(loaded);
        Assert.True(loaded.ApiKeySet);
        Assert.DoesNotContain("super-secret-mailcow-key", JsonSerializer.Serialize(loaded), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Put_EmptyApiKey_KeepsTheStoredKey()
    {
        using var factory = new ApiTestFactory(_ => { });
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", TestAuth.GenerateToken(UserRoles.Admin));

        (await client.PutAsJsonAsync("/api/v1/mailcow/settings", new MailcowSettingsUpdateRequest
        {
            BaseUrl = "https://mail.example.org",
            ApiKey = "keep-me",
            TimeoutSeconds = 15,
            Enabled = true,
        })).EnsureSuccessStatusCode();

        var updated = await client.PutAsJsonAsync("/api/v1/mailcow/settings", new MailcowSettingsUpdateRequest
        {
            BaseUrl = "https://mail.example.org",
            ApiKey = "",
            TimeoutSeconds = 30,
            Enabled = true,
        });
        updated.EnsureSuccessStatusCode();

        var dto = await updated.Content.ReadFromJsonAsync<MailcowSettingsDto>();
        Assert.NotNull(dto);
        Assert.True(dto.ApiKeySet);
        Assert.Equal(30, dto.TimeoutSeconds);
    }

    [Fact]
    public async Task Test_UsesTheStoredKey_AndDoesNotEchoIt()
    {
        var clientMock = new Mock<IMailcowClient>();
        clientMock
            .Setup(x => x.ProbeAsync(
                "https://mail.example.org",
                "stored-key",
                true,
                15,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MailcowProbeResult(true, 200, "ok"));

        using var factory = new ApiTestFactory(services =>
        {
            services.RemoveAll(typeof(IMailcowClient));
            services.AddSingleton(clientMock.Object);
        });

        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", TestAuth.GenerateToken(UserRoles.Admin));

        (await client.PutAsJsonAsync("/api/v1/mailcow/settings", new MailcowSettingsUpdateRequest
        {
            BaseUrl = "https://mail.example.org",
            ApiKey = "stored-key",
            SkipTlsVerify = true,
            TimeoutSeconds = 15,
            Enabled = true,
        })).EnsureSuccessStatusCode();

        var response = await client.PostAsJsonAsync("/api/v1/mailcow/settings/test", new MailcowConnectionTestRequest());
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("stored-key", body, StringComparison.Ordinal);

        var result = JsonSerializer.Deserialize<MailcowConnectionTestDto>(body, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
        });
        Assert.NotNull(result);
        Assert.True(result.Success);
        clientMock.VerifyAll();
    }
}
