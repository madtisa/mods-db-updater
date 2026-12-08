using GitGudModsListLoader.GitLab;
using GitGudModsListLoader.Models;
using SharpConfig;
using System.Runtime.CompilerServices;
using YamlDotNet.RepresentationModel;

namespace GitGudModsListLoader.Services;

public partial class ModsListClient(
    ILogger<ModsListClient> logger,
    GitLabClient client) : IModsListClient
{
    public async Task<ModProject> GetProjectInfoAsync(long projectId, CancellationToken cancellationToken)
    {
        var projectDetails = await client.Api.V4
            .Projects[projectId.ToString()]
            .GetAsync(cancellationToken: cancellationToken)
            ?? throw new ArgumentException($"Project {projectId} not found");

        return new () {
            WebUrl = projectDetails.WebUrl ?? string.Empty,
            AvatarUrl = projectDetails.AvatarUrl,
            StarCount = projectDetails.StarCount ?? 0,
            ReadmeUrl = projectDetails.ReadmeUrl,
            Owner = projectDetails.Owner?.Name,
        };
    }

    public async Task<Dictionary<string, Dictionary<string, string>>> GetModMetadataAsync(long projectId, string path, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("Argument is empty", nameof(path));
        }

        if (path[0] == '/')
        {
            path = path[1..];
        }

        using var metadataFileStream = await client.Api.V4
            .Projects[projectId.ToString()]
            .Repository
            .Files[path]
            .Raw
            .GetAsync(config =>
            {
                config.QueryParameters.Ref = "HEAD";
                config.QueryParameters.Lfs = true;
            }, cancellationToken)
            ?? throw new InvalidOperationException("Metadata file not found");

        LogMetadataDownloaded(logger, path, projectId);

        Configuration? metadata = Configuration.LoadFromStream(metadataFileStream);

        return metadata.ToDictionary(
            section => section.Name,
            section => section.ToDictionary(
                keyData => keyData.Name,
                keyData => keyData.RawValue));
    }

    public async IAsyncEnumerable<ModRelease> GetProjectReleasesAsync(long projectId, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        const int pageSize = 100;

        for (var page = 1; ; page++)
        {
            var releases = await client.Api.V4
                .Projects[projectId.ToString()]
                .Releases
                .GetAsync(config =>
                {
                    config.QueryParameters.Page = page;
                    config.QueryParameters.PerPage = pageSize;
                }, cancellationToken);

            if (releases is null || releases.Count == 0)
                yield break;

            foreach (var release in releases)
            {
                yield return new(
                    release.Commit?.Id,
                    release.Commit?.CommittedDate?.UtcDateTime,
                    release.TagName,
                    release.Assets?.Links?
                        .Select(link => new ModReleaseLink(link.LinkType, link.DirectAssetUrl))
                        .ToList()
                        ?? []
                );
            }

            if (releases.Count < pageSize)
                yield break;
        }
    }

    public async IAsyncEnumerable<ModTag> GetProjectTagsAsync(long projectId, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        const int pageSize = 100;

        for (var page = 1; ; page++)
        {
            var tags = await client.Api.V4
                .Projects[projectId.ToString()]
                .Repository
                .Tags
                .GetAsync(config =>
                {
                    config.QueryParameters.Page = page;
                    config.QueryParameters.PerPage = pageSize;
                }, cancellationToken);

            if (tags is null || tags.Count == 0)
                yield break;

            foreach (var tag in tags)
            {
                yield return new(
                    tag.Commit?.Id,
                    tag.Commit?.CommittedDate?.UtcDateTime,
                    tag.Name
                );
            }

            if (tags.Count < pageSize)
                yield break;
        }
    }

    public Uri GetCommitArchiveUrl(long projectId, string commit) =>
        client.Api.V4.Projects[projectId.ToString()].Repository.Archive.ToGetRequestInformation(config => config.QueryParameters.Sha = commit).URI;

    public async Task<YamlStream?> GetYamlAsync(
        long projectId,
        string path,
        string branch = "HEAD",
        CancellationToken cancellationToken = default)
    {
        Stream fileStream;
        try
        {
            fileStream = await client.Api.V4
                .Projects[projectId.ToString()]
                .Repository
                .Files[path]
                .Raw
                .GetAsync(config =>
                {
                    config.QueryParameters.Ref = branch;
                    config.QueryParameters.Lfs = true;
                }, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogInformation(ex, "Yaml file not found in {ProjectId} by {Path}", projectId, path);
            return null;
        }
        
        if (fileStream is null)
        {
            return null;
        }

        var yamlStream = new YamlStream();
        yamlStream.Load(new StreamReader(fileStream));

        return yamlStream;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Downloaded metadata file {MetadataPath} for project {ProjectId}")]
    private static partial void LogMetadataDownloaded(ILogger logger, string metadataPath, long projectId);
}
