namespace ArchViz.Domain.Scenes;

public enum SceneStatus
{
    AwaitingAssessment = 0,
    AwaitingPlanApproval = 1,
    Ready = 2,
    InProgress = 3,
    InternalReview = 4,
    ClientReview = 5,
    ClientAccepted = 6,
    Closed = 7,

    /// <summary>The manager removed the scene from the order; its history stays.</summary>
    Cancelled = 8
}
