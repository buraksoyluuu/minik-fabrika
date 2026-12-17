"""App Store Connect: yeni sürümü (ve hazırdaki uygulama içi ürünleri) incelemeye gönder — API anahtarıyla.

Kullanım (CI): python asc_submit.py <sürüm> [check|submit]
  check  : yalnız durumu yazdırır (sürüm, derleme, ürünler, metinler); hiçbir şey değiştirmez
  submit : sürümü oluşturur/bulur, derlemeyi bağlar, "Yenilikler" ve tanıtım metnini yazar,
           hazır ürünleri incelemeye ekler ve sürümü incelemeye gönderir. Yayın: elle (MANUAL).
"""
import sys, time
from asc_iap import call, app_id, existing

TEXTS = {
    # dil öneki: (yenilikler, tanıtım metni)
    "tr": ("Yeni!\n• Oyuncağına kendi ismini yaz.\n• Rozet rafı: kazandığın rozetler vitrinde.\n"
           "• Binaları büyütünce yeni parça, tema ve ek jeton kazanırsın.\n"
           "• Oyun odasında her tur bir yenilik: altın top, çift yıldız, zıplayan sepet.\n"
           "• Okumayanlar için resimli sipariş ve tekrar dinle düğmesi.\n"
           "• Bulmacada ters çizilen yol kendiliğinden düzelir, ipucu parçayı yerine koyar.\n"
           "• Ebeveyn köşesinde yaş ve dil ayarı; birçok hata düzeltmesi.",
           "Üret, boya, sat, kasabanı büyüt ve süsle! Kendi oyuncaklarını tasarla, müşterilerin siparişlerini yetiştir."),
    "en": ("New!\n• Type your own name for your toy.\n• Badge shelf: see the badges you won in the showcase.\n"
           "• Growing a building now gives a new part, a room theme or extra coins.\n"
           "• Something new every playroom round: golden ball, double stars, hopping basket.\n"
           "• Picture orders and a listen-again button for children who cannot read yet.\n"
           "• Puzzles: a path drawn backwards fixes itself and hints place the piece.\n"
           "• Age and language settings in the parents' corner; many fixes.",
           "Make, paint, sell, grow and decorate your town! Design your own toys and fill your customers' orders."),
}
NOTES = ("Kids app (ages 5-10). All purchases and outbound links are behind a parental gate: "
         "Workshop (Atölye) > Packs > pick a pack > 'Show a grown-up', or Home > key icon (parents' corner). "
         "Ads are non-personalized, child-directed, and only between activities. No account or login needed.")
DESC_TR = """Minik Fabrika'da çocuğunuz kendi oyuncak kasabasını kurar!

OYUNCAK DÜKKÂNI
Sevimli müşteriler gelir, balonda ne istediklerini gösterir. Çocuk kalıpla keser, boyar, oyuncağı teslim eder ve jeton kazanır. Her gün yeni müşteriler, gün sonunda yıldızlar.

ATÖLYE
Gövdeni seç, rengini boya; göz, şapka, teker, kanat ekle ve kendi oyuncağını tasarla. Müşteriler özel sipariş verir: istenen renk ve parça parlar, çocuk doğru oyuncağı yapınca sipariş teslim edilir.

DÜKKÂNDA SAT, KASABANI BÜYÜT VE SÜSLE
Tasarladığın oyuncağın kopyasını dükkânda sat, jeton kazan. Jetonlarla dükkânını, fabrikanı, atölyeni, oyun odanı ve vitrinini büyüt; her büyütme yeni parçalar açar. Ağaç, çiçek, balon, fener, bank ve çeşmeyle kasabanı süsle; kasaban tamamlanınca şenlik! Oyuncak alan müşteriler geri gelip teşekkür eder.

FABRİKA BULMACALARI
Bantları yerleştir, oyuncakları kolilere ulaştır. Adım adım zorlaşan, sıra ve yön mantığı geliştiren bulmacalar.

VİTRİN VE OYUN ODASI
En sevdiğin oyuncakları vitrine koy, dokununca dans etsinler; her gün bir ziyaretçi gelir. Oyun odasında oyuncaklarınla sepet oyunu oyna, turlar biriktikçe atölyede altın ve gümüş boya açılsın.

KOLAY GEZİNME
Vida sıradaki adımı söyler; alttaki resimli çubukla oyunlar arasında tek dokunuşla geçilir. Tüm yönergeler seslidir; okuma bilmeyen çocuklar da oynayabilir.

AİLELER İÇİN
• 5–10 yaş için tasarlandı.
• Satın almalar ve dış bağlantılar ebeveyn kapısının arkasındadır.
• Ebeveyn köşesinde haftalık özet: tasarımlar, siparişler, bulmacalar, oyun süresi (veriler cihazda kalır).
• Reklamlar kişiselleştirilmez, yalnız etkinlik aralarında gösterilir; ilk gün reklam yoktur.
• Tam Fabrika tek seferlik satın alımla tüm katları açar ve reklamları kaldırır.
• Dinozor, Uzay, Masal ve Deniz tema paketleri isteğe bağlıdır; her biri bir kez ücretsiz denenebilir.
• Türkçe, İngilizce, İspanyolca, Almanca ve Arapça.
"""
FULL_TR = ("Tam Fabrika", "Tüm katlar ve reklamsız oyun. Tek seferlik.")
FULL_EN = ("Full Factory", "All floors and no ads. One-time purchase.")


