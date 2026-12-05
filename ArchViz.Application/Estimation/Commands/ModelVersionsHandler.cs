using ArchViz.Application.Common;
using ArchViz.Application.Scenes;
using ArchViz.Domain.Estimation;

namespace ArchViz.Application.Estimation;

/// <summary>
/// Administration of ML model versions. Exactly one version is active; new predictions
/// use it, while saved predictions keep the version they were made with.
/// </summary>
public sealed class ModelVersionsHandler(
    IEstimationRepository estimation,
    ISceneHoursPredictor predictor,
    IUnitOfWork unitOfWork)
{
    public Task<IReadOnlyList<ModelVersionResponse>> ListAsync(CancellationToken cancellationToken) =>
        estimation.ListModelVersionsAsync(cancellationToken);

    public async Task<OperationResult> RegisterAsync(
        RegisterModelVersionRequest request, CancellationToken cancellationToken)
    {
        if (await estimation.ModelVersionExistsAsync(request.Version.Trim(), cancellationToken))
        {
            return OperationResult.Conflict("A model version with this name already exists.");
        }

        if (!predictor.CanLoad(request.ModelPath))
        {
            return OperationResult.Invalid(
                "The model file was not found or cannot be loaded. Copy the ZIP into the API output folder first.");
        }

        var modelVersion = new MLModelVersion(
            request.Version, request.TrainedAt!.Value, request.Mae, request.Rmse, request.ModelPath);
        estimation.AddModelVersion(modelVersion);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return OperationResult.Success(modelVersion.Id);
    }

    public async Task<OperationResult> ActivateAsync(int modelVersionId, CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);

        var modelVersion = await estimation.GetModelVersionByIdAsync(modelVersionId, cancellationToken);
        if (modelVersion is null)
        {
            return OperationResult.NotFound();
        }

        if (!predictor.CanLoad(modelVersion.ModelPath))
        {
            return OperationResult.Conflict("The model file of this version cannot be loaded.");
        }

        foreach (var active in await estimation.GetActiveModelVersionsForUpdateAsync(cancellationToken))
        {
            active.Deactivate();
        }

        // A unique index allows one active version, so the old one is saved as inactive first.
        await unitOfWork.SaveChangesAsync(cancellationToken);

        modelVersion.Activate();

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return OperationResult.Success();
    }
}
