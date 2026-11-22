namespace ArchViz.Domain.Estimation;

public sealed class MLModelVersion
{
    public int Id { get; private set; }
    public string Version { get; private set; }
    public DateTimeOffset TrainedAt { get; private set; }
    public double Mae { get; private set; }
    public double Rmse { get; private set; }

    /// <summary>Path of the model ZIP, relative to the API output folder.</summary>
    public string ModelPath { get; private set; }

    /// <summary>Only the active version makes new predictions. Old predictions keep their version.</summary>
    public bool IsActive { get; private set; }

    private MLModelVersion()
    {
        Version = string.Empty;
        ModelPath = string.Empty;
    }

    public MLModelVersion(
        string version,
        DateTimeOffset trainedAt,
        double mae,
        double rmse,
        string modelPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(version);
        ArgumentException.ThrowIfNullOrWhiteSpace(modelPath);

        Version = version.Trim();
        TrainedAt = trainedAt.ToUniversalTime();
        Mae = mae;
        Rmse = rmse;
        ModelPath = modelPath.Trim();
    }

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;
}
