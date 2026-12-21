"""App Store Connect: yeni sürümü (ve hazırdaki uygulama içi ürünleri) incelemeye gönder — API anahtarıyla.

Kullanım (CI): python asc_submit.py <sürüm> [check|submit]
  check  : yalnız durumu yazdırır (sürüm, derleme, ürünler, metinler); hiçbir şey değiştirmez
  submit : sürümü oluşturur/bulur, derlemeyi bağlar, "Yenilikler" ve tanıtım metnini yazar,
           hazır ürünleri incelemeye ekler ve sürümü incelemeye gönderir. Yayın: elle (MANUAL).
"""
import sys, time
from asc_iap import call, app_id, existing

NOTES = ("Kids app (ages 5-10). No account or login is needed. "
         "PARENTAL GATE: all purchases and outbound links are behind a parental gate: Home > key icon (grown-up corner), "
         "or Workshop (Atolye) > Packs > pick a pack > 'Show a grown-up'. "
         "ADS: Google AdMob, used only in a child-directed configuration: every request is tagged child-directed and "
         "under the age of consent, max ad content rating G, non-personalized (contextual) ads only. The app does not use "
         "ATT/IDFA and Firebase Analytics runs with ad-ID collection and ad personalization disabled. Ads are shown only "
         "between activities (end of a shop day, after a puzzle, every third playroom round), never during play, never on "
         "the first day, and at most 5 per day (3 for children under 7). Rewarded ads are optional and disabled for "
         "children under 7. The one-time 'Full Factory' purchase removes all ads. "
         "NEW IN THIS VERSION: store page and in-app purchase names localized in English, Spanish, German and Arabic; "
         "town buildings up to level 5, badge album, new paints, bug fixes.")
FULL_TR = ("Tam Fabrika", "Tüm katlar ve reklamsız oyun. Tek seferlik.")
FULL_EN = ("Full Factory", "All floors and no ads. One-time purchase.")


