using System.IO.Compression;
using ImageClassifier.Core;
using Microsoft.ML;
using Microsoft.ML.Trainers;

if (args.Length is not (0 or 3))
{
    Console.Error.WriteLine("Kullanım: ImageClassifier.Train [eğitim.tsv.gz test.tsv.gz model.zip]");
    return 2;
}

string trainingPath = args.Length == 0 ? "data/train.tsv.gz" : args[0];
string testPath = args.Length == 0 ? "data/test.tsv.gz" : args[1];
string modelPath = args.Length == 0 ? "src/ImageClassifier.WinForms/Model/fashion-mnist.zip" : args[2];

try
{
    var training = ReadDataset(trainingPath);
    var testing = ReadDataset(testPath);
    var labels = training.Select(row => row.Label).ToHashSet();
    if (labels.Count < 2 || !labels.SetEquals(testing.Select(row => row.Label)))
    {
        throw new InvalidDataException("Eğitim ve test bölümleri aynı, en az iki sınıfı içermelidir.");
    }

    var ml = new MLContext(seed: 219);
    var trainingView = ml.Data.LoadFromEnumerable(training);
    var testingView = ml.Data.LoadFromEnumerable(testing);
    const string labelKey = "LabelKey";

    var pipeline = ml.Transforms.Conversion.MapValueToKey(labelKey, nameof(ImageExample.Label))
        .Append(ml.MulticlassClassification.Trainers.SdcaMaximumEntropy(
            new SdcaMaximumEntropyMulticlassTrainer.Options
            {
                LabelColumnName = labelKey,
                FeatureColumnName = nameof(ImageExample.Pixels),
                MaximumNumberOfIterations = 70,
                NumberOfThreads = 1
            }))
        .Append(ml.Transforms.Conversion.MapKeyToValue("PredictedLabel"));

    var model = pipeline.Fit(trainingView);
    var metrics = ml.MulticlassClassification.Evaluate(model.Transform(testingView), labelKey);

    string output = Path.GetFullPath(modelPath);
    Directory.CreateDirectory(Path.GetDirectoryName(output)!);
    string temporaryModel = output + "." + Guid.NewGuid().ToString("N") + ".tmp";
    try
    {
        ml.Model.Save(model, trainingView.Schema, temporaryModel);
        File.Move(temporaryModel, output, overwrite: true);
    }
    finally
    {
        File.Delete(temporaryModel);
    }

    Console.WriteLine($"Ortam: CPU | Sınıf: {labels.Count} | Eğitim: {training.Count} | Test: {testing.Count}");
    Console.WriteLine(FormattableString.Invariant($"Mikro doğruluk: {metrics.MicroAccuracy:P2}"));
    Console.WriteLine(FormattableString.Invariant($"Makro doğruluk: {metrics.MacroAccuracy:P2}"));
    Console.WriteLine($"Model kaydedildi: {output}");
    return 0;
}
catch (Exception error) when (error is IOException or UnauthorizedAccessException
    or InvalidDataException or FormatException or ArgumentException)
{
    Console.Error.WriteLine($"Eğitim tamamlanamadı. {error.Message}");
    return 1;
}

static List<ImageExample> ReadDataset(string path)
{
    using var input = File.OpenRead(path);
    using var decompressed = new GZipStream(input, CompressionMode.Decompress);
    using var reader = new StreamReader(decompressed);

    var examples = new List<ImageExample>();
    while (reader.ReadLine() is { } line)
    {
        int tab = line.IndexOf('\t');
        if (tab <= 0)
        {
            throw new InvalidDataException($"{path} dosyasında {examples.Count + 1}. satırda etiket eksik.");
        }

        byte[] bytes = Convert.FromBase64String(line[(tab + 1)..]);
        if (bytes.Length != ImageFeatures.Count)
        {
            throw new InvalidDataException($"{path} dosyasında {examples.Count + 1}. satırın piksel sayısı geçersiz.");
        }

        var pixels = new float[bytes.Length];
        for (int index = 0; index < bytes.Length; index++)
        {
            pixels[index] = bytes[index] / 255f;
        }

        examples.Add(new ImageExample { Label = line[..tab], Pixels = pixels });
    }

    return examples;
}
