"""Google Play: dünya geneli yayın durumu ve mağaza sayfası (Android Publisher API, servis hesabı GOOGLE_PLAY_JSON).

Kullanım (CI): python play_world.py <mod>
  check    : yalnız okur — varsayılan dil, sayfa dilleri, görseller, kanallar, kanal ülkeleri, uygulama içi ürünler ve fiyatları
  listings : 5 dilin başlık/kısa/tam açıklamasını yazar, görselleri (docs/store/play/<dil>/) yükler, varsayılan dili en-US yapar
  products : uygulama içi ürün adlarını 5 dile çevirir (fiyatlara dokunmaz)
"""
import glob, json, os, sys
from google.oauth2 import service_account
from google.auth.transport.requests import AuthorizedSession

PKG = os.environ.get("MF_ANDROID_PACKAGE") or "com.kilimgames.minikfabrika"
API = f"https://androidpublisher.googleapis.com/androidpublisher/v3/applications/{PKG}"
UP = f"https://androidpublisher.googleapis.com/upload/androidpublisher/v3/applications/{PKG}"
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "asc"))
from listing import T, PLAY_LOCALES, IAP   # noqa: E402

creds = service_account.Credentials.from_service_account_info(json.loads(os.environ["GOOGLE_PLAY_JSON"]),
                                                              scopes=["https://www.googleapis.com/auth/androidpublisher"])
S = AuthorizedSession(creds)


def call(method, url, ok=(200, 204), **kw):
    r = S.request(method, url, timeout=120, **kw)
    if r.status_code not in ok:
        print("HATA", method, url.replace(API, "").replace(UP, "(yükleme)"), r.status_code, r.text[:700])
        raise SystemExit(1) if kw.pop("fatal", False) else RuntimeError(r.text[:300])
    return r.json() if r.text else {}


def safe(title, fn):
    try:
        return fn()
    except BaseException as e:   # noqa: BLE001
        print(f"[{title}] okunamadı/yazılamadı:", str(e)[:400])


def new_edit():
    return call("POST", API + "/edits", json={})["id"]


def check():
    eid = new_edit()
    try:
        d = safe("ayrıntılar", lambda: call("GET", f"{API}/edits/{eid}/details")) or {}
        print("VARSAYILAN DİL:", d.get("defaultLanguage"), "| e-posta:", d.get("contactEmail"), "| site:", d.get("contactWebsite"))
        ls = (safe("sayfalar", lambda: call("GET", f"{API}/edits/{eid}/listings")) or {}).get("listings", [])
        for l in ls:
            print("SAYFA", l["language"], "| başlık:", l.get("title"), "| kısa:", len(l.get("shortDescription") or ""), "krk | tam:", len(l.get("fullDescription") or ""), "krk")
            for kind in ("phoneScreenshots", "sevenInchScreenshots", "tenInchScreenshots", "featureGraphic", "icon"):
                im = (safe("görsel", lambda: call("GET", f"{API}/edits/{eid}/listings/{l['language']}/{kind}")) or {}).get("images", [])
                if im: print("   ", kind, len(im))
        ts = (safe("kanallar", lambda: call("GET", f"{API}/edits/{eid}/tracks")) or {}).get("tracks", [])
        for t in ts:
            rel = "; ".join(f"{r.get('name')} {r.get('status')} vc={','.join(r.get('versionCodes') or [])}"
                            + (f" ülke-kısıtı={r['countryTargeting']}" if r.get("countryTargeting") else "") for r in t.get("releases", []))
            print("KANAL", t["track"], "|", rel or "sürüm yok")
            ca = safe("ülkeler " + t["track"], lambda: call("GET", f"{API}/edits/{eid}/countryAvailability/{t['track']}"))
            if ca is not None:
                cs = sorted(c["countryCode"] for c in ca.get("countries", []))
                print("   ÜLKE", len(cs), "| dünyanın geri kalanı:", ca.get("restOfWorld"), "| üretimle eş:", ca.get("syncWithProduction"))
                for i in range(0, len(cs), 40): print("     ", " ".join(cs[i:i + 40]))
    finally:
        safe("taslak sil", lambda: call("DELETE", f"{API}/edits/{eid}"))
    products(False)


REGIONS_VERSION = "2025/03"   # ürünün kendi regionsVersion değeri okunabiliyorsa o kullanılır


def money(m):
    return f"{int(m.get('units') or 0) + (m.get('nanos') or 0) / 1e9:g} {m.get('currencyCode')}" if m else "-"


