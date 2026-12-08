namespace GitGudModsListLoader.Services.VersionResolver;

public class ModPackageVersionResolver(IModsListClient client) : IVersionResolver
{
    public string PackageType => "mod-package";

    public IAsyncEnumerable<ModVersionDto> ResolveAsync(long projectId)
    {
        return client.GetProjectReleasesAsync(projectId)
            .Where(release => release.Date.HasValue && release.Id != null)
            .Select(release =>
            {
                var links = release.Links
                    .Where(link => "package".Equals(link.LinkType, StringComparison.Ordinal) && !string.IsNullOrEmpty(link.DirectAssetUrl))
                    .Select(link => link.DirectAssetUrl!)
                    .ToArray();

                return new ModVersionDto(release.TagName!, release.Date!.Value, links);
            });
    }
}
