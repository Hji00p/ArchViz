namespace ArchViz.Application.Orders;

public sealed class GetOrderRequestsHandler(IOrderWorkflowRepository workflow)
{
    public Task<IReadOnlyList<OrderActionResponse>> HandleAsync(
        string userId, CancellationToken cancellationToken) =>
        workflow.ListForUserAsync(userId, cancellationToken);
}