def text_for(locale):
    """Dil kodu → (yenilikler, tanıtım, açıklama, anahtar kelimeler); listede olmayan dil İngilizceye düşer."""
    from listing import T
    from listing import ASC_LOCALES
    t = T.get(dict(ASC_LOCALES).get(locale, ""), None) or T.get(locale.split("-")[0].lower(), T["en"])
    return t["whatsnew"], t["promo"], t["desc"], t["keywords"]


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

    def app():
        at = call("GET", f"/v1/apps/{aid}")["data"]["attributes"]
        print("UYGULAMA ana dil:", at.get("primaryLocale"), "| ad:", at.get("name"), "| çocuk:", at.get("isOrEverWasMadeForKids"), "| içerik hakları:", at.get("contentRightsDeclaration"))
    safe("uygulama", app)

    def age():
        for inf in call("GET", f"/v1/apps/{aid}/appInfos")["data"]:
            st = inf["attributes"].get("appStoreState") or inf["attributes"].get("state")
            print("YAS BILGISI", st, "| derece:", inf["attributes"].get("appStoreAgeRating"), "| çocuk bandı:", inf["attributes"].get("kidsAgeBand"),
                  "| BR:", inf["attributes"].get("brazilAgeRating"), inf["attributes"].get("brazilAgeRatingV2"))
            d = call("GET", f"/v1/appInfos/{inf['id']}/ageRatingDeclaration")["data"]
            print("   beyan:", "; ".join(f"{k}={v}" for k, v in sorted(d["attributes"].items())))
    safe("yaş beyanı", age)

    def cats():
        for inf in call("GET", f"/v1/apps/{aid}/appInfos", params={"include": "primaryCategory,secondaryCategory,primarySubcategoryOne,primarySubcategoryTwo"}).get("data", []):
            rel = inf.get("relationships", {})
            print("KATEGORI", "; ".join(f"{k}={((rel.get(k) or {}).get('data') or {}).get('id')}" for k in ("primaryCategory", "primarySubcategoryOne", "primarySubcategoryTwo", "secondaryCategory")))
    safe("kategori", cats)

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
            if v is vs[0]:
                for l in ls:
                    la = l["attributes"]
                    print("  ", la["locale"], "| anahtar:", la.get("keywords"), "| destek:", la.get("supportUrl"), "| pazarlama:", la.get("marketingUrl"))
                    try:
                        sets = call("GET", f"/v1/appStoreVersionLocalizations/{l['id']}/appScreenshotSets", params={"include": "appScreenshots", "limit": 20})
                        print("   görseller:", "; ".join(f"{x['attributes']['screenshotDisplayType']}×{len((x.get('relationships', {}).get('appScreenshots', {}).get('data')) or [])}" for x in sets["data"]) or "yok")
                        st = {}
                        for i in sets.get("included", []):
                            if i["type"] == "appScreenshots":
                                k2 = ((i["attributes"].get("assetDeliveryState") or {}).get("state") or "?") + " " + str((i["attributes"].get("imageAsset") or {}).get("width")) + "x" + str((i["attributes"].get("imageAsset") or {}).get("height"))
                                st[k2] = st.get(k2, 0) + 1
                        print("   durumlar:", st)
                    except BaseException as e: print("   görseller okunamadı", str(e)[:120])
    safe("sürüm dilleri", versions)

    def iap():
        for pid, x in existing(aid).items():
            line = [pid, x["attributes"].get("state")]
            try:
                av = call("GET", f"/v2/inAppPurchases/{x['id']}/inAppPurchaseAvailability")
                ts, _ = pages(f"/v1/inAppPurchaseAvailabilities/{av['data']['id']}/availableTerritories", {"limit": 200})
                line += ["yeni ülkeler:", av["data"]["attributes"].get("availableInNewTerritories"), "ülke:", len(ts)]
            except BaseException as e: line += ["ülke bilgisi yok", str(e)[:80]]
            try:
                ps = call("GET", f"/v2/inAppPurchases/{x['id']}/iapPriceSchedule", params={"include": "baseTerritory"})
                bt = ((ps["data"].get("relationships", {}).get("baseTerritory", {}) or {}).get("data") or {}).get("id")
                line += ["taban ülke:", bt]
            except BaseException as e: line += ["fiyat bilgisi yok", str(e)[:80]]
            try:
                ls = call("GET", f"/v2/inAppPurchases/{x['id']}/inAppPurchaseLocalizations", params={"limit": 50})["data"]
                line += ["diller:", ",".join(l["attributes"]["locale"] for l in ls)]
            except BaseException as e: line += ["dil bilgisi yok"]
            print("URUN", *line)
    safe("ürünler", iap)

    def prices():
        for pid, x in existing(aid).items():
            out = [pid]
            for kind in ("manualPrices", "automaticPrices"):
                try:
                    prm = {"include": "inAppPurchasePricePoint,territory", "limit": 50}
                    if kind == "automaticPrices": prm["filter[territory]"] = "TUR,DEU,ESP,SAU,GBR,MEX"
                    ps = call("GET", f"/v1/inAppPurchasePriceSchedules/{x['id']}/{kind}", params=prm)
                    pp = {i["id"]: i["attributes"] for i in ps.get("included", []) if i["type"] == "inAppPurchasePricePoints"}
                    for d in ps.get("data", []):
                        rel = d.get("relationships", {})
                        ppid = ((rel.get("inAppPurchasePricePoint", {}) or {}).get("data") or {}).get("id"); tid = ((rel.get("territory", {}) or {}).get("data") or {}).get("id")
                        if d["attributes"].get("endDate"): continue
                        out.append(f"{tid}={pp.get(ppid, {}).get('customerPrice')}{'*' if kind == 'manualPrices' else ''}")
                except BaseException as e: out.append(kind + " okunamadı " + str(e)[:60])
            print("FIYAT", *out, "(* elle)")
    safe("fiyatlar", prices)


