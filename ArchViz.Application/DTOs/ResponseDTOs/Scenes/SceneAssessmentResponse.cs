using ArchViz.Application.Estimation;

namespace ArchViz.Application.Scenes;

/// <summary>
/// The latest assessment of the current requirements. Prediction is null until the
/// manager saves one with POST predictions; reading never runs the ML model.
/// </summary>
public record SceneAssessmentResponse(
    int Id,
    int SceneId,
    int RequirementsRevisionId,
    int VersionNumber,
    int ViewsCount,
    int ModelingComplexity,
    decimal CustomModelingRatio,
    int MaterialsComplexity,
    int LightingComplexity,
    int PostProcessingComplexity,
    SavedPredictionResponse? Prediction);
