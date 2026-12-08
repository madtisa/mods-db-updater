using GitGudModsListLoader.GitLab;
using Microsoft.Extensions.Options;
using Microsoft.Kiota.Abstractions.Authentication;
using Microsoft.Kiota.Http.HttpClientLibrary;
using static Microsoft.Kiota.Abstractions.Authentication.ApiKeyAuthenticationProvider;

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
        var apiToken = httpContextAccessor.HttpContext?
            .Request.Headers[AuthenticationHeader]
            .FirstOrDefault();

        var authenticationProvider = CreateAuthenticationProvider(apiToken);

        var httpClient = httpClientFactory.CreateClient("GitLab");

        var adapter = new HttpClientRequestAdapter(
            authenticationProvider,
            httpClient: httpClient)
        {
            BaseUrl = options.Value.Host,
        };

        logger.LogInformation(
            "Creating GitLab client ({AuthenticationType})",
            string.IsNullOrWhiteSpace(apiToken) ? "Anonymous" : "Authenticated");

        return new GitLabClient(adapter);
    }

    private static IAuthenticationProvider CreateAuthenticationProvider(string? apiToken) =>
        string.IsNullOrWhiteSpace(apiToken)
            ? new AnonymousAuthenticationProvider()
            : new ApiKeyAuthenticationProvider(
                apiToken,
                "PRIVATE-TOKEN",
                KeyLocation.Header);
}