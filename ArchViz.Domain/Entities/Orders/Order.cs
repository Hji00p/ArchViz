using ArchViz.Domain.Common;

namespace ArchViz.Domain.Orders;

public sealed class Order
{
    public int Id { get; private set; }
    public string Title { get; private set; }
    public string Description { get; private set; }
    public OrderStatus Status { get; private set; } = OrderStatus.Submitted;
    public string? ManagerId { get; private set; }
    public string? ClientId { get; private set; }



    public Order(
    string title,
    string description,
    string clientId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        ArgumentException.ThrowIfNullOrWhiteSpace(clientId);

        var trimmedTitle = title.Trim();

        if (trimmedTitle.Length > 200)
        {
            throw new ArgumentException(
                "Order title must not exceed 200 characters.",
                nameof(title));
        }

        Title = trimmedTitle;
        Description = description.Trim();
        ClientId = clientId;
    }



    public void Claim(string managerId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(managerId);

        if (Status != OrderStatus.Submitted || ManagerId is not null)
        {
            throw new DomainException(
                "The order is not available to claim.");
        }

        ManagerId = managerId;
        Status = OrderStatus.InPlanning;
    }

    /// <summary>
    /// Called when a visualizer starts any scene: the order moves from planning to work.
    /// Later starts keep the order in progress. Planning stays allowed in both statuses,
    /// so new scenes and re-planning after a scope change remain possible.
    /// </summary>
    public void StartWork()
    {
        if (!IsActive)
        {
            throw new DomainException("Work can start only in an active order.");
        }

        Status = OrderStatus.InProgress;
    }

    public DateTimeOffset? CompletedAt { get; private set; }

    /// <summary>The order still accepts work, files, and messages.</summary>
    public bool IsOpen => Status is not (OrderStatus.Completed or OrderStatus.Cancelled);

    /// <summary>The order has a manager and is being planned or executed.</summary>
    public bool IsActive => Status is OrderStatus.InPlanning or OrderStatus.InProgress;

    public bool IsOwnedBy(string userId) => ClientId == userId;

    public bool IsManagedBy(string userId) => ManagerId is not null && ManagerId == userId;

    public void Complete()
    {
        if (Status is not (OrderStatus.InPlanning or OrderStatus.InProgress))
        {
            throw new DomainException("Only an active order can be completed.");
        }

        Status = OrderStatus.Completed;
        CompletedAt = DateTimeOffset.UtcNow;
    }

    public void TransferTo(string managerId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(managerId);
        if (Status is not (OrderStatus.InPlanning or OrderStatus.InProgress))
        {
            throw new DomainException("Only an active order can be transferred.");
        }

        ManagerId = managerId;
    }

    public void Cancel()
    {
        if (Status is OrderStatus.Cancelled or OrderStatus.Completed)
        {
            throw new DomainException("The order cannot be cancelled.");
        }

        Status = OrderStatus.Cancelled;
    }

    private Order()
    {
        Title = string.Empty;
        Description = string.Empty;
    }
}