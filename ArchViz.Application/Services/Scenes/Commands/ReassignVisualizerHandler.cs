using ArchViz.Application.Communication;
using ArchViz.Application.Common;
using ArchViz.Application.Orders;
using ArchViz.Application.Users;
using ArchViz.Domain.Scenes;

namespace ArchViz.Application.Scenes;

/// <summary>
/// Ends the current assignment and creates a new one. The previous visualizer's
/// time entries and renders stay in history.
/// </summary>
public sealed class ReassignVisualizerHandler(
    IOrderRepository orders,
    ISceneRepository scenes,
    ISceneAssignmentRepository assignments,
    IUserDirectory users,
    Notifier notifier,
    IUnitOfWork unitOfWork)
{
    public async Task<OperationResult> HandleAsync(
        int orderId, int sceneId, string managerId, string visualizerId, string reason,
        CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);

        var order = await orders.GetForUpdateAsync(orderId, cancellationToken);
        if (order is null || !order.IsManagedBy(managerId))
        {
            return OperationResult.NotFound();
        }

        var scene = await scenes.GetForUpdateAsync(orderId, sceneId, cancellationToken);
        if (scene is null)
        {
            return OperationResult.NotFound();
        }

        if (!order.IsOpen || scene.IsFinished || scene.Status == SceneStatus.ClientAccepted)
        {
            return OperationResult.Conflict("The scene can no longer be reassigned.");
        }

        if (!await users.IsInRoleAsync(visualizerId, "Visualizer"))
        {
            return OperationResult.Conflict("The target user is not a visualizer.");
        }

        var previous = await assignments.GetActiveAsync(sceneId, cancellationToken);
        if (previous is null || previous.VisualizerId == visualizerId)
        {
            return OperationResult.Conflict("The scene has no other active visualizer to replace.");
        }

        previous.End(managerId, reason);

        // The unique index allows one active assignment per scene,
        // so the old one must be ended in the database first.
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var assignment = new SceneAssignment(sceneId, visualizerId);
        assignments.Add(assignment);

        notifier.Notify(visualizerId, $"You were assigned to scene \"{scene.Name}\"", orderId, sceneId);
        notifier.Notify(previous.VisualizerId, $"You were removed from scene \"{scene.Name}\"", orderId, sceneId);
        notifier.Stage();
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        await notifier.PublishAsync(cancellationToken);

        return OperationResult.Success(assignment.Id);
    }
}
