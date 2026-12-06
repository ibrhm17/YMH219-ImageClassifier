# YMH219 – ML.NET ile Görüntü Sınıflandırma

Nesne Tabanlı Programlama dersi için geliştirilen Windows Forms uygulaması, seçilen görseli ML.NET modeliyle **pantolon**, **spor ayakkabı** veya **çanta** olarak sınıflandırır.

**İbrahim Yıldırım** · 250541040 · [ibrhm17](https://github.com/ibrhm17)

## Kullanılan teknolojiler ve paketler

| Teknoloji | Kullanım |
| --- | --- |
| C# ve .NET 8 | Uygulama ve eğitim programı |
| Windows Forms | Dosya seçimi, `PictureBox` önizlemesi ve sonuç arayüzü |
| Microsoft.ML 5.0.1 | Çok sınıflı SDCA Maximum Entropy modelinin eğitimi, değerlendirmesi ve tahmini |
| SkiaSharp 4.159.0 | Görsel okuma, boyutlandırma ve gri tonlama |

## Kurulum ve çalıştırma

Windows’ta **.NET 8 SDK** ve Visual Studio 2022’nin **.NET masaüstü geliştirme** iş yükünü kur.

1. Depoyu klonla ve `YMH219-ImageClassifier.sln` dosyasını Visual Studio’da aç.
2. **ImageClassifier.WinForms** projesini başlangıç projesi olarak seç ve **F5** ile çalıştır.
3. **Görsel seç** düğmesinden `samples` klasöründeki bir örneği aç. Eğitilmiş model ve örnekler derleme sırasında çıktı klasörüne kopyalanır.

Windows terminalinden de depo kökünde şu komutla açabilirsin.

```powershell
dotnet run --project src/ImageClassifier.WinForms
```

## Temel özellikler

- PNG, JPEG, BMP veya WebP dosyasını seçme ve `PictureBox` içinde önizleme.
- Tahmin edilen kategoriyi, model güvenini ve üç sınıfın olasılığını yüzde olarak gösterme.
- Bozuk ya da erişilemeyen görseller ve eksik veya bozuk model dosyası için Türkçe hata mesajı gösterme.

## Veri seti ve eğitim

Fashion-MNIST veri setinin MIT lisanslı bir alt kümesi kullanıldı. Pantolon (1), spor ayakkabı (7) ve çanta (8) sınıflarının her biri için özgün eğitim bölümünden 900, özgün test bölümünden 300 görsel alındı. Depo **2.700 eğitim** ve **900 test** görselini, veri lisansını ve üç örnek PNG’yi içerir. [Fashion-MNIST kaynak deposu](https://github.com/zalandoresearch/fashion-mnist)

Model **CPU** üzerinde tek eğitim iş parçacığı ile eğitildi. Bu alt kümenin test bölümünde mikro ve makro doğruluk **%99,56** oldu. Tahmin sırasında görselin en-boy oranı korunarak 28 × 28 alana yerleştirilir. Gri tonlu pikseller 0–1 aralığına çevrilip modele verilir.

Depo kökünden modeli tekrar eğitmek için aşağıdaki komutu çalıştır. Eğitim projesi .NET 8 ile Windows ve Linux’ta çalışır.

```powershell
dotnet run --project src/ImageClassifier.Train -c Release
```

Program test ölçümlerini yazdırır ve modeli `src/ImageClassifier.WinForms/Model/fashion-mnist.zip` konumuna kaydeder. Veri alt kümesini asıl Fashion-MNIST dosyalarından tekrar üretmek için **Python 3** ile `python tools/prepare_fashion_mnist.py` komutunu kullanabilirsin.

## Ekran görüntüleri

### Pantolon tahmini

![Pantolon görselinin önizlemesi ve üç sınıfın olasılıkları](docs/screenshots/pantolon.png)

### Spor ayakkabı tahmini

![Spor ayakkabı görselinin önizlemesi ve üç sınıfın olasılıkları](docs/screenshots/spor-ayakkabi.png)

## Bilinen sınırlamalar

- Model, koyu arka planlı ve ortalanmış tek giysi görselleriyle eğitildi. Karmaşık arka planlar, birden çok nesne ve farklı çekim koşulları sonucu etkileyebilir.
- Model her görseli üç sınıftan birine atar. Farklı bir ürün seçildiğinde de bu üç kategoriden birini ve ona ait model güvenini gösterir.
- Görsel boyutu 20 MB, çözünürlük 16 megapiksel ile sınırlıdır.
