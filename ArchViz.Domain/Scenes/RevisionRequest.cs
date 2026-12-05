using ArchViz.Domain.Common;

namespace ArchViz.Domain.Scenes;

public enum RevisionClassification
{
    Correction = 1,
    ScopeChange = 2
}

public sealed class RevisionRequest
{
    public int Id { get; private set; }
    public int RenderVersionId { get; private set; }
    public string RequestedById { get; private set; } = string.Empty;
    public string Comment { get; private set; } = string.Empty;
    public bool IsInternal { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public RevisionClassification? Classification { get; private set; }
    public string? ClassificationReason { get; private set; }
    public string? ClassifiedById { get; private set; }
    public DateTimeOffset? ClassifiedAt { get; private set; }
    public int? RequirementsRevisionId { get; private set; }

    /// <summary>The render version that delivered this fix.</summary>
    public int? ResolvedByRenderVersionId { get; private set; }
    public DateTimeOffset? ResolvedAt { get; private set; }

    private RevisionRequest() { }

    public RevisionRequest(int renderVersionId, string requestedById, string comment, bool isInternal)
    {
        RenderVersionId = renderVersionId;
        RequestedById = requestedById;
        Comment = comment.Trim();
        IsInternal = isInternal;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>
    /// A fix is still expected: internal requests and client corrections stay open until
    /// the next render. A scope change is handled by new requirements, not by a render.
    /// </summary>
    public bool AwaitsRender =>
        ResolvedByRenderVersionId is null &&
        (IsInternal || Classification == RevisionClassification.Correction);

    public void Classify(RevisionClassification classification, string managerId,
        string reason, int? requirementsRevisionId)
    {
        if (IsInternal || Classification is not null)
        {
            throw new DomainException("The request cannot be classified.");
        }

        Classification = classification;
        ClassificationReason = reason.Trim();
        ClassifiedById = managerId;
        ClassifiedAt = DateTimeOffset.UtcNow;
        RequirementsRevisionId = requirementsRevisionId;
    }

    public void Resolve(int renderVersionId)
    {
        if (!AwaitsRender)
        {
            throw new DomainException("This request does not wait for a new render.");
        }

        ResolvedByRenderVersionId = renderVersionId;
        ResolvedAt = DateTimeOffset.UtcNow;
    }
}
