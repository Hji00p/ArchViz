using System.ComponentModel.DataAnnotations;

namespace ArchViz.Application.Delivery;

public sealed record RequestRenderChanges([Required, StringLength(2000)] string Comment);

public sealed record ClassifyRevision(
    [Required] string Classification,
    [Required, StringLength(2000)] string Reason,
    [StringLength(10000)] string? Requirements);