def text_for(locale):
    return TEXTS.get(locale.split("-")[0].lower(), TEXTS["en"])


def find_build(aid, ver):
    d = call("GET", "/v1/builds", params={"filter[app]": aid, "filter[preReleaseVersion.version]": ver,
                                          "sort": "-uploadedDate", "limit": 5})
    for b in d["data"]:
        a = b["attributes"]
        print("derleme", a.get("version"), a.get("processingState"), a.get("expired"))
        if a.get("processingState") == "VALID" and not a.get("expired"):
            return b
    return None


def find_or_create_version(aid, ver, create):
    d = call("GET", f"/v1/apps/{aid}/appStoreVersions", params={"filter[platform]": "IOS", "limit": 20})
    for v in d["data"]:
        a = v["attributes"]
        print("sürüm", a["versionString"], a.get("appStoreState") or a.get("appVersionState"))
    for v in d["data"]:
        if v["attributes"]["versionString"] == ver:
            return v
    editable = [v for v in d["data"] if (v["attributes"].get("appStoreState") or "") in
                ("PREPARE_FOR_SUBMISSION", "DEVELOPER_REJECTED", "REJECTED", "METADATA_REJECTED")]
    if not create:
        return None
    if editable:   # düzenlenebilir eski sürüm varsa numarasını güncelle
        v = editable[0]
        call("PATCH", f"/v1/appStoreVersions/{v['id']}", {"data": {"type": "appStoreVersions", "id": v["id"],
             "attributes": {"versionString": ver, "releaseType": "MANUAL"}}})
        return v
    r = call("POST", "/v1/appStoreVersions", {"data": {"type": "appStoreVersions",
        "attributes": {"platform": "IOS", "versionString": ver, "releaseType": "MANUAL"},
        "relationships": {"app": {"data": {"type": "apps", "id": aid}}}}})
    return r["data"]


def cancel(aid, ver):
    d = call("GET", "/v1/reviewSubmissions", params={"filter[app]": aid, "filter[platform]": "IOS", "limit": 20})
    for rs in d["data"]:
        st = rs["attributes"].get("state")
        print("inceleme gönderimi", rs["id"], st)
        if st in ("WAITING_FOR_REVIEW", "IN_REVIEW", "READY_FOR_REVIEW", "UNRESOLVED_ISSUES"):
            call("PATCH", f"/v1/reviewSubmissions/{rs['id']}", {"data": {"type": "reviewSubmissions", "id": rs["id"],
                 "attributes": {"canceled": True}}})
            print("GERİ ÇEKİLDİ", rs["id"])
    time.sleep(8)
    find_or_create_version(aid, ver, False)
    for pid, x in existing(aid).items():
        print("ürün", pid, x["attributes"].get("state"))


