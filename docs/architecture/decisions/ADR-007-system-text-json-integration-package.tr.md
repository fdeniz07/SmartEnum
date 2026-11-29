# ADR-007 — System.Text.Json Entegrasyon Paketi

| Alan | Değer |
| --- | --- |
| Durum | **Kabul edildi (Accepted)** |
| Tarih | 29.11.2026 |
| Karar verenler | SmartEnum Product Owner / bakımcılar |
| Kapsam | İsteğe bağlı System.Text.Json entegrasyon paketi |
| İlişkili | [ADR-002](ADR-002-instance-discovery.tr.md), [ADR-005](ADR-005-lookup-and-equality.tr.md), [ADR-006](ADR-006-single-nuget-package-distribution.tr.md) |
| İngilizce | [ADR-007-system-text-json-integration-package.md](ADR-007-system-text-json-integration-package.md) |

Bu kayıt, ayrılmış bir System.Text.Json entegrasyon paketi için M2.13 tasarımını kabul eder. Core keşif, registry doğrulama, lookup, equality veya ADR-002 ile ADR-006 arasında kabul edilen tek paket Core+generator dağıtımını değiştirmez.

## Bağlam

SmartEnum Core, `Name` / `Value`, registry doğrulama ve ADR-005 ile kabul edilen lookup API’lerini (`From*` / `TryFrom*` / `Contains*`) sunar. Core assembly’nin **sıfır** runtime paket bağımlılığı vardır (ADR-006). JSON serileştirme ve deserileştirme Core’da uygulanmamıştır.

Tüketicilerin System.Text.Json’u Core’a çekmeden SmartEnum örneklerini serileştirmesi gerekir. Depo planlama metni daha önce `SmartEnum.SystemTextJson`’i planlı ve “bu depoda yok” olarak tanımlıyordu; Product Owner, entegrasyon paketinin **bu depoda** ayrı bir NuGet paketi olarak yer almasını kabul etti.

## Karar

### Mimari

**Kabul edildi:**

- Ayrı NuGet paketi: `SmartEnum.SystemTextJson`.
- Paket projesi mevcut SmartEnum deposunda bulunur.
- Core, System.Text.Json bağımlılığından uzak kalır.
- İlk hedef çerçeve: `net10.0`.
- İlk preview sürüm numarası Core ile hizalanır.

### Converter API

**Kabul edildi:**

- `SmartEnumJsonConverter<TEnum, TValue> : JsonConverter<TEnum>` sağlanır.
- `SmartEnumJsonConverterMode`: **Name** (varsayılan) ve **Value**.
- Converter’lar `AddSmartEnumConverter<TEnum, TValue>()` ile açıkça kaydedilir.
- Extension, akıcı yapılandırma için `JsonSerializerOptions` döndürür.
- Kapalı generic converter’lar, reflection-ağır tip keşfi olmadan oluşturulup kaydedilir.
- MVP’de `JsonConverterFactory` **yoktur**.
- MVP’de attribute tabanlı `[JsonConverter]` kaydı **yoktur**.

### Serileştirme sözleşmesi

**Kabul edildi:**

- Ad eşlemesi `StringComparer.Ordinal` kullanır (ADR-005 ile hizalı).
- Bilinmeyen ad ve değerler `JsonException` üretir.
- JSON `null` ve null örnekler, System.Text.Json **referans tipi** varsayılan davranışını izler (`HandleNull` false kalır).
- Nullable referans anotasyonları (`TEnum` vs `TEnum?`) runtime converter davranışında **farklılık oluşturmaz**; ikisi aynı CLR tipini paylaşır.
- Value mode için ilk `TValue` desteği `int` ve `string` ile sınırlıdır.
- Evrensel `TValue` uyumluluğu **iddia edilmez**.
- Core doğrulama hataları (`SmartEnumValidationException`) **yutulmamalıdır**.

### Kayıt sözleşmesi

**Kabul edildi:**

- `options` null ise `AddSmartEnumConverter` → `ArgumentNullException`.
- `options` read-only ise → `InvalidOperationException`.
- Mevcut herhangi bir converter `CanConvert(typeof(TEnum))` için `true` dönerse → `InvalidOperationException` (aynı converter iki kez veya aynı SmartEnum tipi için başka converter).
- Yinelenen kayıt denetimi `options.Converters` üzerinde dolaşır ve `CanConvert` çağırır; assembly taraması veya reflection-ağır keşif **kullanılmaz**.

