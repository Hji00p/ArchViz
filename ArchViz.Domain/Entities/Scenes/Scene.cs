using ArchViz.Domain.Common;

namespace ArchViz.Domain.Scenes;

public sealed class Scene
{
    public int Id { get; private set; }
    public int OrderId { get; private set; }
    public string Name { get; private set; }
    public SceneStatus Status { get; private set; } = SceneStatus.AwaitingAssessment;

    public string? ClosedById { get; private set; }
    public DateTimeOffset? ClosedAt { get; private set; }

    public string? CancelledById { get; private set; }
    public DateTimeOffset? CancelledAt { get; private set; }
    public string? CancellationReason { get; private set; }

    private Scene()
    {
        Name = string.Empty;
    }

    public Scene(int orderId, string name)
    {
        if (orderId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(orderId),
                "Order ID must be greater than zero.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var trimmedName = name.Trim();

        if (trimmedName.Length > 200)
        {
            throw new ArgumentException(
                "Scene name must not exceed 200 characters.",
                nameof(name));
        }

        OrderId = orderId;
        Name = trimmedName;
    }

    /// <summary>Closed and cancelled scenes accept no more work.</summary>
    public bool IsFinished => Status is SceneStatus.Closed or SceneStatus.Cancelled;

    public void SubmitAssessment() =>
        Move(SceneStatus.AwaitingAssessment, SceneStatus.AwaitingPlanApproval);

    public void ApprovePlan() => Move(SceneStatus.AwaitingPlanApproval, SceneStatus.Ready);

    public void StartWork() => Move(SceneStatus.Ready, SceneStatus.InProgress);

    public void SubmitRender() => Move(SceneStatus.InProgress, SceneStatus.InternalReview);

    public void PublishRender() => Move(SceneStatus.InternalReview, SceneStatus.ClientReview);

    public void ReturnFromInternalReview() => Move(SceneStatus.InternalReview, SceneStatus.InProgress);

    public void AcceptRender() => Move(SceneStatus.ClientReview, SceneStatus.ClientAccepted);

    public void ReturnFromClientReview() => Move(SceneStatus.ClientReview, SceneStatus.InProgress);

    public void ReopenAssessment() => Move(SceneStatus.InProgress, SceneStatus.AwaitingAssessment);

    public void Close(string managerId)
    {
        Move(SceneStatus.ClientAccepted, SceneStatus.Closed);
        ClosedById = managerId;
        ClosedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>
    /// Removes the scene from the order at any stage before it is finished.
    /// Requirements, estimates, time, and renders stay in history.
    /// </summary>
    public void Cancel(string managerId, string reason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(managerId);
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);

        if (IsFinished)
        {
            throw new DomainException("A closed or cancelled scene cannot be cancelled.");
        }

        Status = SceneStatus.Cancelled;
        CancelledById = managerId;
        CancelledAt = DateTimeOffset.UtcNow;
        CancellationReason = reason.Trim();
    }

    private void Move(SceneStatus expected, SceneStatus next)
    {
        if (Status != expected)
        {
            throw new DomainException(
                $"The scene must be {expected} for this action, but it is {Status}.");
        }

        Status = next;
    }
}
