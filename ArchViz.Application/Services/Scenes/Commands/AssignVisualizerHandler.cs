using ArchViz.Application.Common;
using ArchViz.Application.Communication;
using ArchViz.Application.Orders;
using ArchViz.Application.Users;
using ArchViz.Domain.Scenes;

namespace ArchViz.Application.Scenes;

/// <summary>
/// First assignment of a visualizer while the scene waits for assessment.
/// Replacing a visualizer later is <see cref="ReassignVisualizerHandler"/>.
/// </summary>
public sealed class AssignVisualizerHandler(
    IOrderRepository orders,
    ISceneRepository scenes,
    ISceneAssignmentRepository assignments,
    IUserDirectory users,
    Notifier notifier,
    IUnitOfWork unitOfWork)
{
    public async Task<OperationResult> HandleAsync(
        int orderId, int sceneId, string visualizerId, string managerId,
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

        if (!order.IsActive || scene.Status != SceneStatus.AwaitingAssessment)
        {
            return OperationResult.Conflict("A visualizer can be assigned only while the scene awaits assessment.");
        }

        if (!await users.IsInRoleAsync(visualizerId, Roles.Visualizer))
        {
            return OperationResult.Invalid("The user must have the Visualizer role.");
        }

        if (await assignments.GetActiveAsync(sceneId, cancellationToken) is not null)
        {
            return OperationResult.Conflict("The scene already has an active visualizer. Use reassign instead.");
        }

        var assignment = new SceneAssignment(sceneId, visualizerId);
        assignments.Add(assignment);
        notifier.Notify(visualizerId, $"You were assigned to scene \"{scene.Name}\"", orderId, sceneId);
        notifier.Stage();
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await notifier.PublishAsync(cancellationToken);

        return OperationResult.Success(assignment.Id);
    }
}
