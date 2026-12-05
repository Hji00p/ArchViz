using System.ComponentModel.DataAnnotations;

namespace ArchViz.Application.Scenes;

public sealed record TimeEntryInput(
    DateOnly WorkDate,
    decimal Hours,
    [Required] string Description);
