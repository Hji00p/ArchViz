using ArchViz.Application.Orders;
using ArchViz.Application.Users;
using ArchViz.Domain.Orders;
using ArchViz.Domain.Scenes;

namespace ArchViz.Application.Scenes;

public sealed class AssignVisualizerHandler(
    IOrderRepository orders,
    ISceneRepository scenes,
    IUserDirectory users)
{
    public async Task<AssignVisualizerResult> HandleAsync(
        int orderId,
        int sceneId,
        string visualizerId,
        string managerId,
        CancellationToken cancellationToken)
    {
        var order = await orders.GetByIdAsync(
            orderId, cancellationToken);

        if (order is null || order.ManagerId != managerId)
        {
            return new(AssignVisualizerStatus.NotFound);
        }

        var scene = await scenes.GetByIdAsync(
            sceneId, cancellationToken);

        if (scene is null || scene.OrderId != orderId)
        {
            return new(AssignVisualizerStatus.NotFound);
        }

        if (order.Status != OrderStatus.InPlanning ||
            scene.Status != SceneStatus.AwaitingAssessment)
        {
            return new(AssignVisualizerStatus.InvalidState);
        }

        if (!await users.IsInRoleAsync(visualizerId, "Visualizer"))
        {
            return new(AssignVisualizerStatus.InvalidVisualizer);
        }

        if (await scenes.HasActiveAssignmentAsync(
            sceneId, cancellationToken))
        {
            return new(AssignVisualizerStatus.AlreadyAssigned);
        }

        var assignment = new SceneAssignment(sceneId, visualizerId);

        var assignmentId = await scenes.AddAssignmentAsync(
            assignment, managerId, cancellationToken);

        if (assignmentId is null)
        {
            return new(await scenes.HasActiveAssignmentAsync(sceneId, cancellationToken)
                ? AssignVisualizerStatus.AlreadyAssigned
                : AssignVisualizerStatus.InvalidState);
        }

        return new(
            AssignVisualizerStatus.Success,
            assignmentId);
    }
}