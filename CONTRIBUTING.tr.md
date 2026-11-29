# SmartEnum’a katkıda bulunma

[English](CONTRIBUTING.md) | Türkçe

Katkıya ilginiz için teşekkürler. Topluluk katkıları GitHub Issues ve Pull Request’ler üzerinden kabul edilir.

Tek bakımcı **Fatih Deniz** (`@fdeniz07`). Bkz. [MAINTAINERS.md](MAINTAINERS.md).

Katılarak [Davranış Kuralları](CODE_OF_CONDUCT.md)’nı kabul etmiş olursunuz. Güvenlik açığı bildirmek için [SECURITY.md](SECURITY.md) kullanın—güvenlik raporları için genel bir Issue veya Pull Request açmayın.

## Önkoşullar

- [`global.json`](global.json) içinde sabitlenen **.NET SDK 10.0.404**
  - `rollForward` değeri `latestFeature`
  - `allowPrerelease` değeri `false`
- Git
- Geliştirme **Windows**, **Linux** ve **macOS** üzerinde desteklenir

SDK’yı [.NET downloads](https://dotnet.microsoft.com/download) üzerinden kurun; böylece `dotnet --version`, `global.json` ile uyumlu bir SDK’ya çözülür.

## Kurulum

```powershell
git clone https://github.com/fdeniz07/SmartEnum.git
cd SmartEnum
dotnet restore SmartEnum.slnx
```

## Derleme ve test

Depo kökünden:

```powershell
dotnet restore SmartEnum.slnx
dotnet build SmartEnum.slnx -c Release --no-restore
dotnet test SmartEnum.slnx -c Release --no-build
```

Bu komutlar [README derleme ve test](README.tr.md#derleme-ve-test) bölümüyle eşleşir. Sürekli entegrasyon, pull request’lerde aynı kalite kapılarını çalıştırır (bkz. [`.github/workflows/ci.yml`](.github/workflows/ci.yml)).

### Test projeleri

| Proje | Sorumluluk |
| --- | --- |
| `tests/unit/SmartEnum.Tests` | Core runtime birim testleri |
| `tests/generators/SmartEnum.Generators.Tests` | Source generator driver testleri |
| `tests/integration/SmartEnum.Generator.IntegrationTests` | Analyzer `ProjectReference` ile generator (depo içi entegrasyon) |
| `tests/integration/SmartEnum.Package.IntegrationTests` | NuGet paket tüketicisi izolasyonu ve paket arşiv yerleşimi |

Tüketiciye dönük davranış örnekleri ayrıca [docs/USAGE.md](docs/USAGE.md) / [docs/USAGE.tr.md](docs/USAGE.tr.md) ile uyumludur.

## Kodlama kuralları

Biçimlendirme, adlandırma ve analyzer önem düzeyleri için [`.editorconfig`](.editorconfig) yetkilidir. Bir katkıda çelişen yerel stil geçersiz kılmaları eklemeyin.

## Pull request iş akışı

1. Hata ve özellikler için önce bir Issue açmayı tercih edin (Issue formlarını kullanın).
2. Güncel `main` üzerinden bir branch oluşturun.
3. Gerekli testler ve dokümantasyonla odaklı değişiklikler yapın.
4. `main`’e karşı bir Pull Request açın.
5. CI’nin geçtiğinden emin olun. Zorunlu GitHub Actions kontrolünün adı **Build and test**’tir.

`main`’i hedefleyen değişiklikler pull request üzerinden gitmelidir. Korumalı `main` dalındaki branch protection, `main`’e doğrudan push’u engeller ve **Build and test** adlı status check’i zorunlu kılar. Bu kısıt yalnızca `main` için geçerlidir; geliştirme ve pull request’ler için feature ve fix branch’leri kullanılır.

## Ne zaman Architecture Decision Record (ADR) gerekir

[docs/architecture/decisions/](docs/architecture/decisions/README.md) altındaki Accepted ADR’ler mimari kararlar için yetkilidir.

**ADR gerekir** — değişiklik şunları değiştirir veya onlarla çelişirse:

- Instance discovery / source generation modeli
- Registry doğrulama kuralları
- Public Registry, lookup veya equality API sözleşmeleri
- NuGet paketleme dağıtım şekli (tek paket, analyzer yerleşimi ve ilgili kararlar)

Yeni veya güncellenmiş bir ADR önerin (İngilizce; Türkçe karşılıklar, bu desen zaten varsa `.tr.md` sonekini kullanır). Accepted ADR’lerle sessizce çelişmeyin.

**ADR gerekmez:**

- Belgelenmiş davranışı geri getiren sıradan hata düzeltmeleri
- Yalnızca dokümantasyon değişiklikleri
- Yalnızca test değişiklikleri

## Public API ve kırıcı değişiklikler

- Public API etkisini Pull Request şablonunda belirtin.
- Ekleyici ve kırıcı beklentiler [docs/release/versioning-and-support.md](docs/release/versioning-and-support.md) belgesini izler.
- Preview API’ler henüz stabilize değildir; yine de kasıtlı kırıcı değişiklikleri PR’da belgelendirin.

## Dokümantasyon

| Değiştirirseniz… | Güncelleyin… |
| --- | --- |
| Tüketiciye görünür davranış | Uygun şekilde [docs/USAGE.md](docs/USAGE.md) ve/veya [README.md](README.md), **ve** Türkçe karşılıkları ([docs/USAGE.tr.md](docs/USAGE.tr.md), [README.tr.md](README.tr.md)) aynı pull request içinde |
| Generator tasarım notları | [docs/design/SOURCE_GENERATOR.md](docs/design/SOURCE_GENERATOR.md) (tam spesifikasyonları PR açıklamasına yapıştırmayın); karşılık varsa [docs/design/SOURCE_GENERATOR.tr.md](docs/design/SOURCE_GENERATOR.tr.md) |
| Registry tasarım notları | [docs/design/REGISTRY.md](docs/design/REGISTRY.md); karşılık varsa [docs/design/REGISTRY.tr.md](docs/design/REGISTRY.tr.md) |
| Paketleme önizleme yayımlama süreci | Yalnızca PR paketleme ile ilgiliyse [docs/release/nuget-preview-checklist.md](docs/release/nuget-preview-checklist.md) |

Generator veya registry spesifikasyonlarını `CONTRIBUTING.md` / `CONTRIBUTING.tr.md` içinde çoğaltmayın; tasarım belgelerine ve ADR’lere bağlantı verin.

### İki dilli dokümantasyon (zorunlu)

Bu kurallar **katkı gereksinimleridir**; isteğe bağlı öneri değildir. Otomatik İngilizce/Türkçe senkronizasyon denetleyicisi yoktur; politika pull request incelemesinde uygulanır.

- **İngilizce yetkilidir.** Teknik anlam, API’ler, komutlar, sürümler ve iddialar için İngilizce dokümantasyon esas kaynaktır.
- **Türkçe bakımı yapılan karşılıktır.** `.tr.md` dosyaları İngilizce kapsamı yansıtır ve teknik olarak eşdeğer kalmalıdır; İngilizce’de olmayan özellik, vaat veya davranış iddiası eklemeyin.
- **Aynı PR güncellemesi.** Tüketiciye dönük İngilizce dokümantasyonu ([README.md](README.md), [docs/USAGE.md](docs/USAGE.md) veya tüketici beklentilerini belgeleyen bu rehber) güncelleyen her değişiklik, eşleşen Türkçe güncellemeleri ([README.tr.md](README.tr.md), [docs/USAGE.tr.md](docs/USAGE.tr.md), [CONTRIBUTING.tr.md](CONTRIBUTING.tr.md)) **aynı** pull request içinde **içermelidir**.
- **Türkçe düzenlerken denklik.** Türkçe belgeden başlayan değişiklikler İngilizce kaynakla teknik denkliği korumalı; tanımlayıcılar, komutlar, yollar ve kod blokları hizalı kalmalıdır.
- **Yeni tüketiciye dönük belgeler.** Yeni tüketiciye dönük dokümantasyon iki dilli dokümantasyon standardına uymalıdır: İngilizce birincil dosya, Türkçe `.tr.md` karşılık ve başlığa yakın karşılıklı dil bağlantıları.
- **Eksik karşılıkları izleyin.** Bir İngilizce belgenin henüz Türkçe karşılığı yoksa, bu durum açıkça kaydedilmelidir (örneğin [MANIFEST.md](MANIFEST.md) içinde **Planned**) ve ilgili İngilizce içerik değiştiğinde sessizce yok sayılmamalıdır.

## Daha fazla okuma

- [README.md](README.md) / [README.tr.md](README.tr.md)
- [docs/USAGE.md](docs/USAGE.md) / [docs/USAGE.tr.md](docs/USAGE.tr.md)
- [Architecture Decision Records](docs/architecture/decisions/README.md)
- [Versioning and support](docs/release/versioning-and-support.md)
- [Security policy](SECURITY.md)
