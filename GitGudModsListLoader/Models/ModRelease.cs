namespace GitGudModsListLoader.Models;

public record ModRelease(string? Id, DateTime? Date, string? TagName, IReadOnlyCollection<ModReleaseLink> Links);

public record ModReleaseLink(string? LinkType, string? DirectAssetUrl);
