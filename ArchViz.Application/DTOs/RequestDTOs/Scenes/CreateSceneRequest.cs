using System.ComponentModel.DataAnnotations;

namespace ArchViz.Application.Scenes;

public record CreateSceneRequest(
    [Required]
    [StringLength(200)]
    string Name);