using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Nelsar.Axia.Application.Interfaces;
using Nelsar.Axia.Application.Resources;
using Nelsar.Axia.Domain.Exceptions;

namespace Nelsar.Axia.Infrastructure.Mailcow;

/// <summary>
/// Talks to Mailcow with <c>X-API-Key</c>. Alias writes often answer HTTP 200 with
/// <c>type: danger</c>, so the body is read as well as the status.
/// </summary>
internal sealed class MailcowApiClient : IMailcowClient
{
    public async Task<MailcowProbeResult> ProbeAsync(
        string baseUrl,
        string apiKey,
        bool skipTlsVerify,
        int timeoutSeconds,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await SendAsync(
                HttpMethod.Get,
                baseUrl,
                apiKey,
                skipTlsVerify,
                timeoutSeconds,
                "/api/v1/get/status/containers",
                content: null,
                cancellationToken);

            var status = (int)response.StatusCode;

            if (response.IsSuccessStatusCode)
                return new MailcowProbeResult(true, status, ApplicationMessages.MailcowProbeSucceeded());

            if (status is 401 or 403)
                return new MailcowProbeResult(false, status, ApplicationMessages.MailcowProbeUnauthorized());

            return new MailcowProbeResult(false, status, ApplicationMessages.MailcowProbeHttpFailed(status));
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new MailcowProbeResult(false, null, ApplicationMessages.MailcowProbeTimedOut());
        }
        catch (HttpRequestException)
        {
            return new MailcowProbeResult(false, null, ApplicationMessages.MailcowProbeUnreachable());
        }
    }

    public async Task<IReadOnlyList<MailcowAlias>> ListAliasesAsync(
        string baseUrl,
        string apiKey,
        bool skipTlsVerify,
        int timeoutSeconds,
        CancellationToken cancellationToken = default)
    {
        var body = await SendAliasRequestAsync(
            HttpMethod.Get,
            baseUrl,
            apiKey,
            skipTlsVerify,
            timeoutSeconds,
            "/api/v1/get/alias/all",
            content: null,
            cancellationToken);

        return ParseAliases(body);
    }

    public async Task AddAliasAsync(
        string baseUrl,
        string apiKey,
        bool skipTlsVerify,
        int timeoutSeconds,
        string address,
        string gotoMailbox,
        CancellationToken cancellationToken = default)
    {
        var payload = JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["active"] = "1",
            ["address"] = address,
            ["goto"] = gotoMailbox,
            ["sogo_visible"] = "1",
        });

        var body = await SendAliasRequestAsync(
            HttpMethod.Post,
            baseUrl,
            apiKey,
            skipTlsVerify,
            timeoutSeconds,
            "/api/v1/add/alias",
            payload,
            cancellationToken);

        EnsureMailcowAccepted(body);
    }

    public async Task DeleteAliasesAsync(
        string baseUrl,
        string apiKey,
        bool skipTlsVerify,
        int timeoutSeconds,
        IReadOnlyList<string> ids,
        CancellationToken cancellationToken = default)
    {
        if (ids.Count == 0)
            return;

        var body = await SendAliasRequestAsync(
            HttpMethod.Post,
            baseUrl,
            apiKey,
            skipTlsVerify,
            timeoutSeconds,
            "/api/v1/delete/alias",
            JsonSerializer.Serialize(ids),
            cancellationToken);

        EnsureMailcowAccepted(body);
    }

    public async Task RequestIdentitySyncAsync(
        string baseUrl,
        string apiKey,
        bool skipTlsVerify,
        int timeoutSeconds,
        CancellationToken cancellationToken = default)
    {
        var payload = JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["attr"] = new Dictionary<string, string> { ["mode"] = "run" },
        });

        var body = await SendSyncRequestAsync(
            HttpMethod.Post,
            baseUrl,
            apiKey,
            skipTlsVerify,
            timeoutSeconds,
            "/api/v1/edit/identity-provider-sync",
            payload,
            cancellationToken);

        EnsureMailcowAccepted(body, sync: true);
    }

    public async Task<bool> MailboxExistsAsync(
        string baseUrl,
        string apiKey,
        bool skipTlsVerify,
        int timeoutSeconds,
        string address,
        CancellationToken cancellationToken = default)
    {
        var body = await SendSyncRequestAsync(
            HttpMethod.Get,
            baseUrl,
            apiKey,
            skipTlsVerify,
            timeoutSeconds,
            $"/api/v1/get/mailbox/{Uri.EscapeDataString(address)}",
            content: null,
            cancellationToken);

        if (string.IsNullOrWhiteSpace(body) || body.Trim() is "{}" or "[]")
            return false;

        using var document = JsonDocument.Parse(body);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
            return false;

        if (root.TryGetProperty("username", out var username)
            && string.Equals(username.GetString(), address, StringComparison.OrdinalIgnoreCase))
            return true;

        return root.TryGetProperty("name", out _) || root.TryGetProperty("quota", out _);
    }

    private static async Task<string> SendSyncRequestAsync(
        HttpMethod method,
        string baseUrl,
        string apiKey,
        bool skipTlsVerify,
        int timeoutSeconds,
        string path,
        string? content,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await SendAsync(
                method, baseUrl, apiKey, skipTlsVerify, timeoutSeconds, path, content, cancellationToken);

            var status = (int)response.StatusCode;
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            if (status is 401 or 403)
                throw new DomainValidationException(ApplicationMessages.MailcowSyncUnauthorized());

            if (!response.IsSuccessStatusCode)
                throw new DomainValidationException(ApplicationMessages.MailcowSyncHttpFailed(status));

            return body;
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new DomainValidationException(ApplicationMessages.MailcowSyncTimedOut());
        }
        catch (HttpRequestException)
        {
            throw new DomainValidationException(ApplicationMessages.MailcowSyncUnreachable());
        }
    }

    private static async Task<string> SendAliasRequestAsync(
        HttpMethod method,
        string baseUrl,
        string apiKey,
        bool skipTlsVerify,
        int timeoutSeconds,
        string path,
        string? content,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await SendAsync(
                method, baseUrl, apiKey, skipTlsVerify, timeoutSeconds, path, content, cancellationToken);

            var status = (int)response.StatusCode;
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            if (status is 401 or 403)
                throw new DomainValidationException(ApplicationMessages.MailcowAliasUnauthorized());

            if (!response.IsSuccessStatusCode)
                throw new DomainValidationException(ApplicationMessages.MailcowAliasHttpFailed(status));

            return body;
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new DomainValidationException(ApplicationMessages.MailcowAliasTimedOut());
        }
        catch (HttpRequestException)
        {
            throw new DomainValidationException(ApplicationMessages.MailcowAliasUnreachable());
        }
    }

    private static async Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string baseUrl,
        string apiKey,
        bool skipTlsVerify,
        int timeoutSeconds,
        string path,
        string? content,
        CancellationToken cancellationToken)
    {
        var handler = new HttpClientHandler();
        if (skipTlsVerify)
            handler.ServerCertificateCustomValidationCallback =
                HttpClientHandler.DangerousAcceptAnyServerCertificateValidator;

        var client = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(timeoutSeconds),
        };

        var request = new HttpRequestMessage(method, $"{baseUrl.TrimEnd('/')}{path}");
        request.Headers.TryAddWithoutValidation("X-API-Key", apiKey);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        if (content is not null)
            request.Content = new StringContent(content, Encoding.UTF8, "application/json");

        try
        {
            return await client.SendAsync(request, cancellationToken);
        }
        finally
        {
            request.Dispose();
            client.Dispose();
        }
    }

    private static IReadOnlyList<MailcowAlias> ParseAliases(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
            return [];

        using var document = JsonDocument.Parse(body);
        var root = document.RootElement;

        if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("type", out _))
        {
            EnsureMailcowAccepted(body);
            return [];
        }

        var aliases = new List<MailcowAlias>();

        if (root.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in root.EnumerateArray())
                TryAddAlias(aliases, item);
        }
        else if (root.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in root.EnumerateObject())
                TryAddAlias(aliases, property.Value, property.Name);
        }

        return aliases;
    }

    private static void TryAddAlias(List<MailcowAlias> aliases, JsonElement item, string? fallbackId = null)
    {
        if (item.ValueKind != JsonValueKind.Object)
            return;

        var id = ReadString(item, "id") ?? fallbackId;
        var address = ReadString(item, "address");
        var gotoMailbox = ReadString(item, "goto") ?? string.Empty;
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(address))
            return;

        aliases.Add(new MailcowAlias(id, address.Trim().ToLowerInvariant(), gotoMailbox, IsActive(item)));
    }

    private static bool IsActive(JsonElement item)
    {
        if (!item.TryGetProperty("active", out var active))
            return true;

        return active.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.Number => active.GetInt32() != 0,
            JsonValueKind.String => active.GetString() is not ("0" or "false" or "False"),
            _ => true,
        };
    }

    private static string? ReadString(JsonElement item, string name)
    {
        if (!item.TryGetProperty(name, out var value))
            return null;

        return value.ValueKind switch
        {
            JsonValueKind.String => value.GetString(),
            JsonValueKind.Number => value.GetRawText(),
            _ => null,
        };
    }

    private static void EnsureMailcowAccepted(string body, bool sync = false)
    {
        if (string.IsNullOrWhiteSpace(body))
            return;

        using var document = JsonDocument.Parse(body);
        var root = document.RootElement;

        if (root.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in root.EnumerateArray())
                ThrowIfDanger(item, sync);
            return;
        }

        ThrowIfDanger(root, sync);
    }

    private static void ThrowIfDanger(JsonElement item, bool sync)
    {
        if (item.ValueKind != JsonValueKind.Object)
            return;

        if (!item.TryGetProperty("type", out var type))
            return;

        var kind = type.GetString();
        if (!string.Equals(kind, "danger", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(kind, "error", StringComparison.OrdinalIgnoreCase))
            return;

        throw new DomainValidationException(
            sync ? ApplicationMessages.MailcowSyncRejected() : ApplicationMessages.MailcowAliasRejected());
    }
}
