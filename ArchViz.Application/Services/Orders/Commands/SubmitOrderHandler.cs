using ArchViz.Application.Common;
using ArchViz.Domain.Orders;

namespace ArchViz.Application.Orders;

/// <summary>A client submits a new order; it waits in the shared queue until a manager claims it.</summary>
public sealed class SubmitOrderHandler(IOrderRepository orders, IUnitOfWork unitOfWork)
{
    public async Task<OperationResult> HandleAsync(
        string title, string description, string clientId, CancellationToken cancellationToken)
    {
        var order = new Order(title, description, clientId);
        orders.Add(order);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return OperationResult.Success(order.Id);
    }
}
