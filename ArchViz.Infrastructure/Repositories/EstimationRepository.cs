using ArchViz.Application.Estimation;
using ArchViz.Domain.Estimation;
using Microsoft.EntityFrameworkCore;

namespace ArchViz.Infrastructure.Persistence;

public sealed class EstimationRepository(ArchVizDbContext db) : IEstimationRepository
{
    public Task<MLModelVersion?> GetActiveModelVersionAsync(CancellationToken cancellationToken)
    {
        return db.MLModelVersions
            .AsNoTracking()
            .SingleOrDefaultAsync(model => model.IsActive, cancellationToken);
    }

    public Task<MLModelVersion?> GetModelVersionByIdAsync(int id, CancellationToken cancellationToken)
    {
        return db.MLModelVersions.SingleOrDefaultAsync(model => model.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<MLModelVersion>> GetActiveModelVersionsForUpdateAsync(
        CancellationToken cancellationToken)
    {
        return await db.MLModelVersions.Where(model => model.IsActive).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ModelVersionResponse>> ListModelVersionsAsync(
        CancellationToken cancellationToken)
    {
        return await db.MLModelVersions
            .OrderByDescending(model => model.TrainedAt)
            .Select(model => new ModelVersionResponse(
                model.Id, model.Version, model.TrainedAt, model.Mae, model.Rmse,
                model.ModelPath, model.IsActive))
            .ToListAsync(cancellationToken);
    }

    public Task<bool> ModelVersionExistsAsync(string version, CancellationToken cancellationToken)
    {
        return db.MLModelVersions.AnyAsync(model => model.Version == version, cancellationToken);
    }

    public void AddModelVersion(MLModelVersion modelVersion) => db.MLModelVersions.Add(modelVersion);

    public Task<MLPrediction?> GetPredictionAsync(
        int assessmentId, int modelVersionId, CancellationToken cancellationToken)
    {
        return db.MLPredictions
            .AsNoTracking()
            .SingleOrDefaultAsync(
                prediction => prediction.AssessmentId == assessmentId &&
                              prediction.ModelVersionId == modelVersionId,
                cancellationToken);
    }

    public Task<MLPrediction?> GetPredictionByIdAsync(int predictionId, CancellationToken cancellationToken)
    {
        return db.MLPredictions
            .AsNoTracking()
            .SingleOrDefaultAsync(prediction => prediction.Id == predictionId, cancellationToken);
    }

    public Task<SavedPredictionResponse?> GetLatestPredictionAsync(
        int assessmentId, CancellationToken cancellationToken)
    {
        return (
            from prediction in db.MLPredictions
            join model in db.MLModelVersions on prediction.ModelVersionId equals model.Id
            where prediction.AssessmentId == assessmentId
            orderby prediction.Id descending
            select new SavedPredictionResponse(
                prediction.Id, prediction.PredictedHours, model.Version, prediction.CreatedAt)
        ).FirstOrDefaultAsync(cancellationToken);
    }

    public void AddPrediction(MLPrediction prediction) => db.MLPredictions.Add(prediction);
}
