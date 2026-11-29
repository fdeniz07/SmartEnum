# SmartEnum — Kullanım

[English](USAGE.md) | Türkçe

**`SmartEnum`** NuGet paketinde gelen uygulanmış Core API ve Source Generator için tüketici rehberi.

Örnekler `tests/integration/SmartEnum.Generator.IntegrationTests` ile uyumludur; izole paket tüketicisi `tests/integration/SmartEnum.Package.IntegrationTests` kapsamında ele alınır.

## Paket kurulumu

Tek bir paket referansı ekleyin. Paket Core runtime’ı, XML dokümantasyonu, `analyzers/dotnet/cs` altındaki generator’ı ve paket ikonunu içerir. Kurulacak ayrı bir `SmartEnum.Generators` paketi yoktur.

```xml
<PackageReference Include="SmartEnum" Version="1.0.0-preview.1" />
```

> **Yayımlama uyarısı:** Önizleme `1.0.0-preview.1`, NuGet.org’da yayımlanmıştır: [SmartEnum 1.0.0-preview.1](https://www.nuget.org/packages/SmartEnum/1.0.0-preview.1). Eşleşen GitHub Release: [v1.0.0-preview.1](https://github.com/fdeniz07/SmartEnum/releases/tag/v1.0.0-preview.1). Bu sürüm hâlâ bir önizleme sürümüdür; kararlı API **iddia edilmez**. Native AOT / trimming, belgelenen .NET 10 `linux-x64` Release tüketici senaryoları için doğrulanmıştır ([ROADMAP.md](../ROADMAP.md) M2.11, [MANIFEST.md](../MANIFEST.md) §6); diğer RID ve platformlar iddia edilmez. Katkı kontrol listesi: [release/nuget-preview-checklist.md](release/nuget-preview-checklist.md).

### Yerel bir feed’den paketleyip tüketme

Depo kökünden çalışın. Shipping projeyi (`src/SmartEnum.Packaging/SmartEnum.Packaging.csproj`) yerel bir feed klasörüne paketleyin:

```powershell
dotnet pack src/SmartEnum.Packaging/SmartEnum.Packaging.csproj -c Release -o ./artifacts/local-feed
```

Bu işlem şunları yazar:

- `SmartEnum.1.0.0-preview.1.nupkg` — runtime, XML dokümantasyon, generator DLL + generator PDB, README, paket ikonu
- `SmartEnum.1.0.0-preview.1.snupkg` — SourceLink için Core taşınabilir PDB (`lib/net10.0/SmartEnum.pdb`)

çıktı konumu, depo köküne göre `./artifacts/local-feed`’dir. Feed’inizden **nupkg**’yi tüketin; sembolleri daha sonra yayımlarken snupkg’yi yanında tutun.

**Depo köküne** bir `nuget.config` yerleştirin (veya oluşturun). Göreli paket kaynağı yolları, bu config dosyasının bulunduğu dizine göre çözülür; bu yüzden `./artifacts/local-feed`, `<repo-root>/artifacts/local-feed` anlamına gelir. Diğer gerekli kaynakları erişilebilir tutun (örneğin test SDK paketleri için nuget.org); tüketicinin ihtiyaç duyduğu her kaynağı da yapılandırmadıkça `<clear />` eklemeyin:

```xml
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" protocolVersion="3" />
    <add key="smartenum-local" value="./artifacts/local-feed" />
  </packageSources>
</configuration>
```

Tüketiciyi bu config ile açıkça restore edin (yine depo kökünden; proje yolunu gerektiği gibi ayarlayın):

```powershell
dotnet restore path/to/Consumer.csproj --configfile ./nuget.config
```

Yukarıdakiyle aynı `PackageReference`’ı kullanın. Paket generator’ı zaten `analyzers/dotnet/cs` altında içerir; ikinci bir referans gerekmez.

`ISmartEnumGenerated<T>`’yi **elle uygulamayın**. NuGet paketini tüketirken generator’a ikinci bir analyzer/`ProjectReference` **eklemeyin**.

Bu depoda yerel feed olmadan çalışan katkıcılar için Analyzer `ProjectReference` kullanan entegrasyon testleri bir geliştirme kolaylığıdır—NuGet tüketici modeli değildir. Gerçek uygulamalar için yukarıda anlatılan paket yolunu tercih edin.

### Derleme gereksinimleri

`global.json`, SDK `10.0.404`’ü seçer (`rollForward`: `latestFeature`, `allowPrerelease`: `false`). Depo dil sürümü C# 14’tür. Core’un **sıfır** runtime paket bağımlılığı vardır.

Depo kökünden:

```powershell
dotnet test SmartEnum.slnx -c Release
```

## Domain bildirimi

**Üst düzey**, **generic olmayan**, **`partial`** bir sınıf bildirin. Base constructor’a `(string name, TValue value)` geçirin. Generator, constructor argümanlarında `name` ve `value` adlı parametreler kullanan `public static readonly` alanları keşfeder.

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

`SmartEnum<OrderStatus, int>`, `OrderStatus`’un `ISmartEnumGenerated<OrderStatus>` uygulamasını zorunlu kılar. Generator bu uygulamayı ve keşfedilen instance dizisini sağlar. `GetInstances()`’ı elle yazmayın.

`TValue` `notnull`’dur. `Name` ve `Value`, base tip üzerindeki get-only özelliklerdir.

## Source generator nasıl çalışır

1. Derleme zamanında `SmartEnum` paketindeki analyzer, uygun `partial` domain’leri bulur.
2. Derleme zamanında keşfedilen instance’larla `ISmartEnumGenerated<TEnum>` uygulayan ikinci bir partial bildirim üretir.
3. SMARTENUM001–SMARTENUM006 tanılama kimlikleri bildirim sorunlarını bildirir (örneğin `partial` olmayan veya nested tipler).
4. Core, instance’ları bulmak için reflection, runtime assembly taraması, elle kayıt veya üretim `ModuleInitializer` **kullanmaz**.

Tasarım ayrıntısı: [SOURCE_GENERATOR.tr.md](design/SOURCE_GENERATOR.tr.md). Paketleme kararı: [ADR-006](architecture/decisions/ADR-006-single-nuget-package-distribution.tr.md).

## Registry ve List

```csharp
IReadOnlyList<OrderStatus> list = OrderStatus.List;
SmartEnumRegistry<OrderStatus, int> registry = OrderStatus.Registry;

// List and Registry.Items are the same collection instance.
bool sameCatalog = ReferenceEquals(list, registry.Items);
```

İlk başarılı erişim, keşfedilen instance’ları doğrular ve domain için tek bir değişmez registry başlatır. Doğrulama hataları `SmartEnumValidationException` fırlatır; sonraki erişimler aynı exception örneğini yeniden fırlatır. Boş küme, null girdi, yinelenen ad veya yinelenen değer doğrulamayı başarısız kılar.

## Lookup

```csharp
OrderStatus pending = OrderStatus.FromName("Pending");
OrderStatus alsoPending = OrderStatus.FromValue(1);

bool found = OrderStatus.TryFromName("Pending", out OrderStatus? match);
bool missing = OrderStatus.TryFromName("Missing", out OrderStatus? none);
bool hasCompleted = OrderStatus.ContainsName("Completed");
bool hasValue = OrderStatus.ContainsValue(2);
```

Ad karşılaştırması **ordinal**’dir. `"pending"` ve `"PENDING"`, `"Pending"` ile eşleşmez. Baştaki veya sondaki boşluklar trim edilmez.

### Null ve eksik-değer davranışı

| API | Öne çıkan davranış |
| --- | --- |
| `FromName(null)` | `ArgumentNullException` |
| `FromName("")` / whitespace | `ArgumentException` |
| `FromName` bilinmeyen boş olmayan ad | `KeyNotFoundException` |
| `TryFromName` / `ContainsName` | null, boş, whitespace veya eksik ad için `false`; bu girdiler için exception fırlatmaz |
| `FromValue` null runtime değerle | `ArgumentNullException` |
| `FromValue` kayıtlı olmayan değer | `KeyNotFoundException` |
| `TryFromValue(null)` / `ContainsValue(null)` | `false` (referans tip `TValue` için geçerlidir, örn. `string`) |

Yalnızca registry’ye erişen işlemler önbelleğe alınmış bir `SmartEnumValidationException`’ı yüzeye çıkarabilir. Erken dönüş yapan girdi kontrolleri registry’ye **erişmez** ve onu **başlatmaz**—örneğin null, boş veya whitespace adlarda `TryFromName` / `ContainsName`; null’da `TryFromValue` / `ContainsValue`; ve `FromName` / `FromValue` üzerindeki registry öncesi argüman kontrolleri. Registry’ye ulaşan gerçek bir ad veya değer lookup’ı doğrulama hatalarını yakalamaz.

## Equality

Equality, domain tipi artı `Value`’dur; `EqualityComparer<TValue>.Default` ile karşılaştırılır. `Name` equality’nin parçası değildir. Aynı değere sahip bir runtime alt tipi eşittir. Registry’ye hiç konulmamış bir instance, aynı değere sahip kayıtlı instance ile eşittir.

```csharp
OrderStatus pending = OrderStatus.Pending;
OrderStatus completed = OrderStatus.Completed;

bool same = pending == OrderStatus.Pending;
bool different = pending == completed;
bool notSame = pending != completed;

OrderStatus? none = null;
OrderStatus? alsoNone = null;
bool pendingIsNull = pending == none;   // false
bool bothNull = none == alsoNone;       // true
```

`==` ve `!=`, `SmartEnum<TEnum, TValue>` üzerinde bildirilir. Her iki operand da null olabilir. `GetHashCode()`, `typeof(TEnum)` ile `Value`’yu birleştirir; böylece eşit instance’lar dictionary anahtarı olarak çalışır.

Aynı sayısal değere sahip ikinci bir domain farklı bir tiptir:

```csharp
public sealed partial class PayStatus : SmartEnum<PayStatus, int>
{
    public static readonly PayStatus Card = new("Card", 1);

    private PayStatus(string name, int value)
        : base(name, value)
    {
    }
}
```

```csharp
bool sameObject = OrderStatus.Pending.Equals((object)PayStatus.Card); // false
```

`OrderStatus.Pending == PayStatus.Card` derlenmez (CS0019).

## Desteklenen bildirimler ve sınırlamalar

**Desteklenen:** `SmartEnum<TEnum, TValue>` türeten üst düzey, generic olmayan, `partial` sınıflar.

**Desteklenmeyen:**

- Nested domain tipleri → **SMARTENUM006** (üretilmiş kaynak yok)
- Generic domain tipleri
- `partial` olmayan domain’ler → **SMARTENUM001**

## Bunun test edildiği yerler

- `tests/integration/SmartEnum.Generator.IntegrationTests/OrderStatus.cs`
- `tests/integration/SmartEnum.Generator.IntegrationTests/PayStatus.cs`
- `tests/integration/SmartEnum.Generator.IntegrationTests/EqualityIntegrationTests.cs`
- `tests/integration/SmartEnum.Package.IntegrationTests/` (NuGet paket tüketicisi)
- `tests/unit/SmartEnum.Tests/SmartEnumLookupTests.cs`
- `tests/unit/SmartEnum.Tests/SmartEnumEqualityTests.cs`
