using GitGudModsListLoader.Models;
using YamlDotNet.RepresentationModel;

namespace GitGudModsListLoader.Services;

public interface IModsListClient
{
    Task<ModProject> GetProjectInfoAsync(long projectId, CancellationToken cancellationToken);
    
    IAsyncEnumerable<ModRelease> GetProjectReleasesAsync(long projectId, CancellationToken cancellationToken = default);
    
    IAsyncEnumerable<ModTag> GetProjectTagsAsync(long projectId, CancellationToken cancellationToken = default);
    
    Task<Dictionary<string, Dictionary<string, string>>> GetModMetadataAsync(long projectId, string path, CancellationToken cancellationToken);
    
    Uri GetCommitArchiveUrl(long projectId, string commit);
    
    Task<YamlStream?> GetYamlAsync(
        long projectId,
        string path,
        string branch = "HEAD",
        CancellationToken cancellationToken = default);
}