def pages(path, params=None):
    """Sayfalı listeyi sonuna kadar oku."""
    out, inc, nxt, first = [], [], path, True
    while nxt:
        r = call("GET", nxt, params=params if first else None); first = False
        out += r.get("data", []); inc += r.get("included", [])
        nxt = (r.get("links", {}).get("next") or "").replace("https://api.appstoreconnect.apple.com", "") or None
    return out, inc


def world(aid, ver):
    """Dünya geneli yayın durumu: hiçbir şey değiştirmez."""
    def safe(title, fn):
        try: fn()
        except BaseException as e: print("[" + title + "] okunamadı:", str(e)[:300])

    def avail():
        a = call("GET", f"/v2/appAvailabilities/{aid}")["data"]["attributes"]
        print("YENI ULKELERDE OTOMATIK:", a.get("availableInNewTerritories"))
        ts, _ = pages(f"/v2/appAvailabilities/{aid}/territoryAvailabilities", {"limit": 200, "include": "territory"})
        on, off, why = [], [], {}
        for t in ts:
            tid = (t.get("relationships", {}).get("territory", {}).get("data") or {}).get("id") or t["id"]
            at = t["attributes"]
            (on if at.get("available") else off).append(tid)
            for cs in at.get("contentStatuses") or []:
                if cs != "AVAILABLE": why.setdefault(cs, []).append(tid)
        print("ULKE acik", len(on), "kapali", len(off), "| KAPALI:", " ".join(sorted(off)))
        for k2, v2 in sorted(why.items()): print("  DURUM", k2, len(v2), " ".join(sorted(v2))[:900])
    safe("ülkeler", avail)

    def infos():
        for inf in call("GET", f"/v1/apps/{aid}/appInfos")["data"]:
            st = inf["attributes"].get("appStoreState") or inf["attributes"].get("state")
            ls = call("GET", f"/v1/appInfos/{inf['id']}/appInfoLocalizations", params={"limit": 50})["data"]
            print("UYGULAMA BILGISI", st, "|", "; ".join(f"{l['attributes']['locale']}: {l['attributes'].get('name')} / {l['attributes'].get('subtitle')}" for l in ls))
    safe("uygulama bilgisi", infos)

    def versions():
        vs = call("GET", f"/v1/apps/{aid}/appStoreVersions", params={"limit": 5})["data"]
        for v in vs[:3]:
            ls = call("GET", f"/v1/appStoreVersions/{v['id']}/appStoreVersionLocalizations", params={"limit": 50})["data"]
            print("SURUM", v["attributes"]["versionString"], v["attributes"].get("appStoreState"), "| diller:",
                  "; ".join(f"{l['attributes']['locale']} (açıklama {len(l['attributes'].get('description') or '')} krk, anahtar {len(l['attributes'].get('keywords') or '')})" for l in ls))
    safe("sürüm dilleri", versions)

    def iap():
        for pid, x in existing(aid).items():
            line = [pid, x["attributes"].get("state")]
            try:
                av = call("GET", f"/v2/inAppPurchases/{x['id']}/inAppPurchaseAvailability", params={"include": "availableTerritories", "limit[availableTerritories]": 200})
                line += ["yeni ülkeler:", av["data"]["attributes"].get("availableInNewTerritories"), "ülke:", len(av.get("included", []))]
            except BaseException as e: line += ["ülke bilgisi yok", str(e)[:80]]
            try:
                ps = call("GET", f"/v2/inAppPurchases/{x['id']}/iapPriceSchedule", params={"include": "baseTerritory,manualPrices", "limit[manualPrices]": 50})
                bt = ((ps["data"].get("relationships", {}).get("baseTerritory", {}) or {}).get("data") or {}).get("id")
                line += ["taban ülke:", bt, "elle fiyat:", len([i for i in ps.get("included", []) if i["type"] == "inAppPurchasePrices"])]
            except BaseException as e: line += ["fiyat bilgisi yok", str(e)[:80]]
            try:
                ls = call("GET", f"/v2/inAppPurchases/{x['id']}/inAppPurchaseLocalizations", params={"limit": 50})["data"]
                line += ["diller:", ",".join(l["attributes"]["locale"] for l in ls)]
            except BaseException as e: line += ["dil bilgisi yok"]
            print("URUN", *line)
    safe("ürünler", iap)

    def prices():
        full = existing(aid).get("minikfabrika.full")
        if not full: return
        for terr in ("TUR", "USA", "DEU", "ESP", "SAU", "GBR"):
            r = call("GET", f"/v2/inAppPurchases/{full['id']}/pricePoints", params={"filter[territory]": terr, "limit": 1})
            pass
        ps = call("GET", f"/v2/inAppPurchases/{full['id']}/iapPriceSchedule/manualPrices", params={"include": "inAppPurchasePricePoint,territory", "limit": 50})
        pp = {i["id"]: i["attributes"] for i in ps.get("included", []) if i["type"] == "inAppPurchasePricePoints"}
        for d in ps.get("data", []):
            rel = d.get("relationships", {})
            pid = ((rel.get("inAppPurchasePricePoint", {}) or {}).get("data") or {}).get("id"); tid = ((rel.get("territory", {}) or {}).get("data") or {}).get("id")
            print("TAM FABRIKA elle fiyat", tid, pp.get(pid, {}).get("customerPrice"), "başlangıç", d["attributes"].get("startDate"))
        au = call("GET", f"/v2/inAppPurchases/{full['id']}/iapPriceSchedule/automaticPrices", params={"include": "inAppPurchasePricePoint,territory", "filter[territory]": "TUR,USA,DEU,ESP,SAU,GBR", "limit": 50})
        pp = {i["id"]: i["attributes"] for i in au.get("included", []) if i["type"] == "inAppPurchasePricePoints"}
        for d in au.get("data", []):
            rel = d.get("relationships", {})
            pid = ((rel.get("inAppPurchasePricePoint", {}) or {}).get("data") or {}).get("id"); tid = ((rel.get("territory", {}) or {}).get("data") or {}).get("id")
            print("TAM FABRIKA otomatik fiyat", tid, pp.get(pid, {}).get("customerPrice"))
    safe("fiyatlar", prices)


