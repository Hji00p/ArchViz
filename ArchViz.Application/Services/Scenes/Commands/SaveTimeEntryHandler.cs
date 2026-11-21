using ArchViz.Application.Common;
using ArchViz.Application.Orders;
using ArchViz.Domain.Scenes;

namespace ArchViz.Application.Scenes;

/// <summary>
/// The active visualizer adds time while the scene is in progress and may edit own
/// entries until the scene is closed. Every edit keeps the previous values in history.
/// </summary>
public sealed class SaveTimeEntryHandler(
    IOrderRepository orders,
    ISceneRepository scenes,
    ISceneAssignmentRepository assignments,
    ISceneTimeRepository time,
    IUnitOfWork unitOfWork)
{
    public Task<OperationResult<TimeEntryResponse>> AddAsync(
        int sceneId, string userId, TimeEntryInput input, CancellationToken cancellationToken) =>
        SaveAsync(sceneId, entryId: null, userId, input, cancellationToken);

    public Task<OperationResult<TimeEntryResponse>> EditAsync(
        int sceneId, int entryId, string userId, TimeEntryInput input,
        CancellationToken cancellationToken) =>
        SaveAsync(sceneId, entryId, userId, input, cancellationToken);

    private async Task<OperationResult<TimeEntryResponse>> SaveAsync(
        int sceneId, int? entryId, string userId, TimeEntryInput input,
        CancellationToken cancellationToken)
    {
        if (input.WorkDate == default || input.Hours <= 0 ||
            string.IsNullOrWhiteSpace(input.Description))
        {
            return OperationResult<TimeEntryResponse>.Invalid(
                "Provide a work date, positive hours, and a description.");
        }

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);

        var orderId = await scenes.GetOrderIdAsync(sceneId, cancellationToken);
        var order = orderId is null
            ? null
            : await orders.GetForUpdateAsync(orderId.Value, cancellationToken);
        var scene = order is null
            ? null
            : await scenes.GetForUpdateAsync(order.Id, sceneId, cancellationToken);

        if (order is null || scene is null ||
            !await assignments.IsActiveVisualizerAsync(sceneId, userId, cancellationToken))
        {
            return OperationResult<TimeEntryResponse>.NotFound();
        }

        TimeEntry? entry = null;
        if (entryId is int id)
        {
            entry = await time.GetOwnEntryAsync(sceneId, id, userId, cancellationToken);
            if (entry is null)
            {
                return OperationResult<TimeEntryResponse>.NotFound();
            }
        }

        var canAdd = scene.Status == SceneStatus.InProgress;
        var canEdit = scene.Status != SceneStatus.Closed;

        if (!order.IsOpen || (entry is null ? !canAdd : !canEdit))
        {
            return OperationResult<TimeEntryResponse>.Conflict(
                "Time cannot be recorded or edited in the current state.");
        }

        var description = input.Description.Trim();
        if (entry is null)
        {
            entry = new TimeEntry(sceneId, userId, input.WorkDate, input.Hours, description);
            time.Add(entry);
        }
        else if (entry.WorkDate != input.WorkDate || entry.Hours != input.Hours ||
                 entry.Description != description)
        {
            time.AddChange(new TimeEntryChange(entry));
            entry.Revise(input.WorkDate, input.Hours, description);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return OperationResult<TimeEntryResponse>.Success(new TimeEntryResponse(
            entry.Id, entry.UserId, entry.WorkDate, entry.Hours, entry.Description));
    }
}
