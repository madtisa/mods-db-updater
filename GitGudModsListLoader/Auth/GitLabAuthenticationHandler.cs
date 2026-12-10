using GitGudModsListLoader.GitLab;
using GitGudModsListLoader.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Text.Encodings.Web;

namespace GitGudModsListLoader.Auth;

// TODO: Replace with OAuth 2.0 in future.
public sealed class GitLabAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    GitLabClient client,
    UrlEncoder encoder,
    ModsDbContext context) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    private readonly ModsDbContext _context = context;

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var endpoint = Context.GetEndpoint();

        if (endpoint is null ||
            endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null ||
            endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().Count == 0)
        {
            return AuthenticateResult.NoResult();
        }

        try
        {
            var gitLabUser = await client.Api.V4.User.GetAsync(cancellationToken: Context.RequestAborted);
            if (gitLabUser is null)
            {
                return AuthenticateResult.Fail("GitLab user not found");
            }

            var user = await _context.Users
                .SingleOrDefaultAsync(x => x.ExternalId == gitLabUser.Id, Context.RequestAborted);
            if (user is null)
            {
                return AuthenticateResult.Fail("User not registered");
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new("gitlab_user_id", gitLabUser.Id?.ToString() ?? string.Empty),
                new(ClaimTypes.Name, gitLabUser.Name ?? gitLabUser.Username ?? string.Empty),
                new(ClaimTypes.Role, user.Role.ToString())
            };

            var identity = new ClaimsIdentity(claims, Scheme.Name);

            var principal = new ClaimsPrincipal(identity);

            var ticket = new AuthenticationTicket(principal, Scheme.Name);

            return AuthenticateResult.Success(ticket);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Not authorized");
            return AuthenticateResult.Fail("User is not authorized");
        }
    }
}