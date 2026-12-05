using System.ComponentModel.DataAnnotations;

namespace ArchViz.Application.Orders;

public sealed record RequestOrderTransfer(
    [Required] string TargetManagerId, [Required, StringLength(2000)] string Reason);

public sealed record RequestOrderCancellation([Required, StringLength(2000)] string Reason);

public sealed record DecideOrderRequest([Required] bool? Accept);

public sealed record ReassignScene(
    [Required] string VisualizerId, [Required, StringLength(2000)] string Reason);
