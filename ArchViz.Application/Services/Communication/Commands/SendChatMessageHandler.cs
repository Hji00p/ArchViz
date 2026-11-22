using ArchViz.Application.Common;
using ArchViz.Application.Orders;
using ArchViz.Domain.Communication;

namespace ArchViz.Application.Communication;

/// <summary>Saves a message and notifies every other participant of the chat.</summary>
public sealed class SendChatMessageHandler(
    IOrderRepository orders,
    ChatParticipants chatParticipants,
    ICommunicationRepository communication,
    Notifier notifier,
    IUnitOfWork unitOfWork)
{
    public async Task<OperationResult> HandleAsync(
        int orderId, int? sceneId, string userId, string content,
        CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);

        var order = await orders.GetForUpdateAsync(orderId, cancellationToken);
        if (order is null)
        {
            return OperationResult.NotFound();
        }

        var participants = await chatParticipants.ResolveAsync(order, sceneId, cancellationToken);
        if (!participants.Contains(userId))
        {
            return OperationResult.NotFound();
        }

        if (!order.IsOpen)
        {
            return OperationResult.Conflict("This conversation is read-only.");
        }

        var message = new ChatMessage(orderId, sceneId, userId, content);
        communication.AddMessage(message);
        notifier.Notify(
            participants.Where(participantId => participantId != userId),
            sceneId is null ? "New message in the order chat" : "New message in the scene chat",
            orderId, sceneId);
        notifier.Stage();

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await notifier.PublishAsync(cancellationToken);

        return OperationResult.Success(message.Id);
    }
}
