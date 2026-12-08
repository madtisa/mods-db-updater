using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace GitGudModsListLoader.Persistence;

[Index(nameof(ModId), nameof(Version), IsUnique = true)]
public class ModVersion
{
    public int Id { get; set; }

    [MaxLength(200)]
    public required string Version { get; set; }

    public required DateTime CreatedAt { get; set; }

    public required string[] Urls { get; set; }

    public int ModId { get; set; }

    public Mod Mod { get; set; } = null!;
}
