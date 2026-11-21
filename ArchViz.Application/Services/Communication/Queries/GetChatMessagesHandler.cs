using ArchViz.Application.Orders;

namespace ArchViz.Application.Communication;

public sealed class GetChatMessagesHandler(
    IOrderRepository orders,
    ChatParticipants chatParticipants,
    ICommunicationRepository communication)
{
    public const int PageSize = 50;

    /// <summary>Returns the newest messages older than beforeId, or null when the chat is not visible.</summary>
    public async Task<IReadOnlyList<ChatMessageResponse>?> HandleAsync(
        int orderId, int? sceneId, string userId, int? beforeId,
        CancellationToken cancellationToken)
    {
        var order = await orders.GetByIdAsync(orderId, cancellationToken);
        if (order is null)
        {
            return null;
        }

        var participants = await chatParticipants.ResolveAsync(order, sceneId, cancellationToken);
        if (!participants.Contains(userId))
        {
            return null;
        }

        return await communication.ListMessagesAsync(
            orderId, sceneId, beforeId, PageSize, cancellationToken);
    }
}
