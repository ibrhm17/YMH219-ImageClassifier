using Microsoft.ML.Data;

namespace ImageClassifier.Core;

public sealed class ImageExample
{
    public string Label { get; set; } = string.Empty;

    [VectorType(ImageFeatures.Count)]
    public float[] Pixels { get; set; } = new float[ImageFeatures.Count];
}

internal sealed class ModelOutput
{
    public string PredictedLabel { get; set; } = string.Empty;

    [ColumnName("Score")]
    public float[] Scores { get; set; } = [];
}

public sealed record ClassProbability(string Label, float Probability);

public sealed record ImagePrediction(string Label, float Probability, IReadOnlyList<ClassProbability> Scores);
