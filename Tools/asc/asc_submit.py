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
    "tr": ("Büyük güncelleme!\n• Minik Kasaba: jeton topla, dükkânını, fabrikanı ve atölyeni büyüt.\n"
           "• Atölye: kendi oyuncağını tasarla, boya, dükkânda sat.\n• Özel siparişler ve vitrin.\n"
           "• Vida sıradaki adımı gösterir; alttaki çubukla oyunlar arasında kolayca geç.\n"
           "• Dinozor, uzay, masal ve deniz tema paketleri (ebeveyn kapısının arkasında).\n• Daha az ve daha seyrek reklam.",
           "Üret, boya, sat, kasabanı büyüt! Kendi oyuncaklarını tasarla, müşterilerin siparişlerini yetiştir."),
    "en": ("Big update!\n• Tiny Town: earn coins and grow your shop, factory and workshop.\n"
           "• Workshop: design your own toy, paint it and sell it in the shop.\n• Special orders and a showcase.\n"
           "• Vida shows the next step; switch games easily with the bottom bar.\n"
           "• Dino, space, fairy and sea theme packs (behind a parental gate).\n• Fewer, gentler ads.",
           "Make, paint, sell and grow your town! Design your own toys and fill your customers' orders."),
    "es": ("¡Gran actualización!\n• Pequeño pueblo: gana monedas y haz crecer tu tienda, fábrica y taller.\n"
           "• Taller: diseña tu juguete, píntalo y véndelo.\n• Pedidos especiales y vitrina.\n"
           "• Vida te muestra el siguiente paso; cambia de juego con la barra inferior.\n"
           "• Packs de dinosaurios, espacio, cuentos y mar (tras un control parental).\n• Menos anuncios.",
           "¡Fabrica, pinta, vende y haz crecer tu pueblo! Diseña tus juguetes y cumple los pedidos."),
    "de": ("Großes Update!\n• Kleine Stadt: sammle Münzen und baue Laden, Fabrik und Werkstatt aus.\n"
           "• Werkstatt: entwirf dein eigenes Spielzeug, male es an und verkaufe es.\n• Sonderbestellungen und Vitrine.\n"
           "• Vida zeigt den nächsten Schritt; wechsle Spiele über die untere Leiste.\n"
           "• Themenpakete Dino, Weltraum, Märchen und Meer (hinter einer Elternsperre).\n• Weniger Werbung.",
           "Bauen, malen, verkaufen und die Stadt wachsen lassen! Entwirf eigene Spielzeuge und erfülle Bestellungen."),
    "ar": ("تحديث كبير!\n• البلدة الصغيرة: اجمع العملات وكبّر متجرك ومصنعك وورشتك.\n"
           "• الورشة: صمّم لعبتك ولوّنها وبِعها في المتجر.\n• طلبات خاصة وواجهة عرض.\n"
           "• فيدا تُظهر الخطوة التالية، وانتقل بين الألعاب من الشريط السفلي.\n"
           "• حزم الديناصورات والفضاء والحكايات والبحر (خلف بوابة الأهل).\n• إعلانات أقل.",
           "اصنع، لوّن، بِع وكبّر بلدتك! صمّم ألعابك ولبِّ طلبات الزبائن."),
}
NOTES = ("Kids app (ages 5-10). All purchases and outbound links are behind a parental gate: "
         "Workshop (Atölye) > Packs > pick a pack > 'Show a grown-up', or Home > key icon (parents' corner). "
         "Ads are non-personalized, child-directed, and only between activities. No account or login needed.")
DESC_TR = """Minik Fabrika'da çocuğunuz kendi oyuncak kasabasını kurar!

OYUNCAK DÜKKÂNI
Sevimli müşteriler gelir, balonda ne istediklerini gösterir. Çocuk kalıpla keser, boyar, oyuncağı teslim eder ve jeton kazanır. Her gün yeni müşteriler, gün sonunda yıldızlar.

ATÖLYE
Gövdeni seç, rengini boya; göz, şapka, teker, kanat ekle ve kendi oyuncağını tasarla. Müşteriler özel sipariş verir: istenen renk ve parça parlar, çocuk doğru oyuncağı yapınca sipariş teslim edilir.

DÜKKÂNDA SAT, KASABANI BÜYÜT
Tasarladığın oyuncağın kopyasını dükkânda sat, jeton kazan. Jetonlarla dükkânını, fabrikanı, atölyeni, oyun odanı ve vitrinini büyüt; her büyütme yeni parçalar açar.

FABRİKA BULMACALARI
Bantları yerleştir, oyuncakları kolilere ulaştır. Adım adım zorlaşan, sıra ve yön mantığı geliştiren bulmacalar.

VİTRİN VE OYUN ODASI
En sevdiğin oyuncakları vitrine koy, dokununca dans etsinler. Oyun odasında oyuncaklarınla sepet oyunu oyna.

KOLAY GEZİNME
Vida sıradaki adımı söyler; alttaki resimli çubukla oyunlar arasında tek dokunuşla geçilir. Tüm yönergeler seslidir; okuma bilmeyen çocuklar da oynayabilir.

AİLELER İÇİN
• 5–10 yaş için tasarlandı.
• Satın almalar ve dış bağlantılar ebeveyn kapısının arkasındadır.
• Reklamlar kişiselleştirilmez, yalnız etkinlik aralarında gösterilir; ilk gün reklam yoktur.
• Tam Fabrika tek seferlik satın alımla tüm katları açar ve reklamları kaldırır.
• Dinozor, Uzay, Masal ve Deniz tema paketleri isteğe bağlıdır.
• Türkçe, İngilizce, İspanyolca, Almanca ve Arapça.
"""
FULL_TR = ("Tam Fabrika", "Tüm katlar, gelecek katlar ve reklamsız oyun. Tek seferlik.")
FULL_EN = ("Full Factory", "All floors, future floors and no ads. One-time purchase.")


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


def main():
    ver = sys.argv[1]
    mode = sys.argv[2] if len(sys.argv) > 2 else "check"
    if mode == "cancel":
        return cancel(app_id(), ver)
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
