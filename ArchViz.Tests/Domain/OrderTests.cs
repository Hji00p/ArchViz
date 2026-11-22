using ArchViz.Domain.Common;
using ArchViz.Domain.Orders;

namespace ArchViz.Tests.Domain;

public sealed class OrderTests
{
    private static Order NewOrder() => new("Apartment", "Two rooms", "client-1");

    [Test]
    public void New_order_is_submitted_and_belongs_to_the_client()
    {
        var order = NewOrder();

        Assert.Multiple(() =>
        {
            Assert.That(order.Status, Is.EqualTo(OrderStatus.Submitted));
            Assert.That(order.IsOwnedBy("client-1"), Is.True);
            Assert.That(order.ManagerId, Is.Null);
        });
    }

    [Test]
    public void Title_longer_than_200_characters_is_rejected()
    {
        Assert.Throws<ArgumentException>(() => new Order(new string('a', 201), "Description", "client-1"));
    }

    [Test]
    public void Claim_sets_the_manager_and_moves_to_planning()
    {
        var order = NewOrder();

        order.Claim("manager-1");

        Assert.Multiple(() =>
        {
            Assert.That(order.Status, Is.EqualTo(OrderStatus.InPlanning));
            Assert.That(order.IsManagedBy("manager-1"), Is.True);
        });
    }

    [Test]
    public void A_claimed_order_cannot_be_claimed_again()
    {
        var order = NewOrder();
        order.Claim("manager-1");

        Assert.Throws<DomainException>(() => order.Claim("manager-2"));
    }

    [Test]
    public void Start_work_is_allowed_only_in_an_active_order()
    {
        var order = NewOrder();

        Assert.Throws<DomainException>(() => order.StartWork());

        order.Claim("manager-1");
        order.StartWork();
        order.StartWork(); // A second scene start keeps the order in progress.

        Assert.That(order.Status, Is.EqualTo(OrderStatus.InProgress));
    }

    [Test]
    public void Complete_sets_the_completion_time_and_closes_the_order()
    {
        var order = NewOrder();
        order.Claim("manager-1");

        order.Complete();

        Assert.Multiple(() =>
        {
            Assert.That(order.Status, Is.EqualTo(OrderStatus.Completed));
            Assert.That(order.CompletedAt, Is.Not.Null);
            Assert.That(order.IsOpen, Is.False);
        });
    }

    [Test]
    public void A_submitted_order_cannot_be_completed()
    {
        Assert.Throws<DomainException>(() => NewOrder().Complete());
    }

    [Test]
    public void A_completed_order_cannot_be_cancelled()
    {
        var order = NewOrder();
        order.Claim("manager-1");
        order.Complete();

        Assert.Throws<DomainException>(() => order.Cancel());
    }

    [Test]
    public void Transfer_changes_the_manager_of_an_active_order()
    {
        var order = NewOrder();
        order.Claim("manager-1");

        order.TransferTo("manager-2");

        Assert.Multiple(() =>
        {
            Assert.That(order.IsManagedBy("manager-2"), Is.True);
            Assert.That(order.IsManagedBy("manager-1"), Is.False);
        });
    }

    [Test]
    public void A_submitted_order_cannot_be_transferred()
    {
        Assert.Throws<DomainException>(() => NewOrder().TransferTo("manager-2"));
    }
}
