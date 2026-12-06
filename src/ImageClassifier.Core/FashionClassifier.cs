using Microsoft.ML;
using Microsoft.ML.Data;

namespace ImageClassifier.Core;

public sealed class FashionClassifier : IDisposable
{
    private readonly PredictionEngine<ImageExample, ModelOutput> engine;
    private readonly string[] labels;

    public FashionClassifier(string modelPath)
    {
        var context = new MLContext();
        var model = context.Model.Load(modelPath, out _);
        engine = context.Model.CreatePredictionEngine<ImageExample, ModelOutput>(model);

        try
        {
            VBuffer<ReadOnlyMemory<char>> names = default;
            engine.OutputSchema["Score"].GetSlotNames(ref names);
            labels = names.DenseValues().Select(name => name.ToString()).ToArray();
            if (labels.Length < 2 || labels.Any(string.IsNullOrWhiteSpace))
            {
                throw new InvalidDataException("Modelin sınıf etiketleri okunamadı.");
            }
        }
        catch
        {
            engine.Dispose();
            throw;
        }
    }

    public ImagePrediction Predict(float[] pixels)
    {
        ArgumentNullException.ThrowIfNull(pixels);
        if (pixels.Length != ImageFeatures.Count)
        {
            throw new ArgumentException("Görsel 28 × 28 piksel olarak hazırlanmalıdır.", nameof(pixels));
        }

        var output = engine.Predict(new ImageExample { Pixels = pixels });
        int labelIndex = Array.IndexOf(labels, output.PredictedLabel);
        if (labelIndex < 0 || output.Scores.Length != labels.Length
            || output.Scores.Any(score => !float.IsFinite(score) || score < 0f)
            || Math.Abs(output.Scores.Sum() - 1f) > 0.001f)
        {
            throw new InvalidDataException("Model geçerli sınıf olasılıkları döndürmedi.");
        }

        var ranking = labels.Zip(output.Scores, (label, probability) => new ClassProbability(label, probability))
            .OrderByDescending(score => score.Probability)
            .ToArray();
        return new ImagePrediction(output.PredictedLabel, output.Scores[labelIndex], ranking);
    }

    public void Dispose() => engine.Dispose();
}
