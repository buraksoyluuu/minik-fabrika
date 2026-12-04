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

## Sürüm
Minik Fabrika kendi reposunda, kendi anahtarlarıyla derlenir; başka bir projeye bağımlılığı yoktur.

Actions › **Beta build** › Run workflow (dal ya da etiket seçilir):
- Android: `mf-android-apk-<n>` artifact'ı → telefona elle kurulum. Play için "aab" işaretlenir.
- iOS: Xcode projesi → fastlane → **TestFlight** ("Ekip" dahili grubuna otomatik dağıtılır).

| Tür | Ad | Kaynak |
|---|---|---|
| Secret | `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD` | Unity hesabı / `.ulf` lisans dosyası |
| Secret | `APPSTORE_P8` | App Store Connect › Users and Access › Integrations › "Minik Fabrika CI" anahtarı |
| Secret | `APPLE_DIST_CERT` | Boşsa ilk iOS build'i üretir (`dist-cert` artifact'ı, 1 gün) |
| Secret | `ANDROID_SIGNING` | *Setup signing (bir kez)* iş akışı |
| Secret | `GOOGLE_PLAY_JSON` | İsteğe bağlı, Play internal test |
| Variable | `APPSTORE_KEY_ID` | Yukarıdaki API anahtarının kimliği |
| Variable | `MF_BUNDLE_ID`, `MF_ANDROID_PACKAGE` | Boşsa `app.minikfabrika.game` / `com.kilimgames.minikfabrika` |

Kurallar: repo private; `main` korumalı, `core-tests` geçmeden birleştirilmez; Dependabot action'ları aylık günceller.

## Çocuk güvenliği (MVP)
Reklam SDK'sı, izleme, ATT, hesap, sohbet yok. Kayıt cihazda (A/B + CRC). Satın alma ve dış bağlantılar ebeveyn kapısının arkasında.
