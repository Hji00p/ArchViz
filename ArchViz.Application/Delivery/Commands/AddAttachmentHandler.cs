using ArchViz.Application.Common;
using ArchViz.Application.Communication;
using ArchViz.Application.Orders;
using ArchViz.Domain.Orders;

namespace ArchViz.Application.Delivery;

public sealed class AddAttachmentHandler(
    IOrderRepository orders,
    IDeliveryRepository delivery,
    IFileStorage storage,
    Notifier notifier,
    IUnitOfWork unitOfWork)
{
    public async Task<OperationResult> HandleAsync(
        int orderId, string clientId, FileUpload file, CancellationToken cancellationToken)
    {
        var error = FilePolicy.Validate(FileKind.Attachment, file.FileName, file.Length);
        if (error is not null)
        {
            return OperationResult.Invalid(error);
        }

        // Cheap check before writing a possibly large file to storage.
        var current = await orders.GetByIdAsync(orderId, cancellationToken);
        if (current is null || !current.IsOwnedBy(clientId))
        {
            return OperationResult.NotFound();
        }

        if (!current.IsOpen)
        {
            return OperationResult.Conflict("Files cannot be added to a completed or cancelled order.");
        }

        var result = await DeliveryFiles.StoreThenSaveAsync(storage, file, async storageKey =>
        {
            await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);

            var order = await orders.GetForUpdateAsync(orderId, cancellationToken);
            if (order is null || !order.IsOwnedBy(clientId) || !order.IsOpen)
            {
                return OperationResult.Conflict("The order changed while the file was uploading.");
            }

            var attachment = new Attachment(
                orderId, clientId, file.FileName,
                FilePolicy.TryGetContentType(FileKind.Attachment, file.FileName)!,
                file.Length, storageKey);
            delivery.AddAttachment(attachment);

            notifier.Notify(order.ManagerId, $"New material in order \"{order.Title}\": {file.FileName}", orderId);
            notifier.Stage();
            await unitOfWork.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return OperationResult.Success(attachment.Id);
        }, cancellationToken);

        await notifier.PublishAsync(cancellationToken);
        return result;
    }
}