def worldfix(aid, ver):
    """Dünya geneli mağaza sayfası: sürümü hazırlar, 5 dilin sayfasını yazar, ana dili İngilizce yapar, ürün adlarını çevirir.
    İncelemeye GÖNDERMEZ (onu submit yapar). Yeniden çalıştırılabilir."""
    from listing import T, ASC_LOCALES, IAP, check
    bad = check()
    if bad: sys.exit("metin sınırı aşıldı: " + "; ".join(bad))
    v = find_or_create_version(aid, ver, True)
    vid = v["id"]
    print("düzenlenen sürüm", ver, vid)

    # sürüm sayfaları (açıklama, anahtar kelime, tanıtım, yenilikler)
    locs = {l["attributes"]["locale"]: l for l in call("GET", f"/v1/appStoreVersions/{vid}/appStoreVersionLocalizations", params={"limit": 50})["data"]}
    base = (locs.get("tr") or next(iter(locs.values())))["attributes"]
    urls = {k: base.get(k) for k in ("supportUrl", "marketingUrl") if base.get(k)}
    for code, lang in ASC_LOCALES:
        t = T[lang]
        attrs = dict({"description": t["desc"], "keywords": t["keywords"], "promotionalText": t["promo"], "whatsNew": t["whatsnew"]}, **urls)
        if code in locs:
            call("PATCH", f"/v1/appStoreVersionLocalizations/{locs[code]['id']}", {"data": {"type": "appStoreVersionLocalizations", "id": locs[code]["id"], "attributes": attrs}})
            print("sürüm sayfası güncellendi", code)
        else:
            call("POST", "/v1/appStoreVersionLocalizations", {"data": {"type": "appStoreVersionLocalizations", "attributes": dict(attrs, locale=code),
                 "relationships": {"appStoreVersion": {"data": {"type": "appStoreVersions", "id": vid}}}}})
            print("sürüm sayfası EKLENDİ", code)

    # uygulama bilgisi (ad, alt başlık, gizlilik adresi)
    infos = call("GET", f"/v1/apps/{aid}/appInfos")["data"]
    live = ("READY_FOR_SALE", "READY_FOR_DISTRIBUTION", "ACCEPTED")
    edit = [i for i in infos if (i["attributes"].get("state") or i["attributes"].get("appStoreState")) not in live] or infos
    inf = edit[0]
    print("uygulama bilgisi", inf["id"], inf["attributes"].get("state") or inf["attributes"].get("appStoreState"))
    def info_locs():
        return {l["attributes"]["locale"]: l for l in call("GET", f"/v1/appInfos/{inf['id']}/appInfoLocalizations", params={"limit": 50})["data"]}
    il = info_locs()
    for code, lang in ASC_LOCALES:
        t = T[lang]
        attrs = {"name": t["name"], "subtitle": t["subtitle"], "privacyPolicyUrl": t["privacy"]}
        try:
            if code not in il:
                call("POST", "/v1/appInfoLocalizations", {"data": {"type": "appInfoLocalizations", "attributes": dict(attrs, locale=code),
                     "relationships": {"appInfo": {"data": {"type": "appInfos", "id": inf["id"]}}}}})
                print("uygulama bilgisi EKLENDİ", code)
            else:
                call("PATCH", f"/v1/appInfoLocalizations/{il[code]['id']}", {"data": {"type": "appInfoLocalizations", "id": il[code]["id"], "attributes": attrs}})
                print("uygulama bilgisi güncellendi", code)
        except BaseException as e:
            print("uygulama bilgisi YAZILAMADI", code, str(e)[:200])

    # ana dil: İngilizce (çevirisi olmayan ülkelerde sayfa İngilizce görünsün)
    try:
        cur = call("GET", f"/v1/apps/{aid}")["data"]["attributes"].get("primaryLocale")
        if cur != "en-US":
            call("PATCH", f"/v1/apps/{aid}", {"data": {"type": "apps", "id": aid, "attributes": {"primaryLocale": "en-US"}}})
            print("ANA DİL", cur, "→ en-US")
        else:
            print("ana dil zaten en-US")
    except BaseException as e:
        print("ANA DİL DEĞİŞMEDİ:", str(e)[:300])

    # uygulama içi ürünlerin adları (eksik dilleri ekle; onaylı adlara dokunma)
    for pid, x in existing(aid).items():
        per = IAP.get(pid)
        if not per: continue
        try:
            have = {l["attributes"]["locale"] for l in call("GET", f"/v2/inAppPurchases/{x['id']}/inAppPurchaseLocalizations", params={"limit": 50})["data"]}
        except BaseException as e:
            print("ürün dilleri okunamadı", pid); continue
        for code, lang in ASC_LOCALES:
            if code in have or (code == "tr" and any(h.startswith("tr") for h in have)): continue
            n, d = per[lang]
            try:
                call("POST", "/v1/inAppPurchaseLocalizations", {"data": {"type": "inAppPurchaseLocalizations", "attributes": {"locale": code, "name": n, "description": d},
                     "relationships": {"inAppPurchaseV2": {"data": {"type": "inAppPurchases", "id": x["id"]}}}}})
                print("ürün adı EKLENDİ", pid, code)
            except BaseException as e:
                print("ürün adı eklenemedi", pid, code, str(e)[:160])
    print("WORLDFIX BİTTİ")


