using System.ComponentModel.DataAnnotations;

namespace ArchViz.Application.Scenes;

public record AssignVisualizerRequest(
    [Required]
    string VisualizerId);