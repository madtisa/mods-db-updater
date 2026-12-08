namespace GitGudModsListLoader.Models
{
    public class ModProject
    {
        public string? AvatarUrl { get; init; }
        
        public string? WebUrl { get; init; }
        
        public int StarCount { get; init; }
        public string? ReadmeUrl { get; init; }
        public string? Owner { get; internal set; }
    }
}
