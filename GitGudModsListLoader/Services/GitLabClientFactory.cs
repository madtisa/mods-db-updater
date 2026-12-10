using GitGudModsListLoader.GitLab;
using Microsoft.Extensions.Options;
using Microsoft.Kiota.Abstractions.Authentication;
using Microsoft.Kiota.Http.HttpClientLibrary;
using Microsoft.Net.Http.Headers;

namespace GitGudModsListLoader.Services;

public sealed class GitLabClientFactory(
    IHttpClientFactory httpClientFactory,
    IHttpContextAccessor httpContextAccessor,
    IOptions<GitLabOptions> options,
    ILogger<GitLabClientFactory> logger)
{
    public const string AuthenticationHeader = "X-GitLab-Token";

    public GitLabClient Create()
    {
        var httpClient = httpClientFactory.CreateClient("GitLab");

        var apiToken = ExtractGitLabToken();

        IAuthenticationProvider authenticationProvider = apiToken is null
            ? new AnonymousAuthenticationProvider()
            : new ApiKeyAuthenticationProvider(
                $"Bearer {apiToken}",
                HeaderNames.Authorization,
                ApiKeyAuthenticationProvider.KeyLocation.Header);

        var adapter = new HttpClientRequestAdapter(authenticationProvider, httpClient: httpClient)
        {
            BaseUrl = options.Value.Host,
        };

        return new GitLabClient(adapter);
    }

    private string? ExtractGitLabToken()
    {
        var headers = httpContextAccessor.HttpContext?.Request.Headers;

        var apiToken = headers?[AuthenticationHeader].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(apiToken))
        {
            logger.LogInformation("Authentication type: Token");

            return apiToken;
        }

        logger.LogInformation("Authentication type: Anonymous");
        return null;
    }
}
