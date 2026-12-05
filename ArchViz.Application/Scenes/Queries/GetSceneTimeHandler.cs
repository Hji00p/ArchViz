using ArchViz.Application.Orders;

namespace ArchViz.Application.Scenes;

public sealed class GetSceneTimeHandler(
    IOrderRepository orders,
    ISceneQueries scenes,
    ISceneAssignmentRepository assignments,
    ISceneTimeRepository time)
{
    /// <summary>Own entries of the active visualizer.</summary>
    public async Task<IReadOnlyList<TimeEntryResponse>?> GetOwnAsync(
        int sceneId, string visualizerId, CancellationToken cancellationToken)
    {
        if (!await assignments.IsActiveVisualizerAsync(sceneId, visualizerId, cancellationToken))
        {
            return null;
        }

        return await time.ListAsync(sceneId, visualizerId, cancellationToken);
    }

    /// <summary>Planned versus actual hours of all visualizers, for the order's manager.</summary>
    public async Task<SceneTimeSummary?> GetSummaryAsync(
        int orderId, int sceneId, string managerId, CancellationToken cancellationToken)
    {
        var order = await orders.GetByIdAsync(orderId, cancellationToken);
        var scene = await scenes.GetByIdAsync(sceneId, cancellationToken);

        if (order is null || scene is null || scene.OrderId != orderId ||
            !order.IsManagedBy(managerId))
        {
            return null;
        }

        var approvedHours = await time.GetApprovedHoursAsync(sceneId, cancellationToken);
        var entries = await time.ListAsync(sceneId, userId: null, cancellationToken);
        var actualHours = entries.Sum(entry => entry.Hours);

        return new SceneTimeSummary(
            approvedHours,
            actualHours,
            IsOverPlan: approvedHours is decimal plan && actualHours > plan,
            entries);
    }
}
