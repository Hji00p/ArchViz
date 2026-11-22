using ArchViz.Application.Common;
using ArchViz.Application.Orders;
using ArchViz.Domain.Scenes;

namespace ArchViz.Application.Scenes;

/// <summary>The manager splits an order into scenes, also after work has started.</summary>
public sealed class CreateSceneHandler(
    IOrderRepository orders,
    ISceneRepository scenes,
    IUnitOfWork unitOfWork)
{
    public async Task<OperationResult> HandleAsync(
        int orderId, string name, string managerId, CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);

        var order = await orders.GetForUpdateAsync(orderId, cancellationToken);
        if (order is null || !order.IsManagedBy(managerId))
        {
            return OperationResult.NotFound();
        }

        if (!order.IsActive)
        {
            return OperationResult.Conflict("Scenes can be added only to an order in planning or in progress.");
        }

        var scene = new Scene(orderId, name);
        scenes.Add(scene);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return OperationResult.Success(scene.Id);
    }
}
