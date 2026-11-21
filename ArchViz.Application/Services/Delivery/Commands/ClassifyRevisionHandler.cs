using ArchViz.Application.Common;
using ArchViz.Application.Orders;
using ArchViz.Application.Scenes;
using ArchViz.Domain.Scenes;

namespace ArchViz.Application.Delivery;

public sealed class ClassifyRevisionHandler(
    IOrderRepository orders,
    ISceneRepository scenes,
    IDeliveryRepository delivery,
    IUnitOfWork unitOfWork)
{
    public async Task<OperationResult> HandleAsync(
        int orderId, int sceneId, int revisionId, string managerId,
        string classification, string reason, string? requirements,
        CancellationToken cancellationToken)
    {
        var parsed = Parse(classification);
        if (parsed is null ||
            (parsed == RevisionClassification.ScopeChange && string.IsNullOrWhiteSpace(requirements)))
        {
            return OperationResult.Invalid(
                "Choose Correction or ScopeChange and provide updated requirements for ScopeChange.");
        }

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);

        var order = await orders.GetForUpdateAsync(orderId, cancellationToken);
        if (order is null || !order.IsManagedBy(managerId))
        {
            return OperationResult.NotFound();
        }

        var scene = await scenes.GetForUpdateAsync(orderId, sceneId, cancellationToken);
        var revision = await delivery.GetRevisionAsync(sceneId, revisionId, cancellationToken);
        if (scene is null || revision is null)
        {
            return OperationResult.NotFound();
        }

        if (!order.IsOpen || scene.Status != SceneStatus.InProgress ||
            revision.IsInternal || revision.Classification is not null)
        {
            return OperationResult.Conflict("This revision request cannot be classified.");
        }

        int? requirementsRevisionId = null;
        if (parsed == RevisionClassification.ScopeChange)
        {
            // A scope change starts a new requirements version and sends the scene back
            // to assessment. Old requirements, estimates, and time stay in history.
            var versionNumber = await scenes.GetNextRequirementsVersionAsync(sceneId, cancellationToken);
            var requirementsRevision = new SceneRequirementsRevision(
                sceneId, versionNumber, requirements!, managerId);

            scenes.AddRequirementsRevision(requirementsRevision);
            scene.ReopenAssessment();

            // Saved first so that the classification can reference the new ID.
            await unitOfWork.SaveChangesAsync(cancellationToken);
            requirementsRevisionId = requirementsRevision.Id;
        }

        revision.Classify(parsed.Value, managerId, reason, requirementsRevisionId);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return OperationResult.Success();
    }

    private static RevisionClassification? Parse(string? value) =>
        value?.Trim().ToLowerInvariant() switch
        {
            "correction" => RevisionClassification.Correction,
            "scopechange" => RevisionClassification.ScopeChange,
            _ => null
        };
}
