using System.ComponentModel.DataAnnotations;

namespace ArchViz.Application.Scenes;

public record AddSceneRequirementsRequest(
    [Required]
    [StringLength(10000)]
    string Requirements);