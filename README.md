# Minik Fabrika

5–15 yaş, izometrik bant/makine bulmaca oyunu. Unity 6 (6000.0.58f2), iOS + Android, dikey.

## Yapı
| Klasör | İçerik |
|---|---|
| `Core/` | Unity'den bağımsız C# (netstandard2.1): simülasyon, kurallar, profil, kayıt, ebeveyn kapısı, katalog |
| `Core.Tests/` | `dotnet run --project Core.Tests` — 40 simülasyon vektörü + kural/kayıt testleri (UAT kimlikleriyle) |
| `Data/` | Bölümler (k1_001–020), tarifler, şema, test vektörleri, çeviriler (tr/en) — **tek kaynak** |
| `Unity/MinikFabrika/` | Oyun. Sahne/prefab yok: `App` açılışta kodla kurulur, görseller `Resources/art` |
| `Tools/levels` | Python referans simülatör (`sim.py`), doğrulama, önizleme |
| `Tools/art`, `Tools/audio`, `Tools/loc` | Görsel/ses/metin üreticileri |
| `Tools/UnityTypecheck` | Unity katmanının stub'larla derleme kontrolü (CI) |

`Data/` değişince `Unity/.../Resources` altına kopyalanır; CI ikisinin aynı olduğunu kontrol eder.

## Yerel
```
dotnet run --project Core.Tests
dotnet build Tools/UnityTypecheck/MinikFabrika.UnityTypecheck.csproj
cd Tools/levels && python validate_levels.py
```
Unity Hub › Add › `Unity/MinikFabrika` → menü **Minik Fabrika › Proje ayarlarını uygula** → Play.

## Sürüm (Kilim ile aynı akış)
Actions › **Beta build** › Run workflow (`android` / `ios` / `both`):
- Android: `mf-android-apk` artifact'ı → telefona elle kurulum. AAB de üretilir.
- iOS: Xcode projesi → fastlane → **TestFlight**.

Gerekenler (repo Settings):
- Secrets: `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`, `APPSTORE_P8`, `APPLE_DIST_CERT` (Kilim'dekilerle aynı), `ANDROID_SIGNING` (*Setup signing* iş akışı bir kez üretir), `GOOGLE_PLAY_JSON` (isteğe bağlı).
- Variables: `MF_BUNDLE_ID` (iOS), `MF_ANDROID_PACKAGE` (Android). Boşsa `app.minikfabrika.game` / `com.kilimgames.minikfabrika`.
- App Store Connect'te bu bundle ID ile uygulama kaydı (TestFlight yüklemesi için şart).

## Çocuk güvenliği (MVP)
Reklam SDK'sı, izleme, ATT, hesap, sohbet yok. Kayıt cihazda (A/B + CRC). Satın alma ve dış bağlantılar ebeveyn kapısının arkasında.
