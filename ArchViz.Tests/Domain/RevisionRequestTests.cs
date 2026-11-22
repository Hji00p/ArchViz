using ArchViz.Domain.Common;
using ArchViz.Domain.Scenes;

namespace ArchViz.Tests.Domain;

public sealed class RevisionRequestTests
{
    [Test]
    public void Internal_request_waits_for_a_render_and_is_resolved_by_it()
    {
        var request = new RevisionRequest(10, "manager-1", "Fix the lights", isInternal: true);

        Assert.That(request.AwaitsRender, Is.True);

        request.Resolve(11);

        Assert.Multiple(() =>
        {
            Assert.That(request.ResolvedByRenderVersionId, Is.EqualTo(11));
            Assert.That(request.ResolvedAt, Is.Not.Null);
            Assert.That(request.AwaitsRender, Is.False);
        });
    }

    [Test]
    public void Unclassified_client_request_does_not_wait_for_a_render()
    {
        var request = new RevisionRequest(10, "client-1", "Warmer colours", isInternal: false);

        Assert.That(request.AwaitsRender, Is.False);
        Assert.Throws<DomainException>(() => request.Resolve(11));
    }

    [Test]
    public void Client_correction_waits_for_a_render()
    {
        var request = new RevisionRequest(10, "client-1", "Warmer colours", isInternal: false);

        request.Classify(RevisionClassification.Correction, "manager-1", "Within scope", null);

        Assert.That(request.AwaitsRender, Is.True);
    }

    [Test]
    public void Scope_change_is_handled_by_new_requirements_not_by_a_render()
    {
        var request = new RevisionRequest(10, "client-1", "Add a balcony", isInternal: false);

        request.Classify(RevisionClassification.ScopeChange, "manager-1", "New area", requirementsRevisionId: 5);

        Assert.Multiple(() =>
        {
            Assert.That(request.AwaitsRender, Is.False);
            Assert.That(request.RequirementsRevisionId, Is.EqualTo(5));
        });
    }

    [Test]
    public void Internal_requests_and_classified_requests_cannot_be_classified()
    {
        var internalRequest = new RevisionRequest(10, "manager-1", "Fix", isInternal: true);
        var clientRequest = new RevisionRequest(10, "client-1", "Fix", isInternal: false);
        clientRequest.Classify(RevisionClassification.Correction, "manager-1", "Reason", null);

        Assert.Multiple(() =>
        {
            Assert.Throws<DomainException>(() =>
                internalRequest.Classify(RevisionClassification.Correction, "manager-1", "Reason", null));
            Assert.Throws<DomainException>(() =>
                clientRequest.Classify(RevisionClassification.ScopeChange, "manager-1", "Reason", 5));
        });
    }
}
