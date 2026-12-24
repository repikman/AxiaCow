namespace Nelsar.Axia.Contracts.Responses;

/// <summary>
/// What the sign-in screen may offer before anyone has authenticated.
/// The console reads this so the Register tab is shown only when the API will actually
/// accept <c>POST /api/v1/auth/register</c>.
/// </summary>
public class AuthOptionsResponse
{
    /// <summary>
    /// Whether an unauthenticated caller may create a directory account.
    /// False unless a deployment sets <c>Auth:AllowSelfRegistration</c>.
    /// </summary>
    public bool AllowSelfRegistration { get; set; }
}