def main():
    ver = sys.argv[1]
    mode = sys.argv[2] if len(sys.argv) > 2 else "check"
    if mode == "cancel":
        return cancel(app_id(), ver)
    if mode == "avail":   # hangi ülkelerde satışta (yalnız okur)
        aid = app_id(); on, off, nxt = [], [], f"/v2/appAvailabilities/{aid}/territoryAvailabilities?limit=200&include=territory"
        try:
            while nxt:
                r = call("GET", nxt)
                for t in r.get("data", []):
                    tid = (t.get("relationships", {}).get("territory", {}).get("data") or {}).get("id") or t["id"]
                    (on if t["attributes"].get("available") else off).append(tid)
                nxt = (r.get("links", {}).get("next") or "").replace("https://api.appstoreconnect.apple.com", "") or None
        except SystemExit as e: print("avail hata:", e)
        print("ULKE acik", len(on), "kapali", len(off)); print("ACIK:", " ".join(sorted(on))[:1500]); print("KAPALI:", " ".join(sorted(off))[:600]); return
    if mode == "world":   # dünya geneli durum (yalnız okur): ülkeler ve engel nedenleri, mağaza sayfası dilleri, ürünlerin ülkeleri, fiyat tabanı
        return world(app_id(), ver)
    if mode == "release":   # onaylanmış (PENDING_DEVELOPER_RELEASE) sürümü yayına al
        aid = app_id()
        v = find_or_create_version(aid, ver, False)
        if not v: sys.exit("sürüm yok")
        call("POST", "/v1/appStoreVersionReleaseRequests", {"data": {"type": "appStoreVersionReleaseRequests",
             "relationships": {"appStoreVersion": {"data": {"type": "appStoreVersions", "id": v["id"]}}}}})
        print("YAYINA ALINDI", ver); time.sleep(8); find_or_create_version(aid, ver, False); return
    go = mode == "submit"
    aid = app_id()
    iaps = existing(aid)
    for pid, x in iaps.items():
        print("ürün", pid, x["attributes"].get("state"))
    build = find_build(aid, ver)
    print("geçerli derleme:", build["attributes"]["version"] if build else None)
    v = find_or_create_version(aid, ver, go)
    if not go:
        return
    if not build:
        sys.exit("1.5.x derlemesi işlenmemiş/bulunamadı")
    vid = v["id"]
    call("PATCH", f"/v1/appStoreVersions/{vid}/relationships/build", {"data": {"type": "builds", "id": build["id"]}})
    print("derleme bağlandı", build["attributes"]["version"])

    # yenilikler + tanıtım metni (tüm diller)
    locs = call("GET", f"/v1/appStoreVersions/{vid}/appStoreVersionLocalizations", params={"limit": 50})["data"]
    for l in locs:
        wn, promo = text_for(l["attributes"]["locale"])
        call("PATCH", f"/v1/appStoreVersionLocalizations/{l['id']}", {"data": {"type": "appStoreVersionLocalizations",
             "id": l["id"], "attributes": dict({"whatsNew": wn, "promotionalText": promo},
                                               **({"description": DESC_TR} if l["attributes"]["locale"].startswith("tr") else {}))}})
        print("metin", l["attributes"]["locale"])

    # inceleme notu
    try:
        rd = call("GET", f"/v1/appStoreVersions/{vid}/appStoreReviewDetail").get("data")
    except Exception:
        rd = None
    if rd:
        call("PATCH", f"/v1/appStoreReviewDetails/{rd['id']}", {"data": {"type": "appStoreReviewDetails", "id": rd["id"],
             "attributes": {"notes": NOTES}}})
        print("inceleme notu güncellendi")

    # Tam Fabrika adı (düzenlenebilirse)
    full = iaps.get("minikfabrika.full")
    if full:
        try:
            ls = call("GET", f"/v2/inAppPurchases/{full['id']}/inAppPurchaseLocalizations")["data"]
            for l in ls:
                n, d = FULL_TR if l["attributes"]["locale"].startswith("tr") else FULL_EN
                call("PATCH", f"/v1/inAppPurchaseLocalizations/{l['id']}", {"data": {"type": "inAppPurchaseLocalizations",
                     "id": l["id"], "attributes": {"name": n, "description": d}}})
            print("Tam Fabrika adı güncellendi")
        except Exception as e:
            print("Tam Fabrika adı değişmedi:", e)

    # hazır ürünleri incelemeye ekle (sürümle birlikte incelenir)
    for pid, x in iaps.items():
        if x["attributes"].get("state") == "READY_TO_SUBMIT":
            try:
                call("POST", "/v1/inAppPurchaseSubmissions", {"data": {"type": "inAppPurchaseSubmissions",
                     "relationships": {"inAppPurchaseV2": {"data": {"type": "inAppPurchases", "id": x["id"]}}}}})
                print("ürün incelemeye eklendi", pid)
            except Exception as e:
                print("ürün eklenemedi", pid, e)

    # sürümü incelemeye gönder
    rs = call("POST", "/v1/reviewSubmissions", {"data": {"type": "reviewSubmissions", "attributes": {"platform": "IOS"},
              "relationships": {"app": {"data": {"type": "apps", "id": aid}}}}})["data"]
    call("POST", "/v1/reviewSubmissionItems", {"data": {"type": "reviewSubmissionItems", "relationships": {
         "reviewSubmission": {"data": {"type": "reviewSubmissions", "id": rs["id"]}},
         "appStoreVersion": {"data": {"type": "appStoreVersions", "id": vid}}}}})
    call("PATCH", f"/v1/reviewSubmissions/{rs['id']}", {"data": {"type": "reviewSubmissions", "id": rs["id"],
         "attributes": {"submitted": True}}})
    print("İNCELEMEYE GÖNDERİLDİ", ver)
    time.sleep(5)
    find_or_create_version(aid, ver, False)
    for pid, x in existing(aid).items():
        print("ürün", pid, x["attributes"].get("state"))


if __name__ == "__main__":
    main()
