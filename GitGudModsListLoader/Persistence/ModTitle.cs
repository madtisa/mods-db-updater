using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace GitGudModsListLoader.Persistence;

[Index(nameof(Title), IsUnique = true)]
public class ModTitle
{
    public int Id { get; set; }

    [MaxLength(200)]
    public required string Title { get; set; }

    public int ModId { get; set; }

    public Mod Mod { get; set; } = null!;
}
