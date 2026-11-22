using ArchViz.Domain.Estimation;

namespace ArchViz.Application.Estimation;

public interface IEstimationRepository
{
    Task<MLModelVersion?> GetActiveModelVersionAsync(CancellationToken cancellationToken);

    /// <summary>Returns the tracked version so that activation is saved.</summary>
    Task<MLModelVersion?> GetModelVersionByIdAsync(int id, CancellationToken cancellationToken);

    /// <summary>Returns the tracked active versions so that deactivation is saved.</summary>
    Task<IReadOnlyList<MLModelVersion>> GetActiveModelVersionsForUpdateAsync(
        CancellationToken cancellationToken);

    Task<IReadOnlyList<ModelVersionResponse>> ListModelVersionsAsync(CancellationToken cancellationToken);

    Task<bool> ModelVersionExistsAsync(string version, CancellationToken cancellationToken);

    void AddModelVersion(MLModelVersion modelVersion);

    Task<MLPrediction?> GetPredictionAsync(
        int assessmentId,
        int modelVersionId,
        CancellationToken cancellationToken);

    Task<MLPrediction?> GetPredictionByIdAsync(
        int predictionId,
        CancellationToken cancellationToken);

    /// <summary>The newest saved prediction of an assessment, with the model version name.</summary>
    Task<SavedPredictionResponse?> GetLatestPredictionAsync(
        int assessmentId,
        CancellationToken cancellationToken);

    void AddPrediction(MLPrediction prediction);
}