def products(write):
    """Uygulama içi ürünler (tek seferlik ürünler API'si): adlar, ülkeler ve fiyatlar. write=True ise eksik dil adlarını ekler (fiyat ve ülkelere dokunmaz)."""
    out, tok = [], None
    while True:
        r = call("GET", API + "/oneTimeProducts", params={"pageToken": tok} if tok else None)
        out += r.get("oneTimeProducts", [])
        tok = r.get("nextPageToken")
        if not tok: break
    for p in out:
        pid = p["productId"]; langs = sorted(l["languageCode"] for l in p.get("listings", []))
        print("ÜRÜN", pid, "| diller:", ",".join(langs), "| bölge sürümü:", json.dumps(p.get("regionsVersion")))
        for po in p.get("purchaseOptions", []):
            cfg = po.get("regionalPricingAndAvailabilityConfigs", [])
            on = [c for c in cfg if c.get("availability") == "AVAILABLE"]
            by = {c["regionCode"]: c for c in cfg}
            print("   seçenek", po.get("purchaseOptionId"), po.get("state"), "| ülke:", len(on), "/", len(cfg),
                  "| yeni ülkeler:", json.dumps(po.get("newRegionsConfig"), ensure_ascii=False),
                  "|", "; ".join(f"{k}={money(by[k].get('price'))}" for k in ("TR", "US", "DE", "ES", "SA", "GB", "MX") if k in by))
            off = sorted(c["regionCode"] for c in cfg if c.get("availability") != "AVAILABLE")
            if off: print("   KAPALI ülkeler:", " ".join(off))
        if not write or pid not in IAP: continue
        ls = list(p.get("listings", [])); added = []
        for code, lang in PLAY_LOCALES:
            if code in langs: continue
            n, d = IAP[pid][lang]
            ls.append({"languageCode": code, "title": n, "description": d}); added.append(code)
        if not added: continue
        body = {"packageName": PKG, "productId": pid, "listings": ls}
        def put():
            rv = (p.get("regionsVersion") or {}).get("version") or REGIONS_VERSION
            call("PATCH", f"{API}/onetimeproducts/{pid}", params={"updateMask": "listings", "regionsVersion.version": rv}, json=body)
            print("   ürün adı eklendi:", pid, ",".join(added))
        safe("ürün yaz " + pid, put)


def listings(dry=False):
    root = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "docs", "store", "play")
    eid = new_edit()
    try:
        have = {l["language"] for l in call("GET", f"{API}/edits/{eid}/listings").get("listings", [])}
        for code, lang in PLAY_LOCALES:
            t = T[lang]
            call("PUT", f"{API}/edits/{eid}/listings/{code}", json={"language": code, "title": t["name"], "shortDescription": t["short"], "fullDescription": t["desc"].strip()})
            print("sayfa", "güncellendi" if code in have else "EKLENDİ", code)
            folder = os.path.join(root, lang)
            shots = sorted(glob.glob(os.path.join(folder, "phone", "*.png")))
            if len(shots) >= 2:
                call("DELETE", f"{API}/edits/{eid}/listings/{code}/phoneScreenshots")
                for f in shots:
                    call("POST", f"{UP}/edits/{eid}/listings/{code}/phoneScreenshots", params={"uploadType": "media"}, data=open(f, "rb").read(), headers={"Content-Type": "image/png"})
                print("   ekran görüntüsü", len(shots))
            for kind, name in (("featureGraphic", "feature.png"), ("icon", "icon.png")):
                f = os.path.join(folder, name)
                if os.path.exists(f):
                    call("DELETE", f"{API}/edits/{eid}/listings/{code}/{kind}")
                    call("POST", f"{UP}/edits/{eid}/listings/{code}/{kind}", params={"uploadType": "media"}, data=open(f, "rb").read(), headers={"Content-Type": "image/png"})
                    print("  ", kind)
        d = call("GET", f"{API}/edits/{eid}/details")
        if d.get("defaultLanguage") != "en-US":
            call("PATCH", f"{API}/edits/{eid}/details", json={"defaultLanguage": "en-US"})
            print("VARSAYILAN DİL", d.get("defaultLanguage"), "→ en-US")
        v = call("POST", f"{API}/edits/{eid}:validate")
        print("doğrulama tamam")
        if dry:
            call("DELETE", f"{API}/edits/{eid}"); print("DENEME: kaydedilmedi (taslak silindi)"); return
        try:
            call("POST", f"{API}/edits/{eid}:commit")
        except RuntimeError as e:
            if "changesNotSentForReview" not in str(e): raise
            call("POST", f"{API}/edits/{eid}:commit", params={"changesNotSentForReview": "true"})
            print("NOT: değişiklikler kaydedildi ama incelemeye Play Console'dan elle gönderilmeli")
        print("KAYDEDİLDİ (Play incelemesinden sonra görünür)")
    except BaseException:
        safe("taslak sil", lambda: call("DELETE", f"{API}/edits/{eid}"))
        raise


if __name__ == "__main__":
    mode = sys.argv[1] if len(sys.argv) > 1 else "check"
    if mode == "check": check()
    elif mode == "listings": listings()
    elif mode == "listings-dry": listings(True)
    elif mode == "products": products(True)
    else: sys.exit("mod: check | listings | products")
