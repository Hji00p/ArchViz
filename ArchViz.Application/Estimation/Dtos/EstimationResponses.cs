namespace ArchViz.Application.Estimation;

public sealed record SavedPredictionResponse(
    int Id, decimal PredictedHours, string ModelVersion, DateTimeOffset CreatedAt);

public sealed record ModelVersionResponse(
    int Id, string Version, DateTimeOffset TrainedAt, double Mae, double Rmse,
    string ModelPath, bool IsActive);
