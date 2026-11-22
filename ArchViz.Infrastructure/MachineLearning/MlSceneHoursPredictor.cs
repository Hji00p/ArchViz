using System.Collections.Concurrent;
using ArchViz.Application.Scenes;
using ArchViz.Domain.Scenes;
using Microsoft.ML;
using Microsoft.ML.Data;

namespace ArchViz.Infrastructure.MachineLearning;

/// <summary>
/// Loads each model file once and keeps it in memory. A PredictionEngine is not
/// thread-safe, so a new one is created for every prediction.
/// </summary>
public sealed class MlSceneHoursPredictor : ISceneHoursPredictor
{
    private readonly MLContext _mlContext = new();
    private readonly ConcurrentDictionary<string, ITransformer> _models = new(StringComparer.OrdinalIgnoreCase);

    public decimal PredictHours(SceneAssessment assessment, string modelPath)
    {
        var model = _models.GetOrAdd(FullPath(modelPath), path => _mlContext.Model.Load(path, out _));

        using var engine = _mlContext.Model.CreatePredictionEngine<ModelInput, ModelOutput>(model);

        var prediction = engine.Predict(new ModelInput
        {
            ViewsCount = assessment.ViewsCount,
            ModelingComplexity = assessment.ModelingComplexity,
            CustomModelingRatio = (float)assessment.CustomModelingRatio,
            MaterialsComplexity = assessment.MaterialsComplexity,
            LightingComplexity = assessment.LightingComplexity,
            PostProcessingComplexity = assessment.PostProcessingComplexity
        });

        return Math.Round((decimal)prediction.Hours, 2);
    }

    public bool CanLoad(string modelPath)
    {
        var path = FullPath(modelPath);
        if (_models.ContainsKey(path))
        {
            return true;
        }

        if (!File.Exists(path))
        {
            return false;
        }

        try
        {
            _models.TryAdd(path, _mlContext.Model.Load(path, out _));
            return true;
        }
        catch (Exception exception) when (exception is InvalidOperationException or FormatException or IOException)
        {
            return false;
        }
    }

    /// <summary>Model paths are relative to the API output folder and must stay inside it.</summary>
    private static string FullPath(string modelPath)
    {
        var root = Path.GetFullPath(AppContext.BaseDirectory);
        var full = Path.GetFullPath(Path.Combine(root, modelPath));

        if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("The model path must stay inside the application folder.", nameof(modelPath));
        }

        return full;
    }

    public sealed class ModelInput
    {
        public float ViewsCount { get; set; }
        public float ModelingComplexity { get; set; }
        public float CustomModelingRatio { get; set; }
        public float MaterialsComplexity { get; set; }
        public float LightingComplexity { get; set; }
        public float PostProcessingComplexity { get; set; }
    }

    public sealed class ModelOutput
    {
        [ColumnName("Score")]
        public float Hours { get; set; }
    }
}
