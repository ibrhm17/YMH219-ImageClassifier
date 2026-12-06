using System.Globalization;
using ImageClassifier.Core;
using SkiaSharp;

namespace ImageClassifier.WinForms;

internal sealed class ClassifierForm : Form
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");
    private static readonly Color Ink = Color.FromArgb(24, 34, 54);
    private static readonly Color Muted = Color.FromArgb(72, 86, 108);
    private static readonly Color Accent = Color.FromArgb(49, 67, 167);
    private static readonly Color Canvas = Color.FromArgb(239, 242, 247);

    private readonly Button selectButton = new();
    private readonly PictureBox preview = new();
    private readonly Label placeholder = new();
    private readonly Label fileName = new();
    private readonly Label predictedLabel = new();
    private readonly Label confidence = new();
    private readonly Label status = new();
    private readonly ListView scores = new();

    public ClassifierForm()
    {
        Text = "ML.NET Görüntü Sınıflandırıcı";
        ClientSize = new Size(920, 590);
        MinimumSize = new Size(780, 520);
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI", 10F);
        BackColor = Canvas;
        ForeColor = Ink;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(24, 20, 24, 12),
            ColumnCount = 2,
            RowCount = 3
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 59));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 41));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 92));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));

        var header = BuildHeader();
        layout.Controls.Add(header, 0, 0);
        layout.SetColumnSpan(header, 2);
        layout.Controls.Add(BuildPreview(), 0, 1);
        layout.Controls.Add(BuildResults(), 1, 1);

        ConfigureLabel(status, "Başlamak için bir görsel seç.", 10F, Muted);
        status.AccessibleName = "İşlem durumu";
        layout.Controls.Add(status, 0, 2);
        layout.SetColumnSpan(status, 2);

        Controls.Add(layout);
        AcceptButton = selectButton;
    }

    private TableLayoutPanel BuildHeader()
    {
        var header = new TableLayoutPanel { Dock = DockStyle.Fill, Margin = Padding.Empty, ColumnCount = 2, RowCount = 2 };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
        header.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        header.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));

        var title = new Label();
        ConfigureLabel(title, "Görüntü Sınıflandırıcı", 25F, Ink, FontStyle.Bold);
        var subtitle = new Label();
        ConfigureLabel(subtitle, "Fashion-MNIST · Pantolon, spor ayakkabı ve çanta", 10F, Muted);

        selectButton.Text = "&Görsel seç";
        selectButton.AccessibleName = "Görsel seç";
        selectButton.Size = new Size(154, 43);
        selectButton.Anchor = AnchorStyles.Right;
        selectButton.FlatStyle = FlatStyle.Flat;
        selectButton.FlatAppearance.BorderSize = 0;
        selectButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(64, 83, 190);
        selectButton.BackColor = Accent;
        selectButton.ForeColor = Color.White;
        selectButton.UseVisualStyleBackColor = false;
        selectButton.Click += SelectImage;

        header.Controls.Add(title, 0, 0);
        header.Controls.Add(subtitle, 0, 1);
        header.Controls.Add(selectButton, 1, 0);
        header.SetRowSpan(selectButton, 2);
        return header;
    }

    private TableLayoutPanel BuildPreview()
    {
        var card = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            Padding = new Padding(18, 13, 18, 13),
            Margin = new Padding(0, 0, 10, 0),
            ColumnCount = 1,
            RowCount = 3
        };
        card.RowStyles.Add(new RowStyle(SizeType.Absolute, 37));
        card.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        card.RowStyles.Add(new RowStyle(SizeType.Absolute, 35));

        var heading = new Label();
        ConfigureLabel(heading, "Seçilen görsel", 12F, Ink, FontStyle.Bold);
        card.Controls.Add(heading, 0, 0);

        var frame = new Panel { Dock = DockStyle.Fill, BackColor = Canvas, Margin = Padding.Empty };
        preview.Dock = DockStyle.Fill;
        preview.BackColor = Color.FromArgb(16, 21, 33);
        preview.SizeMode = PictureBoxSizeMode.Zoom;
        preview.AccessibleName = "Seçilen görselin önizlemesi";
        preview.Visible = false;
        ConfigureLabel(placeholder, "Görsel önizlemesi burada görünecek.", 10F, Muted);
        placeholder.TextAlign = ContentAlignment.MiddleCenter;
        frame.Controls.Add(preview);
        frame.Controls.Add(placeholder);
        card.Controls.Add(frame, 0, 1);

        ConfigureLabel(fileName, "PNG, JPEG, BMP veya WebP", 9F, Muted);
        card.Controls.Add(fileName, 0, 2);
        return card;
    }

    private TableLayoutPanel BuildResults()
    {
        var card = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            Padding = new Padding(18, 13, 18, 13),
            Margin = new Padding(10, 0, 0, 0),
            ColumnCount = 1,
            RowCount = 5
        };
        card.RowStyles.Add(new RowStyle(SizeType.Absolute, 37));
        card.RowStyles.Add(new RowStyle(SizeType.Absolute, 47));
        card.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        card.RowStyles.Add(new RowStyle(SizeType.Absolute, 37));
        card.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var heading = new Label();
        ConfigureLabel(heading, "Tahmin", 12F, Ink, FontStyle.Bold);
        ConfigureLabel(predictedLabel, "—", 22F, Accent, FontStyle.Bold);
        predictedLabel.AccessibleName = "Tahmin edilen kategori";
        ConfigureLabel(confidence, "Görsel seçilince hesaplanır.", 10F, Muted);
        var scoreHeading = new Label();
        ConfigureLabel(scoreHeading, "Sınıf olasılıkları", 10F, Ink, FontStyle.Bold);
        card.Controls.Add(heading, 0, 0);
        card.Controls.Add(predictedLabel, 0, 1);
        card.Controls.Add(confidence, 0, 2);
        card.Controls.Add(scoreHeading, 0, 3);

        scores.Dock = DockStyle.Fill;
        scores.Margin = Padding.Empty;
        scores.View = View.Details;
        scores.HeaderStyle = ColumnHeaderStyle.Nonclickable;
        scores.BorderStyle = BorderStyle.None;
        scores.FullRowSelect = true;
        scores.ForeColor = Ink;
        scores.AccessibleName = "Kategori ve güven yüzdeleri";
        scores.Columns.Add("Kategori", 145);
        scores.Columns.Add("Güven", 79, HorizontalAlignment.Right);
        scores.SizeChanged += (_, _) =>
            scores.Columns[0].Width = Math.Max(100, scores.ClientSize.Width - scores.Columns[1].Width - 5);
        card.Controls.Add(scores, 0, 4);

        return card;
    }

    private async void SelectImage(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Sınıflandırılacak görseli seç",
            Filter = "Görsel dosyaları|*.png;*.jpg;*.jpeg;*.bmp;*.webp|Tüm dosyalar|*.*",
            InitialDirectory = Path.Combine(AppContext.BaseDirectory, "samples"),
            CheckFileExists = true,
            RestoreDirectory = true
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        SetPreview(null);
        fileName.Text = Path.GetFileName(dialog.FileName);
        predictedLabel.Text = "—";
        confidence.Text = "Hesaplanıyor…";
        scores.Items.Clear();
        status.Text = "Görsel işleniyor…";
        status.ForeColor = Muted;
        selectButton.Enabled = false;
        UseWaitCursor = true;

        try
        {
            var image = await ReadSelectedImage(dialog.FileName);
            if (image is not { } loaded)
            {
                return;
            }

            SetPreview(loaded.Preview);
            await ShowPrediction(loaded.Features);
        }
        finally
        {
            UseWaitCursor = false;
            selectButton.Enabled = true;
        }
    }

    private async Task<(Bitmap Preview, float[] Features)?> ReadSelectedImage(string path)
    {
        try
        {
            return await Task.Run(() =>
            {
                using var image = ImageFeatures.Read(path);
                var features = ImageFeatures.Extract(image);
                return (MakePreview(image), features);
            });
        }
        catch (FileNotFoundException)
        {
            ShowError("Görsel dosyası bulunamadı. Başka bir dosya seç.");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException
            or InvalidDataException or ArgumentException or NotSupportedException)
        {
            ShowError(error is InvalidDataException
                ? error.Message
                : "Görsel açılamadı. Dosya türünü ve erişim iznini kontrol et.");
        }

        return null;
    }

    private async Task ShowPrediction(float[] features)
    {
        try
        {
            var prediction = await Task.Run(() =>
            {
                string path = Path.Combine(AppContext.BaseDirectory, "Model", "fashion-mnist.zip");
                using var classifier = new FashionClassifier(path);
                return classifier.Predict(features);
            });

            predictedLabel.Text = prediction.Label;
            confidence.Text = $"Model güveni {FormatProbability(prediction.Probability)}";
            scores.Items.AddRange(prediction.Scores.Select(score => new ListViewItem(
                [score.Label, FormatProbability(score.Probability)])).ToArray());
            status.Text = "Tahmin tamamlandı.";
        }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException)
        {
            ShowError("Model bulunamadı. Model klasörüne fashion-mnist.zip dosyasını geri yükle.");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException
            or InvalidDataException or InvalidOperationException or FormatException
            or ArgumentException or NotSupportedException or KeyNotFoundException)
        {
            ShowError("Model okunamadı. Depodaki model dosyasını yeniden kopyala.");
        }
    }

    private static Bitmap MakePreview(SKBitmap image)
    {
        const int previewSide = 600;
        double scale = (double)previewSide / Math.Max(image.Width, image.Height);
        var size = new SKImageInfo(Math.Max(1, (int)Math.Round(image.Width * scale)),
            Math.Max(1, (int)Math.Round(image.Height * scale)));
        var filter = scale > 1 ? SKFilterMode.Nearest : SKFilterMode.Linear;
        using var scaled = image.Resize(size, new SKSamplingOptions(filter))
            ?? throw new InvalidDataException("Görselin önizlemesi oluşturulamadı.");
        using var encoded = scaled.Encode(SKEncodedImageFormat.Png, 100)
            ?? throw new InvalidDataException("Görselin önizlemesi oluşturulamadı.");
        using var stream = encoded.AsStream();
        using var bitmap = new Bitmap(stream);
        return new Bitmap(bitmap);
    }

    private void SetPreview(Bitmap? image)
    {
        var previous = preview.Image;
        preview.Image = image;
        previous?.Dispose();
        preview.Visible = image is not null;
        placeholder.Visible = image is null;
    }

    private void ShowError(string message)
    {
        confidence.Text = "Tahmin yapılamadı.";
        status.ForeColor = Color.FromArgb(156, 35, 39);
        status.Text = message;
    }

    private void ConfigureLabel(Label label, string text, float size, Color color, FontStyle style = FontStyle.Regular)
    {
        label.Text = text;
        label.Font = new Font(Font.FontFamily, size, style);
        label.ForeColor = color;
        label.Dock = DockStyle.Fill;
        label.Margin = Padding.Empty;
        label.TextAlign = ContentAlignment.MiddleLeft;
        label.UseMnemonic = false;
        label.AutoEllipsis = true;
    }

    private static string FormatProbability(float value) => value.ToString("P3", Turkish);

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            preview.Image?.Dispose();
        }

        base.Dispose(disposing);
    }
}
