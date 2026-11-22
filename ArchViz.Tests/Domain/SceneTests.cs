using ArchViz.Domain.Common;
using ArchViz.Domain.Scenes;

namespace ArchViz.Tests.Domain;

public sealed class SceneTests
{
    private static Scene SceneIn(SceneStatus status)
    {
        var scene = new Scene(1, "Kitchen");
        var steps = new Action[]
        {
            scene.SubmitAssessment,   // → AwaitingPlanApproval
            scene.ApprovePlan,        // → Ready
            scene.StartWork,          // → InProgress
            scene.SubmitRender,       // → InternalReview
            scene.PublishRender,      // → ClientReview
            scene.AcceptRender        // → ClientAccepted
        };

        foreach (var step in steps)
        {
            if (scene.Status == status)
            {
                break;
            }

            step();
        }

        Assert.That(scene.Status, Is.EqualTo(status), "Test setup could not reach the status.");
        return scene;
    }

    [Test]
    public void New_scene_awaits_assessment()
    {
        Assert.That(new Scene(1, "Kitchen").Status, Is.EqualTo(SceneStatus.AwaitingAssessment));
    }

    [Test]
    public void Order_id_must_be_positive()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Scene(0, "Kitchen"));
    }

    [Test]
    public void Happy_path_reaches_closed_and_records_who_closed_it()
    {
        var scene = SceneIn(SceneStatus.ClientAccepted);

        scene.Close("manager-1");

        Assert.Multiple(() =>
        {
            Assert.That(scene.Status, Is.EqualTo(SceneStatus.Closed));
            Assert.That(scene.ClosedById, Is.EqualTo("manager-1"));
            Assert.That(scene.ClosedAt, Is.Not.Null);
            Assert.That(scene.IsFinished, Is.True);
        });
    }

    [Test]
    public void Work_cannot_start_before_the_plan_is_approved()
    {
        var scene = SceneIn(SceneStatus.AwaitingPlanApproval);

        var exception = Assert.Throws<DomainException>(scene.StartWork);
        Assert.That(exception!.Message, Does.Contain("Ready"));
    }

    [Test]
    public void Internal_review_can_return_the_scene_to_work()
    {
        var scene = SceneIn(SceneStatus.InternalReview);

        scene.ReturnFromInternalReview();

        Assert.That(scene.Status, Is.EqualTo(SceneStatus.InProgress));
    }

    [Test]
    public void Client_review_can_return_the_scene_to_work()
    {
        var scene = SceneIn(SceneStatus.ClientReview);

        scene.ReturnFromClientReview();

        Assert.That(scene.Status, Is.EqualTo(SceneStatus.InProgress));
    }

    [Test]
    public void Scope_change_reopens_assessment_from_work()
    {
        var scene = SceneIn(SceneStatus.InProgress);

        scene.ReopenAssessment();

        Assert.That(scene.Status, Is.EqualTo(SceneStatus.AwaitingAssessment));
    }

    [Test]
    public void A_scene_can_be_closed_only_after_the_client_accepted_it()
    {
        var scene = SceneIn(SceneStatus.ClientReview);

        Assert.Throws<DomainException>(() => scene.Close("manager-1"));
    }

    [Test]
    public void Cancel_keeps_the_reason_and_finishes_the_scene()
    {
        var scene = SceneIn(SceneStatus.InProgress);

        scene.Cancel("manager-1", "  Client removed the room  ");

        Assert.Multiple(() =>
        {
            Assert.That(scene.Status, Is.EqualTo(SceneStatus.Cancelled));
            Assert.That(scene.CancellationReason, Is.EqualTo("Client removed the room"));
            Assert.That(scene.CancelledById, Is.EqualTo("manager-1"));
            Assert.That(scene.IsFinished, Is.True);
        });
    }

    [Test]
    public void A_closed_scene_cannot_be_cancelled()
    {
        var scene = SceneIn(SceneStatus.ClientAccepted);
        scene.Close("manager-1");

        Assert.Throws<DomainException>(() => scene.Cancel("manager-1", "Too late"));
    }

    [Test]
    public void Cancel_requires_a_reason()
    {
        var scene = new Scene(1, "Kitchen");

        Assert.Throws<ArgumentException>(() => scene.Cancel("manager-1", " "));
    }
}
