namespace GitGudModsListLoader.Services.VersionResolver;

public class SourceRepositoryVersionResolver(IModsListClient client) : IVersionResolver
{
    public string PackageType => "source-repository";

    public IAsyncEnumerable<ModVersionDto> ResolveAsync(long projectId)
    {
        return client.GetProjectTagsAsync(projectId)
            .Where(tag => tag.Date.HasValue && tag.Commit != null && tag.Name != null)
            .Select(tag =>
                new ModVersionDto(
                    tag.Name!,
                    tag.Date!.Value,
                    [client.GetCommitArchiveUrl(projectId, tag.Commit!).ToString()]));
    }
}
