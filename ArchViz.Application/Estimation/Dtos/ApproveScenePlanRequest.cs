using System.ComponentModel.DataAnnotations;

namespace ArchViz.Application.Estimation;

public record ApproveScenePlanRequest(
    [Range(1, int.MaxValue)] int PredictionId,
    decimal ApprovedHours,
    string? AdjustmentReason = null);