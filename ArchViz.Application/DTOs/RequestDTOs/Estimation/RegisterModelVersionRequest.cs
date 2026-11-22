using System.ComponentModel.DataAnnotations;

namespace ArchViz.Application.Estimation;

/// <param name="ModelPath">Path of the ZIP relative to the API output folder, for example Models/ArchVizHoursModel.zip.</param>
public sealed record RegisterModelVersionRequest(
    [Required, StringLength(100)] string Version,
    [Required] DateTimeOffset? TrainedAt,
    [Range(0, double.MaxValue)] double Mae,
    [Range(0, double.MaxValue)] double Rmse,
    [Required, StringLength(500)] string ModelPath);