### Kaynak üretilmiş JSON (`JsonSerializerContext`)

**Kabul edildi:**

- MVP için `JsonSerializerContext` desteği zorunludur.
- SmartEnum converter’ları, context oluşturulmadan **önce** mutable bir `JsonSerializerOptions` örneğine kaydedilir.
- Aynı options ile **yeni** bir context örneği oluşturulur (`Context.Default.Options` clone edip `Default`’u yeniden bağlamak birincil desen değildir).
- Serileştirme ve deserileştirme context’in ürettiği `JsonTypeInfo` ile yapılır.
- Metadata üretim modu zorunludur.
- Metadata + serialization optimization için smoke test yapılır.
- Custom converter’lar System.Text.Json fast path’te değildir; metadata fallback bulunmalıdır.
- Yalnızca optimization modu destekleniyor **iddia edilmez**.
- Root SmartEnum serileştirme MVP’de isteğe bağlıdır; DTO property ve koleksiyonlar zorunludur.

### Gelecek doğrulama

**Kabul edildi:**

- Bu entegrasyon paketi için Native AOT ve trimming doğrulaması **ayrı** work package’lardır.
- Mevcut Core AOT/trimming kanıtı (M2.11) `SmartEnum.SystemTextJson` kanıtı olarak **sunulmamalıdır**.

## Değerlendirilen seçenekler

| Alternatif | Sonuç |
| --- | --- |
| Converter’ları Core’a gömmek | Reddedildi — System.Text.Json bağlaşımı ve sıfır bağımlılık sınırını bozar |
| Entegrasyon için ayrı depo | MVP için reddedildi — ince converter katmanı bu depodaki ADR/CI/sürüm paylaşımından yararlanır |
| Base-type keşifli `JsonConverterFactory` | MVP için reddedildi — reflection/AOT ve source-gen gerilimi |
| Yalnızca attribute kaydı | MVP için reddedildi — parameterless ctor kısıtları; birincil yol explicit options kaydıdır |
| Tek converter içinde `TEnum` vs `TEnum?` null ayrımı | Reddedildi — referans tiplerde runtime’da güvenilir değildir |
| MVP’de evrensel `TValue` / AOT iddiası | Reddedildi — yalnızca kanıt sınırlı kapsam |

## Sonuçlar

### Olumlu

- Core hafif ve bağımlılıksız kalır.
- Serileştirme kabul edilmiş public lookup API’lerini yeniden kullanır.
- Explicit kayıt, tip tarayan factory’lere göre AOT dostudur.
- Kaynak üretilmiş JSON için belgelenmiş options→context yolu vardır.

### Ödünleşimler

- Tüketici her SmartEnum domain tipini açıkça kaydetmelidir.
- Value mode belgelenen `TValue` matrisiyle sınırlıdır.
- Nullability anotasyonları converter tarafından zorlanmaz.
- Attribute kaydı ertelenmiştir.
- Entegrasyon paketi için AOT/trim ayrı kanıt ister.

## Test ve doğrulama beklentileri

MVP doğrulaması şunları kapsamalıdır:

- Desteklenen domain’ler için Name ve Value round-trip.
- Bilinmeyen ad/değer → `JsonException`.
- JSON null → referans tipi varsayılanında null.
- Ordinal büyük/küçük harf duyarlılığı.
- DTO property ve koleksiyonlar.
- Yinelenen kayıt ve read-only korumaları.
- Converter’lar context oluşturulmadan önce kaydedilmiş `JsonSerializerContext`; Metadata zorunlu; Metadata + Serialization smoke.

Paketleme, README/MANIFEST/ROADMAP dil hizası ve release doğrulaması M2.13 work package’larıyla yönetilir; Core ADR-002–ADR-006 kararlarını değiştirmez.

## Referanslar

- Final M2.13 Design Proposal (Product Owner kabulü)
- [ADR-005](ADR-005-lookup-and-equality.tr.md) — Lookup ve Equality API
- [ADR-006](ADR-006-single-nuget-package-distribution.tr.md) — Tek NuGet paketi dağıtımı
- Microsoft dokümantasyonu: System.Text.Json custom converters (`HandleNull`, converter kaydı)
- Microsoft dokümantasyonu: `JsonSerializerContext` options bağlama
- `ADR-007-system-text-json-integration-package.md`
