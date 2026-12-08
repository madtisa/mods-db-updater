namespace GitGudModsListLoader.Services.VersionResolver;

public class SourcePackageVersionResolver(IModsListClient client) : IVersionResolver
{
    public string PackageType => "source-package";

    public IAsyncEnumerable<ModVersionDto> ResolveAsync(long projectId)
    {
        return client.GetProjectReleasesAsync(projectId)
            .Where(release => release.Date.HasValue && release.Id != null && release.TagName != null)
            .Select(release =>
                new ModVersionDto(
                    release.TagName!,
                    release.Date!.Value,
                    [client.GetCommitArchiveUrl(projectId, release.Id!).ToString()]));
    }
}
