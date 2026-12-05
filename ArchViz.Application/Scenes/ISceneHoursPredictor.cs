using ArchViz.Domain.Scenes;

namespace ArchViz.Application.Scenes;

public interface ISceneHoursPredictor
{
    /// <summary>Predicts total person-hours for the scene with the given model file.</summary>
    decimal PredictHours(SceneAssessment assessment, string modelPath);

    /// <summary>True when the model file exists and can be loaded.</summary>
    bool CanLoad(string modelPath);
}
