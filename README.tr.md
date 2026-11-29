<p align="center">
  <img src="assets/branding/smartenum-logo.png" alt="SmartEnum Logo" width="180">
</p>

# SmartEnum

[English](README.md) | Türkçe

**.NET için hafif Smart Enum**

[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)](https://dotnet.microsoft.com/)
[![C#](https://img.shields.io/badge/C%23-14-239120)](https://learn.microsoft.com/dotnet/csharp/)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

SmartEnum, kapalı bir değer kümesinin bir **adı**, **tipli bir değeri** ve sıradan C# davranışı—lookup, equality ve domain metotları için alan—gerektirdiği durumlarda, reflection veya elle kayıt olmadan klasik .NET `enum` yerine geçer.

Tüketici, `SmartEnum<TEnum, TValue>` türeten bir `partial` tip tanımlar. Artımlı bir Roslyn source generator, statik instance’ları derleme zamanında keşfeder. Core bu kümeyi bir kez doğrular; ardından lookup ve karşılaştırma API’lerini sunar.

## Temel özellikler

- Küçük bir public API yüzeyiyle güçlü tipli adlandırılmış değerler
- Derleme zamanı instance keşfi (reflection yok, assembly taraması yok)
- Doğrulanmış değişmez registry ve keşif sırasına göre `List`
- Ad/değer lookup: `From*`, `TryFrom*`, `Contains*`
- Değer tabanlı equality (`==` / `!=` / `Equals`)
- **Sıfır runtime paket bağımlılığı** olan Core assembly
- Core + source generator’ı birlikte taşıyan tek NuGet paketi
- .NET 10 / C# 14, MIT lisanslı

## Kurulum / paket durumu

Paket kimliği (Package ID) **`SmartEnum`**’dır. `src/SmartEnum.Packaging` tarafından üretilir ve şunları içerir:

| Paket içeriği | Konum |
| --- | --- |
| Core runtime | `lib/net10.0/SmartEnum.dll` |
| XML dokümantasyon | `lib/net10.0/SmartEnum.xml` |
| Source generator | `analyzers/dotnet/cs/SmartEnum.Generators.dll` |
| Generator sembolleri | `analyzers/dotnet/cs/SmartEnum.Generators.pdb` (ana nupkg içinde) |
| Paket readme | `README.md` |
| Paket ikonu | `package-icon.png` |

Core taşınabilir sembolleri, eşlik eden bir **`.snupkg`** içinde `lib/net10.0/SmartEnum.pdb` olarak gelir (ana nupkg içinde değildir). SourceLink, .NET 10 SDK’nın yerleşik repository metadata’sını kullanır—açık bir `Microsoft.SourceLink.GitHub` paket referansı yoktur.

Ayrı dağıtılan bir `SmartEnum.Generators` paketi **yoktur**. `SmartEnum` için tek bir `PackageReference`, hem runtime tiplerini hem de analyzer’ı restore eder.

> **Yayımlama durumu:** Önizleme `1.0.0-preview.1`, NuGet.org’da yayımlanmıştır: [SmartEnum 1.0.0-preview.1](https://www.nuget.org/packages/SmartEnum/1.0.0-preview.1). GitHub Release: [v1.0.0-preview.1](https://github.com/fdeniz07/SmartEnum/releases/tag/v1.0.0-preview.1). Bu sürüm hâlâ bir önizleme sürümüdür; kararlı API **iddia edilmez**. Native AOT / trimming, belgelenen .NET 10 `linux-x64` Release tüketici senaryoları için doğrulanmıştır ([ROADMAP.md](ROADMAP.md) M2.11, [MANIFEST.md](MANIFEST.md) §6); diğer RID ve platformlar iddia edilmez. Operasyonel kontrol listesi: [docs/release/nuget-preview-checklist.md](docs/release/nuget-preview-checklist.md).

Amaçlanan tüketici referansı:

```xml
<PackageReference Include="SmartEnum" Version="1.0.0-preview.1" />
```

Tüketiciler `ISmartEnumGenerated<T>`’yi **elle uygulamaz** ve ikinci bir generator paket referansına **ihtiyaç duymaz**.

Tam API notlarıyla birlikte kullanım: [docs/USAGE.tr.md](docs/USAGE.tr.md).

## Hızlı başlangıç

```csharp
using SmartEnum;

namespace Demo;

public sealed partial class OrderStatus : SmartEnum<OrderStatus, int>
{
    public static readonly OrderStatus Pending = new("Pending", 1);
    public static readonly OrderStatus Processing = new("Processing", 2);
    public static readonly OrderStatus Completed = new("Completed", 3);

    private OrderStatus(string name, int value)
        : base(name, value)
    {
    }
}
```

`partial` zorunludur: source generator, `ISmartEnumGenerated<OrderStatus>` uygulayan ve keşfedilen instance’ları sağlayan ikinci bir partial bildirim üretir. Siz tipi, statik alanları ve constructor’ı tanımlarsınız—`GetInstances()` değil.

Pratik kullanım:

```csharp
OrderStatus pending = OrderStatus.FromName("Pending");
OrderStatus processing = OrderStatus.FromValue(2);

bool found = OrderStatus.TryFromName("Completed", out OrderStatus? completed);
bool known = OrderStatus.ContainsName("Pending");

var all = OrderStatus.List; // Pending, Processing, Completed

bool same = OrderStatus.Pending == pending; // true
```

## Lookup örnekleri

```csharp
OrderStatus pending = OrderStatus.FromName("Pending");
OrderStatus alsoPending = OrderStatus.FromValue(1);

bool ok = OrderStatus.TryFromName("Pending", out OrderStatus? match);
bool missing = OrderStatus.TryFromName("Missing", out _);
bool hasName = OrderStatus.ContainsName("Processing");
bool hasValue = OrderStatus.ContainsValue(3);
```

Ad karşılaştırması **ordinal**’dir (büyük/küçük harfe duyarlı, trim yok). `TryFromName` / `ContainsName`, null, boş ve yalnızca boşluk içeren girdiler için exception fırlatmadan `false` döner. `FromName` / `FromValue`, geçersiz veya eksik girdide exception fırlatır. Ayrıntılar: [docs/USAGE.tr.md](docs/USAGE.tr.md).

## Equality ve karşılaştırma

Equality **domain tipi + `Value`** üzerinedir (`EqualityComparer<TValue>.Default`). `Name`, runtime alt tipi ve registry üyeliği equality’nin parçası değildir.

```csharp
bool same = OrderStatus.Pending == OrderStatus.FromValue(1); // true
bool different = OrderStatus.Pending == OrderStatus.Completed; // false
bool notSame = OrderStatus.Pending != OrderStatus.Completed; // true
```

Farklı domain’ler arasında `==` / `!=` desteklenmez (CS0019). `Equals(object?)` domain’ler arasında `false` döner.

## Source generation nasıl çalışır

1. Üst düzey bir `partial` sınıf tanımlarsınız; `SmartEnum<TEnum, TValue>`’den türer ve `public static readonly` instance’lar içerir.
2. `SmartEnum` paketinde `analyzers/dotnet/cs` altında gelen `SmartEnum.Generators`, bu alanları derleme zamanında keşfeder.
3. `ISmartEnumGenerated<TEnum>` ve instance’ların statik bir dizisini üretir (tanılama SMARTENUM001–SMARTENUM006).
4. Registry’ye fiilen erişen ilk işlem (`Registry`, `List` veya kataloga ulaşan bir lookup) kümeyi doğrular (boş değil, null yok, benzersiz adlar ve değerler) ve değişmez bir katalog başlatır. Erken dönüş yapan girdi kontrolleri—örneğin null, boş veya yalnızca boşluk için `TryFromName` / `ContainsName`, null için `TryFromValue` / `ContainsValue` ve `FromName` / `FromValue` üzerindeki registry öncesi argüman kontrolleri—registry’yi **başlatmaz**.

**Reflection tabanlı keşif yoktur**, **runtime assembly taraması yoktur**, **elle kayıt API’si yoktur** ve üretimde **`ModuleInitializer` yan etkisi yoktur**. Tasarım notları: [docs/design/SOURCE_GENERATOR.tr.md](docs/design/SOURCE_GENERATOR.tr.md).

## Desteklenen domain bildirimleri ve sınırlamalar

**Desteklenen (doğrulanmış):** üst düzey, generic olmayan, `partial` sınıflar.

**Bugün desteklenmeyenler:**

- İç içe (nested) domain tipleri (tanılama **SMARTENUM006**; kaynak üretilmez)
- Generic domain tipleri
- `partial` olmayan domain’ler (**SMARTENUM001**)

## Paket mimarisi

| Proje | Rol |
| --- | --- |
| `src/SmartEnum` | Core runtime (`IsPackable=false`; çözüm belirsizliğini önlemek için restore kimliği yalnızca `SmartEnum.Core`) |
| `src/SmartEnum.Generators` | Roslyn generator (`IsPackable=false`) |
| `src/SmartEnum.Packaging` | Yayımlanan `SmartEnum` nupkg’yi üretir |

Core ve Generator birbirine **`ProjectReference` vermez**. Packaging, `GetTargetPath` / dokümantasyon çıktılarını tek pakette toplar. Karar kaydı: [ADR-006](docs/architecture/decisions/ADR-006-single-nuget-package-distribution.tr.md).

Planlanan (bu depoda yok): isteğe bağlı `SmartEnum.SystemTextJson` ve `SmartEnum.EntityFrameworkCore` entegrasyon paketleri. JSON ve EF Core dönüşümü Core’da uygulanmamıştır.

## Derleme ve test

```powershell
git clone https://github.com/fdeniz07/SmartEnum.git
cd SmartEnum
dotnet restore SmartEnum.slnx
dotnet build SmartEnum.slnx -c Release --no-restore
dotnet test SmartEnum.slnx -c Release --no-build
```

`global.json`, SDK `10.0.404`’ü sabitler (`rollForward`: `latestFeature`, `allowPrerelease`: `false`). Testler Microsoft.Testing.Platform kullanır. CI, GitHub Actions üzerinde çalışır (`.github/workflows/ci.yml`).

## Depo düzeni

```text
SmartEnum/
├── assets/branding/                       # Logo, symbol, package icon
├── src/
│   ├── SmartEnum/                         # Core runtime
│   ├── SmartEnum.Generators/              # Source generator
│   └── SmartEnum.Packaging/               # Shipping NuGet package project
├── tests/
│   ├── unit/SmartEnum.Tests/
│   ├── generators/SmartEnum.Generators.Tests/
│   └── integration/
│       ├── SmartEnum.Generator.IntegrationTests/
│       └── SmartEnum.Package.IntegrationTests/
├── docs/
│   ├── USAGE.md
│   ├── USAGE.tr.md
│   ├── release/nuget-preview-checklist.md
│   ├── architecture/decisions/            # ADRs (including ADR-006) + .tr.md counterparts
│   └── design/
│       ├── SOURCE_GENERATOR.md
│       ├── SOURCE_GENERATOR.tr.md
│       ├── REGISTRY.md
│       └── REGISTRY.tr.md
├── .github/workflows/ci.yml
├── global.json
├── LICENSE
├── README.md
├── README.tr.md
└── SmartEnum.slnx
```

## Dokümantasyon

| Belge | İçerik |
| --- | --- |
| [docs/USAGE.tr.md](docs/USAGE.tr.md) | Tüketici kullanımı, lookup, equality, sınırlamalar |
| [docs/release/nuget-preview-checklist.md](docs/release/nuget-preview-checklist.md) | Önizleme paket / sembol doğrulama kontrol listesi |
| [docs/release/versioning-and-support.md](docs/release/versioning-and-support.md) | SemVer ve destek beklentileri |
| [docs/design/SOURCE_GENERATOR.tr.md](docs/design/SOURCE_GENERATOR.tr.md) | Generator tasarımı ve tanılama |
| [docs/architecture/decisions/README.md](docs/architecture/decisions/README.md) | Kabul edilmiş ADR’ler |
| [ADR-006](docs/architecture/decisions/ADR-006-single-nuget-package-distribution.tr.md) | Tek NuGet paketi dağıtımı |
| [ROADMAP.md](ROADMAP.md) | Milestone planı ve durum |
| [MANIFEST.md](MANIFEST.md) | Depo teknik envanteri |

## Katkıda bulunma

- [Katkı rehberi](CONTRIBUTING.tr.md)
- [Davranış kuralları](CODE_OF_CONDUCT.md)
- [Güvenlik politikası](SECURITY.md)
- [Bakımcılar](MAINTAINERS.md)

## Lisans

SmartEnum, [MIT License](LICENSE) kapsamında lisanslanmıştır.

## Teşekkür

SmartEnum bağımsız bir uygulamadır. Ardalis.SmartEnum veya diğer Smart Enum kitaplıklarından kaynak kodu kopyalamaz.