# Türkiye fiyatları (piyasa araştırması, 17 Ara 2026): ABD fiyatının ~yarısı (TR medyanı −%49), Google Play ile aynı.
# Apple'ın 3 Aralık 2026 zammından sonra otomatik eşdeğerler ₺199,99 / ₺119,99 / ₺499,99'a çıkmıştı.
TR_PRICES = {"minikfabrika.full": ["99.99"], "minikfabrika.allpacks": ["209.99", "199.99"], "minikfabrika.pack.": ["49.99"]}


def tr_targets(pid):
    for k, v in TR_PRICES.items():
        if pid == k or (k.endswith(".") and pid.startswith(k)): return v
    return None


def price_points(iap_id, terr):
    ps, _ = pages(f"/v2/inAppPurchases/{iap_id}/pricePoints", {"filter[territory]": terr, "limit": 200})
    return {p["attributes"]["customerPrice"]: p["id"] for p in ps}


def manual_prices(iap_id):
    """Geçerli (bitiş tarihi olmayan) elle fiyatlar: {ülke: (fiyat noktası kimliği, müşteri fiyatı)}."""
    out, url, prm = {}, f"/v1/inAppPurchasePriceSchedules/{iap_id}/manualPrices", {"include": "inAppPurchasePricePoint,territory", "limit": 200}
    while url:
        r = call("GET", url, params=prm); prm = None
        pp = {i["id"]: i["attributes"] for i in r.get("included", []) if i["type"] == "inAppPurchasePricePoints"}
        for d in r.get("data", []):
            if d["attributes"].get("endDate"): continue
            rel = d.get("relationships", {})
            ppid = ((rel.get("inAppPurchasePricePoint", {}) or {}).get("data") or {}).get("id"); tid = ((rel.get("territory", {}) or {}).get("data") or {}).get("id")
            if tid and ppid: out[tid] = (ppid, pp.get(ppid, {}).get("customerPrice"))
        url = (r.get("links", {}).get("next") or "").replace("https://api.appstoreconnect.apple.com", "") or None
    return out


def tr_prices(aid, write):
    """Türkiye fiyatlarını oku (prices) ya da TR_PRICES'a eşitle (trprice). Taban ülke ve diğer elle fiyatlar korunur."""
    shown = False
    for pid, x in sorted(existing(aid).items()):
        iid = x["id"]
        ps = call("GET", f"/v2/inAppPurchases/{iid}/iapPriceSchedule", params={"include": "baseTerritory"})
        base = ((ps["data"].get("relationships", {}).get("baseTerritory", {}) or {}).get("data") or {}).get("id")
        man = manual_prices(iid)
        auto = {}
        try:
            r = call("GET", f"/v1/inAppPurchasePriceSchedules/{iid}/automaticPrices", params={"include": "inAppPurchasePricePoint,territory", "limit": 50, "filter[territory]": "TUR"})
            pp = {i["id"]: i["attributes"] for i in r.get("included", []) if i["type"] == "inAppPurchasePricePoints"}
            for d in r.get("data", []):
                if d["attributes"].get("endDate"): continue
                ppid = ((d.get("relationships", {}).get("inAppPurchasePricePoint", {}) or {}).get("data") or {}).get("id")
                auto["TUR"] = pp.get(ppid, {}).get("customerPrice")
        except BaseException as e: auto["TUR"] = "okunamadı " + str(e)[:60]
        tur = price_points(iid, "TUR")
        if not shown:
            shown = True
            near = sorted((float(k), k) for k in tur if 29 <= float(k) <= 320)
            print("TR FIYAT NOKTALARI (29–320):", " ".join(k for _, k in near))
        want = next((t for t in (tr_targets(pid) or []) if t in tur or t + "0" in tur), None)
        cur = man.get("TUR", (None, None))[1] or auto.get("TUR")
        print("FIYAT", pid, "| taban:", base, "| elle:", ", ".join(f"{t}={v[1]}" for t, v in sorted(man.items())), "| TR şimdi:", cur, "| TR hedef:", want)
        if not write or not want: continue
        if cur and float(cur) == float(want): print("   zaten eşit"); continue
        if base not in man: print("   DUR: taban ülke fiyatı elle listede yok, dokunulmadı"); continue
        new = dict((t, v[0]) for t, v in man.items()); new["TUR"] = tur.get(want) or tur.get(want + "0")
        ids = {t: "${p%d}" % i for i, t in enumerate(sorted(new))}
        call("POST", "/v1/inAppPurchasePriceSchedules", {
            "data": {"type": "inAppPurchasePriceSchedules",
                     "relationships": {"inAppPurchase": {"data": {"type": "inAppPurchases", "id": iid}},
                                       "baseTerritory": {"data": {"type": "territories", "id": base}},
                                       "manualPrices": {"data": [{"type": "inAppPurchasePrices", "id": ids[t]} for t in sorted(new)]}}},
            "included": [{"type": "inAppPurchasePrices", "id": ids[t], "attributes": {"startDate": None},
                          "relationships": {"inAppPurchasePricePoint": {"data": {"type": "inAppPurchasePricePoints", "id": new[t]}}}} for t in sorted(new)]})
        after = manual_prices(iid)
        print("   YAZILDI → elle:", ", ".join(f"{t}={v[1]}" for t, v in sorted(after.items())))


