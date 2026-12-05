using ArchViz.Application.Scenes;
using ArchViz.Domain.Orders;

namespace ArchViz.Application.Communication;

/// <summary>
/// Order chat: the client and the current manager.
/// Scene chat: the current manager and the active visualizer; the client is not included.
/// </summary>
public sealed class ChatParticipants(ISceneQueries scenes, ISceneAssignmentRepository assignments)
{
    public async Task<IReadOnlySet<string>> ResolveAsync(
        Order order, int? sceneId, CancellationToken cancellationToken)
    {
        if (sceneId is null)
        {
            return new[] { order.ClientId, order.ManagerId }.OfType<string>().ToHashSet();
        }

        var scene = await scenes.GetByIdAsync(sceneId.Value, cancellationToken);
        if (scene is null || scene.OrderId != order.Id)
        {
            return new HashSet<string>();
        }

        var participants = (await assignments.GetActiveVisualizerIdsAsync(sceneId.Value, cancellationToken))
            .ToHashSet();

        if (order.ManagerId is not null)
        {
            participants.Add(order.ManagerId);
        }

        return participants;
    }
}