def main():
    ver = sys.argv[1]
    mode = sys.argv[2] if len(sys.argv) > 2 else "check"
    if mode in ("prices", "trprice"):   # Türkiye fiyatları: prices yalnız okur, trprice TR_PRICES'a eşitler
        return tr_prices(app_id(), mode == "trprice")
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
    if mode == "worldfix":   # dünya geneli mağaza sayfasını yazar (5 dil, ana dil İngilizce); incelemeye göndermez
        return worldfix(app_id(), ver)
    if mode == "promo":   # yalnız tanıtım metni (sürüm gerektirmez): yayındaki sürümün dillerine listing.py'deki promo'yu yazar
        aid = app_id()
        v = find_or_create_version(aid, ver, False)
        if not v: sys.exit("sürüm yok")
        for l in call("GET", f"/v1/appStoreVersions/{v['id']}/appStoreVersionLocalizations", params={"limit": 50})["data"]:
            loc = l["attributes"]["locale"]
            if not loc.startswith("en"): continue
            promo = text_for(loc)[1]
            call("PATCH", f"/v1/appStoreVersionLocalizations/{l['id']}", {"data": {"type": "appStoreVersionLocalizations", "id": l["id"], "attributes": {"promotionalText": promo}}})
            print("PROMO", loc, call("GET", f"/v1/appStoreVersionLocalizations/{l['id']}")["data"]["attributes"]["promotionalText"])
        return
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
        line = ["ürün", pid, x["attributes"].get("state")]
        try:
            ls = call("GET", f"/v2/inAppPurchases/{x['id']}/inAppPurchaseLocalizations", params={"limit": 50})["data"]
            st = {}
            for l in ls: st.setdefault(l["attributes"].get("state"), []).append(l["attributes"]["locale"])
            line += [f"{k}: {','.join(v)}" for k, v in st.items()]
        except BaseException as e: line.append("dil durumu okunamadı")
        print(*line)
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
        wn, promo, desc, kw = text_for(l["attributes"]["locale"])
        call("PATCH", f"/v1/appStoreVersionLocalizations/{l['id']}", {"data": {"type": "appStoreVersionLocalizations",
             "id": l["id"], "attributes": {"whatsNew": wn, "promotionalText": promo, "description": desc, "keywords": kw}}})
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

    # hazır ürünleri incelemeye ekle (sürümle birlikte incelenir). Onaylı ürünün yeni dil adları da taslak olarak bekler:
    # onlar için de gönderim denenir (Apple kabul etmezse yazılır, sürüm gönderimi sürer).
    def draft_langs(x):
        try:
            ls = call("GET", f"/v2/inAppPurchases/{x['id']}/inAppPurchaseLocalizations", params={"limit": 50})["data"]
            return any(l["attributes"].get("state") == "PREPARE_FOR_SUBMISSION" for l in ls)
        except BaseException:
            return False
    for pid, x in iaps.items():
        if x["attributes"].get("state") == "READY_TO_SUBMIT" or draft_langs(x):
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
