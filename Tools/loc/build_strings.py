#!/usr/bin/env python3
"""Minik Fabrika metin tablosu. Tek kaynak: bu dosya. Çıktı: strings.csv (Unity Localization içe aktarma),
tr.json, en.json. Kurallar: {n} gibi yer tutucular iki dilde aynı; max = karakter sınırı (UI)."""
import csv, json, os
HERE = os.path.dirname(os.path.abspath(__file__))

S = []  # (key, context, tr, en, max)
def s(key, ctx, tr, en, mx=0):
    S.append((key, ctx, tr, en, mx))

# ---- genel ----
s("app.name", "Uygulama adı (marka, çevrilmez)", "Minik Fabrika", "Minik Fabrika", 20)
s("common.play", "Buton", "Oyna", "Play", 12)
s("common.start", "Büyük buton (Başlat)", "Başlat", "Start", 10)
s("common.stop", "Çalışırken durdur", "Durdur", "Stop", 10)
s("common.back", "Erişilebilirlik etiketi", "Geri", "Back")
s("common.back_factory", "Erişilebilirlik etiketi", "Fabrikaya dön", "Back to factory")
s("common.ok", "Buton", "Tamam", "OK", 10)
s("common.continue", "Buton", "Devam", "Continue", 12)
s("common.done", "Buton", "Bitti", "Done", 10)
s("common.delete", "Buton", "Sil", "Delete", 10)
s("common.retry", "Buton", "Tekrar dene", "Try again", 16)
s("common.undo", "Erişilebilirlik etiketi", "Geri al", "Undo")
s("common.listen", "Erişilebilirlik etiketi (sesli anlatım)", "Tekrar dinle", "Listen again")
s("common.coins", "Erişilebilirlik etiketi", "{n} jeton", "{n} coins")
s("common.stars", "Erişilebilirlik etiketi", "{n} yıldız", "{n} stars")
s("common.new_badge", "Rozet", "YENİ", "NEW", 6)
s("common.locked", "Erişilebilirlik etiketi", "Kilitli", "Locked")
s("common.internet_needed", "Küçük not", "İnternet gerekir.", "Needs internet.", 30)
# ---- açılış ve yaş ----
s("onb.vida_door", "Açılış, Vida konuşma balonu", "Ben Vida! Kapı kilitli. Bandı çevirip açar mısın?", "I'm Vida! The door is locked. Can you turn the belt to open it?", 70)
s("onb.turn_belt", "Erişilebilirlik etiketi", "Bandı çevir", "Turn the belt")
s("age.title", "Yaş ekranı başlık", "Kaç yaşındasın?", "How old are you?", 24)
s("age.sub", "Yaş ekranı alt metin", "Fabrikayı sana göre ayarlayalım. İstediğin zaman değiştirebilirsin.", "Let's set up the factory for you. You can change it anytime.", 80)
s("age.13plus", "Yaş düğmesi", "13+", "13+", 4)
s("age.mode_title", "Küçük başlık", "Seçimine göre mod", "Your mode", 24)
s("mode.apprentice", "Mod adı (5–8)", "Çırak", "Apprentice", 12)
s("mode.apprentice_desc", "Mod açıklaması", "Bantların yarısı hazır, sesli ipucu", "Half the belts ready, spoken hints", 40)
s("mode.engineer", "Mod adı (9–12)", "Mühendis", "Engineer", 12)
s("mode.engineer_desc", "Mod açıklaması", "Boş ızgara, ★ hedefi", "Empty grid, star goals", 40)
s("mode.master", "Mod adı (13+)", "Usta", "Master", 12)
s("mode.master_desc", "Mod açıklaması", "Haftalık bölüm ve sıralama", "Weekly level and ranking", 40)
s("age.privacy_note", "Yaş ekranı alt not", "Yaş cihazda kalır, sunucuya gitmez. 13 altında kişisel veri ve kişiselleştirilmiş reklam yok.", "Your age stays on this device. Under 13: no personal data and no personalized ads.", 110)
# ---- fabrika ----
s("factory.floor_n", "Kat etiketi", "{n}. KAT", "FLOOR {n}", 10)
s("factory.floor1_name", "Kat adı", "Oyuncakçı", "Toy Shop", 14)
s("factory.floor2_name", "Kat adı", "Araba Atölyesi", "Car Works", 16)
s("factory.order_board", "Sipariş panosu başlık", "SİPARİŞ PANOSU", "ORDER BOARD", 16)
s("factory.level_n", "Bölüm etiketi", "Bölüm {n}", "Level {n}", 12)
s("factory.shelf", "Raf butonu", "Raf {a}/{b}", "Shelf {a}/{b}", 14)
s("factory.workshop_locked", "Atölye butonu kilitli", "Atölye · {n}. bölüm", "Workshop · level {n}", 22)
s("factory.workshop", "Atölye butonu", "Atölye", "Workshop", 12)
s("factory.decor_progress", "Alt kart", "Kat dekoru", "Floor decor", 16)
s("factory.decor_slot_empty", "Erişilebilirlik etiketi", "Boş dekor yuvası: dekor seç", "Empty decor spot: choose decor")
s("factory.vida_new_order", "Vida balonu", "Yeni sipariş geldi!", "A new order is here!", 24)
s("factory.vida_all_done", "Vida balonu (tüm bölümler bitti)", "Yeni kat yolda! Bu arada Atölye'de kendi siparişini kur.", "A new floor is coming! Meanwhile, build your own order in the Workshop.", 80)
s("factory.settings", "Erişilebilirlik etiketi", "Ayarlar", "Settings")
s("factory.parent", "Erişilebilirlik etiketi", "Ebeveyn köşesi", "Grown-up corner")
# ---- sipariş ve parçalar ----
for k, tr, en in (("ham", "ham parça", "raw piece"), ("blok", "blok", "block"), ("top", "top", "ball"), ("teker", "teker", "wheel"), ("govde", "gövde", "body"), ("araba", "araba", "car")):
    s(f"shape.{k}", "Parça/oyuncak adı (küçük harf)", tr, en, 12)
for k, tr, en in (("none", "", ""), ("red", "kırmızı", "red"), ("blue", "mavi", "blue"), ("yellow", "sarı", "yellow"), ("green", "yeşil", "green")):
    if k != "none":
        s(f"color.{k}", "Renk sıfatı (küçük harf)", tr, en, 10)
s("order.item", "Sipariş satırı. {color} boş olabilir; TR'de sıfat önde, EN'de de önde", "{color} {shape} ×{n}", "{color} {shape} ×{n}", 24)
s("pattern.red", "Desen açıklaması", "nokta", "dots", 10)
s("pattern.blue", "Desen açıklaması", "çizgi", "stripes", 10)
s("pattern.yellow", "Desen açıklaması", "yıldız", "star", 10)
s("pattern.green", "Desen açıklaması", "üçgen", "triangle", 10)
s("pattern.note", "Çırak ekranı alt not", "Renkler hep bir desenle de ayrılır: kırmızı = nokta, mavi = çizgi, sarı = yıldız, yeşil = üçgen.", "Colors always have a pattern too: red = dots, blue = stripes, yellow = star, green = triangle.", 120)
# ---- makineler ----
for k, tr, en, dtr, den in (
    ("belt", "Bant", "Belt", "Parçayı taşır. Dokun: döndür.", "Carries pieces. Tap to turn."),
    ("corner", "Köşe", "Corner", "Parçayı sağa ya da sola çevirir.", "Turns pieces left or right."),
    ("source", "Kaynak", "Supply", "Sipariş için parça verir.", "Gives pieces for the order."),
    ("output", "Paket", "Box", "Doğru oyuncağı paketler.", "Packs the right toy."),
    ("cutter", "Kesici", "Cutter", "Ham parçayı şekle sokar.", "Shapes a raw piece."),
    ("painter", "Boyacı", "Painter", "Kesilmiş parçayı boyar.", "Paints a shaped piece."),
    ("joiner", "Birleştirici", "Joiner", "İki parçadan bir oyuncak yapar.", "Makes one toy from two pieces."),
    ("splitter", "Ayırıcı", "Sorter", "Renge göre yol ayırır.", "Sends pieces by color."),
    ("bridge", "Köprü", "Bridge", "Bantlar üst üste geçer.", "Lets belts cross."),
    ("timer", "Zamanlayıcı", "Timer", "Parçaları sırayla geçirir.", "Lets pieces through in turn."),
    ("wall", "Duvar", "Wall", "Buradan geçilmez.", "Nothing passes here.")):
    s(f"machine.{k}", "Makine adı", tr, en, 14)
    s(f"machine.{k}.desc", "Makine kitabı açıklaması", dtr, den, 50)
s("machine.label_raw", "Izgarada küçük etiket", "HAM", "RAW", 6)
s("machine.label_box", "Izgarada küçük etiket", "PAKET", "BOX", 6)
# ---- planlama ----
s("plan.pieces", "Sayaç etiketi", "Parça", "Pieces", 10)
s("plan.pieces_val", "Sayaç değeri", "{a} / par {b}", "{a} / par {b}", 14)
s("plan.tries", "Sayaç etiketi", "Deneme", "Tries", 10)
s("plan.hint_rotate", "Alt yardım satırı", "Seçili banda dokun: döndür · Sürükle: taşı", "Tap a belt to turn · Drag to move", 50)
s("plan.tray_item", "Tepsi", "{name} ×{n}", "{name} ×{n}", 14)
s("plan.clear_hold", "Temizle butonu (basılı tut)", "Temizlemek için basılı tut", "Hold to clear", 26)
s("plan.speed", "Hız düğmesi", "{n}×", "{n}×", 4)
# ---- çalıştırma / hata ----
s("run.running", "Üst başlık", "Bölüm {n} · Çalışıyor", "Level {n} · Running", 24)
s("run.try_n", "Rozet", "Deneme {n}", "Try {n}", 12)
s("run.fail_title", "Hata başlığı", "Hmm, parça takıldı!", "Hmm, a piece got stuck!", 26)
for k, tr, en in (
    ("dustu", "Parça banttan düştü! Yolu tamamla.", "The piece fell off! Finish the path."),
    ("ters_girdi", "Bu bant ters bakıyor. Dokunup çevir.", "This belt faces the wrong way. Tap to turn it."),
    ("tanimadi", "Bu makine bu parçayı tanımıyor. Sırayı değiştir.", "This machine doesn't know this piece. Change the order."),
    ("carpisti", "İki parça çarpıştı! Yollarını ayır.", "Two pieces bumped! Give them separate paths."),
    ("yanlis_siparis", "Pakete yanlış oyuncak girdi. Siparişe bak.", "The wrong toy went in the box. Check the order."),
    ("dongu", "Parça dönüp duruyor. Bir çıkış yolu aç.", "The piece is going in circles. Make a way out."),
    ("takildi", "Hat durdu. Bir parça eşini bekliyor olabilir.", "The line stopped. A piece may be waiting for its partner.")):
    s(f"fail.{k}", "Vida hata mesajı (sesli de okunur)", tr, en, 60)
s("run.no_penalty", "Hata kartı notu", "Ceza yok, can yok. 2. denemede ipucu ücretsiz açılır.", "No penalty, no lives. A free hint unlocks on try 2.", 70)
s("run.edit", "Buton", "Düzenle", "Edit", 12)
s("run.hint", "Buton", "İpucu", "Hint", 10)
s("run.hint_locked", "Pasif buton", "İpucu ({n}. deneme)", "Hint (try {n})", 20)
# ---- sonuç ----
s("result.title", "Başarı başlığı", "Sipariş hazır!", "Order ready!", 20)
s("result.star1", "Yıldız etiketi", "Sipariş tamam", "Order done", 16)
s("result.star2", "Yıldız etiketi", "Par altında", "At or under par", 16)
s("result.star3", "Yıldız etiketi", "Tek denemede", "First try", 16)
s("result.coins", "Satır", "Jeton", "Coins", 10)
s("result.shelf", "Satır", "{toy} rafa gitti. Set: {a} / {b}", "{toy} went to the shelf. Set: {a} / {b}", 50)
s("result.next", "Buton", "Sonraki sipariş", "Next order", 18)
s("result.retry_star", "Buton", "3. yıldız için tekrar dene", "Try again for the 3rd star", 30)
s("result.rare", "Rozet", "Nadir renk kazandın!", "You earned a rare color!", 26)
s("result.costume", "Rozet", "Vida'ya yeni kostüm!", "New outfit for Vida!", 26)
# ---- yeni öğe ----
s("newel.badge", "Rozet", "YENİ MAKİNE", "NEW MACHINE", 14)
s("newel.cta", "Buton", "Hadi dene", "Let's try", 12)
s("newel.cutter.1", "Kesici tanıtım", "Ham parçayı alır, şekle sokar.", "Takes a raw piece and shapes it.", 60)
s("newel.painter.1", "Boyacı tanıtım", "Kesilmiş parçayı boyar. Ham parçayı boyamaz.", "Paints a shaped piece. It can't paint raw pieces.", 60)
s("newel.joiner.1", "Birleştirici tanıtım", "İki parçayı aynı anda alır, tek oyuncak yapar.", "Takes two pieces and makes one toy.", 60)
s("newel.joiner.2", "Birleştirici kural", "İki parça farklı yönlerden girmeli.", "The two pieces must come from different sides.", 60)
s("newel.joiner.3", "Birleştirici kural", "Biri erken gelirse 3 adım bekler, eşi gelmezse takılır.", "If one comes early it waits 3 steps, then it gets stuck.", 70)
s("newel.joiner.4", "Birleştirici kural", "Oyuncağın rengi gövdenin renginden gelir.", "The toy takes the body's color.", 60)
s("newel.corner.1", "Köşe tanıtım", "Köşe parçayı döndürür. Dokun, yönünü değiştir.", "A corner turns the piece. Tap to change its way.", 60)
s("newel.wall.1", "Duvar tanıtım", "Duvarın içinden geçilmez. Etrafından dolaş!", "You can't go through walls. Go around!", 60)
# ---- Vida öğretici satırları (sesli) ----
s("tut.l1", "Bölüm 1", "Bant yanlış yöne bakıyor. Dokun, çevir!", "This belt faces the wrong way. Tap to turn it!", 60)
s("tut.l2", "Bölüm 2", "Bantları sürükle, kutudan pakete yol yap.", "Drag belts to make a path from the crate to the box.", 60)
s("tut.l3", "Bölüm 3", "Yol dönüyor! Köşeyi parlayan kareye koy.", "The path turns! Put the corner on the glowing square.", 60)
s("tut.l4", "Bölüm 4", "Ham parça önce kesiciden geçsin.", "Send the raw piece through the cutter first.", 60)
s("tut.l6", "Bölüm 6", "Önce kes, sonra boya!", "Cut first, then paint!", 60)
s("tut.l9", "Bölüm 9", "Duvar var. Etrafından dolaş!", "There's a wall. Go around it!", 60)
s("tut.l11", "Bölüm 11", "Gövde ve teker birleştiricide buluşsun.", "Bring the body and wheel to the joiner.", 60)
s("tut.l15", "Bölüm 15", "Kısa yol her zaman doğru yol değil. Hangi boyacı?", "The short way isn't always right. Which painter?", 60)
s("tut.apprentice", "Çırak, ipucu", "Parlayan kareye {piece} koy!", "Put the {piece} on the glowing square!", 50)
s("tut.prefill_note", "Çırak alt not", "Hazır parça: kilitli, dokunulmaz", "Ready piece: locked", 36)
# ---- koleksiyon ----
s("shelf.title", "Başlık", "Raf", "Shelf", 10)
s("shelf.set_toyshop", "Set sekmesi", "Oyuncakçı {a}/{b}", "Toy Shop {a}/{b}", 18)
s("shelf.set_cars", "Set sekmesi (kilitli)", "Arabalar · 2. kat", "Cars · Floor 2", 20)
s("shelf.missing_from", "Boş yuva", "Bölüm {n}", "Level {n}", 10)
s("shelf.set_reward", "Ödül satırı", "Seti tamamla: Vida'ya iş tulumu", "Finish the set: overalls for Vida", 40)
s("shelf.rare_title", "Küçük başlık", "NADİR RENKLER · ★★★ İLE KAZANILIR", "RARE COLORS · EARNED WITH ★★★", 36)
s("shelf.rare_note", "Alt not", "Nadirler satılmaz, sadece oynayarak kazanılır. Rastgele kutu yok.", "Rares can't be bought, only earned by playing. No loot boxes.", 80)
# ---- dekor ----
s("decor.title", "Başlık", "Neyi nereye koyalım?", "What goes where?", 24)
s("decor.slot_options", "Alt sayfa başlığı", "{slot} · 3 seçenek", "{slot} · 3 choices", 28)
s("decor.place", "Buton", "Yerleştir", "Place", 12)
s("decor.need", "Pasif buton", "{n} jeton daha · yaklaşık {m} bölüm", "{n} more coins · about {m} levels", 36)
s("decor.cost", "Fiyat", "{n} jeton", "{n} coins", 10)
s("decor.note", "Alt not", "Dekor sadece jetonla alınır. Sonradan değiştirebilirsin, jeton geri gelir.", "Decor is bought only with coins. Change it later and get your coins back.", 90)
for k, tr, en in (("zemin", "Zemin", "Floor"), ("duvar", "Duvar", "Wall"), ("tavan", "Tavan", "Ceiling"), ("oyuncak", "Oyuncak köşesi", "Toy corner"), ("pencere", "Pencere", "Window")):
    s(f"decor.slot.{k}", "Yuva tipi", tr, en, 16)
for k, tr, en in (("zemin_saksi", "Saksı", "Plant"), ("zemin_bayraklar", "Bayraklar", "Flags"), ("zemin_ayicik", "Dev ayıcık", "Big teddy"),
                  ("duvar_saat", "Saat", "Clock"), ("duvar_poster", "Vida posteri", "Vida poster"), ("duvar_alet", "Alet panosu", "Tool board"),
                  ("tavan_balon", "Balonlar", "Balloons"), ("tavan_avize", "Avize", "Lamp"), ("tavan_flama", "Flamalar", "Bunting"),
                  ("oyuncak_kule", "Blok kulesi", "Block tower"), ("oyuncak_roket", "Roket", "Rocket"), ("oyuncak_radyo", "Radyo", "Radio"),
                  ("pencere_perde", "Perde", "Curtains"), ("pencere_cicek", "Çiçek kutusu", "Flower box"), ("pencere_yildiz", "Yıldız", "Star")):
    s(f"decor.item.{k}", "Dekor adı", tr, en, 14)
# ---- atölye ----
s("ws.title", "Başlık", "Atölye", "Workshop", 12)
s("ws.sub", "Alt metin", "Kendi siparişini kur, önce sen çöz, sonra kodla arkadaşına gönder!", "Build your own order, solve it first, then send it to a friend with a code!", 90)
s("ws.new", "Buton", "Yeni bölüm kur", "Build a new level", 20)
s("ws.slots", "Sayaç", "{a} / {b} boş yer", "{a} / {b} free spots", 20)
s("ws.play_code", "Buton", "Kodla oyna", "Play a code", 16)
s("ws.my_levels", "Küçük başlık", "BÖLÜMLERİM", "MY LEVELS", 14)
s("ws.played_n", "Satır", "Kod {code} · {n} kez oynandı", "Code {code} · played {n} times", 40)
s("ws.draft", "Etiket", "Taslak", "Draft", 10)
s("ws.unsolved", "Satır", "Henüz çözülmedi, paylaşılamaz", "Not solved yet, can't share", 36)
s("ws.footer", "Alt not", "Ücretsiz {a} yer · Kulüp ile {b}. Atölye bölümleri jeton vermez, rozet verir. Sohbet ve yazı yok.", "{a} free spots · {b} with the Club. Workshop levels give badges, not coins. No chat, no typing.", 120)
s("ws.step_build", "Adım", "Kur", "Build", 8)
s("ws.step_solve", "Adım", "Çöz", "Solve", 8)
s("ws.step_share", "Adım", "Paylaş", "Share", 8)
s("ws.grid", "Seçim", "Izgara {w}×{h}", "Grid {w}×{h}", 14)
s("ws.order", "Seçim", "Sipariş: {item}", "Order: {item}", 30)
s("ws.selected", "Alt satır", "Seçili: {name} · dokun döndür · çöpe sürükle sil", "Selected: {name} · tap to turn · drag to bin to delete", 60)
s("ws.tab_machine", "Sekme", "Makine", "Machine", 10)
s("ws.walls_n", "Sayaç", "Duvar {a}/{b}", "Walls {a}/{b}", 14)
s("ws.check_source", "Kontrol listesi", "Kaynak {n}", "Supply {n}", 14)
s("ws.check_box", "Kontrol listesi", "Paket {n}", "Box {n}", 14)
s("ws.check_order", "Kontrol listesi", "Sipariş", "Order", 10)
s("ws.check_machines", "Kontrol listesi", "Makine {a}/{b}", "Machines {a}/{b}", 16)
s("ws.solve_now", "Buton", "Şimdi sen çöz", "Now you solve it", 18)
s("ws.solved", "Başlık", "Çözdün!", "Solved!", 12)
s("ws.solved_sub", "Alt metin", "Bölümün çözülebilir. Senin çözümün kaydedildi.", "Your level can be solved. Your solution is saved.", 60)
s("ws.par_yours", "Etiket", "Par (senin parça sayın)", "Par (your piece count)", 26)
s("ws.inventory_note", "Not", "Oyunculara bu parçalar verilir.", "Players get these pieces.", 40)
s("ws.decoy", "Etiket", "Şaşırtmaca: fazla parça", "Trick: extra pieces", 26)
s("ws.decoy_note", "Not", "0–2 fazla bant. Par değişmez, sadece kafa karıştırır.", "0–2 extra belts. Par stays the same; it's just tricky.", 60)
s("ws.edit_clears", "Uyarı", "Kur'a dönüp bir şey değiştirirsen çözümün silinir, yeniden çözmen gerekir.", "If you change anything in Build, your solution is cleared and you must solve again.", 100)
s("ws.to_share", "Buton", "İsim ver ve paylaş", "Name it and share", 20)
s("ws.name_title", "Başlık", "Bölümüne isim seç", "Pick a name", 22)
s("ws.name_hint", "Alt metin", "Her kutuya dokun, değişsin. Yazı yazılmaz; isimler hazır listeden gelir.", "Tap each box to change it. No typing; names come from a list.", 90)
s("ws.share_note", "Not", "Paylaşınca 6 haneli bir kod oluşur. Kodu bilen herkes oynayabilir. Kimin yaptığı görünmez.", "Sharing makes a 6-character code. Anyone with the code can play. Nobody sees who made it.", 110)
s("ws.make_code", "Buton", "Kod oluştur", "Make a code", 16)
s("ws.code_label", "Küçük başlık", "BÖLÜM KODU", "LEVEL CODE", 14)
s("ws.send_parent", "Buton", "Ebeveynle gönder", "Send with a grown-up", 22)
s("ws.send_note", "Not", "Uygulama dışına gönderme ebeveyn kapısının arkasındadır. 5–8 yaşta paylaşım ebeveyn açana kadar kapalı.", "Sending outside the app is behind the grown-up gate. Ages 5–8: sharing is off until a grown-up turns it on.", 120)
s("ws.code_title", "Başlık", "Kodla oyna", "Play a code", 16)
s("ws.code_info", "Satır", "{w}×{h} · Par {par} · Sipariş: {item}", "{w}×{h} · Par {par} · Order: {item}", 50)
s("ws.report", "Buton", "Bildir", "Report", 10)
s("ws.report_aria", "Erişilebilirlik etiketi", "Bu bölümü bildir", "Report this level")
s("ws.other_code", "Buton", "Başka kod", "Other code", 14)
s("ws.code_rules", "Alt not", "Kodlarda sesli harf, 0, 1, O, I yok: karışmaz, kelime oluşmaz.", "Codes have no vowels, 0, 1, O or I, so they can't be mixed up or spell words.", 90)
s("ws.reported", "Tost", "Teşekkürler! Ekibimiz bakacak.", "Thanks! Our team will take a look.", 40)
s("ws.delete_confirm", "Basılı tut", "Silmek için basılı tut", "Hold to delete", 24)
# ---- usta ----
s("master.title", "Başlık", "Haftanın Fabrikası", "Factory of the Week", 22)
s("master.days_left", "Rozet", "{n} gün", "{n} days", 8)
s("master.info", "Satır", "{w}×{h} · Par {par} · Usta hedefi {u}", "{w}×{h} · Par {par} · Master goal {u}", 40)
s("master.best", "Satır", "Senin en iyin: {n} parça", "Your best: {n} pieces", 30)
s("master.rank_title", "Küçük başlık", "SIRALAMA · İLK 100", "RANKING · TOP 100", 22)
s("master.rank_note", "Alt not", "Sıralama: az parça → az deneme → erken bitiren. Takma adlar hazır listeden. Usta hedefini tutturan herkes nadir renk kazanır.", "Ranking: fewer pieces → fewer tries → earlier finish. Nicknames come from a list. Everyone who hits the Master goal earns a rare color.", 160)
s("master.you", "Sıralama satırı", "Sen · {name}", "You · {name}", 30)
# ---- ayarlar (çocuk) ----
s("settings.title", "Başlık", "Ayarlar", "Settings", 12)
s("settings.music", "Anahtar", "Müzik", "Music", 14)
s("settings.sfx", "Anahtar", "Ses efektleri", "Sound effects", 16)
s("settings.voice", "Anahtar", "Sesli anlatım", "Voice-over", 16)
s("settings.patterns", "Anahtar", "Renk desenleri", "Color patterns", 16)
s("settings.speed", "Seçim", "Çalışma hızı", "Run speed", 16)
s("settings.book", "Buton", "Makine kitabı", "Machine book", 16)
s("settings.note", "Alt not", "Dil, yaş modu, süre sınırı ve satın almalar ebeveyn köşesinde.", "Language, age mode, time limit and purchases are in the grown-up corner.", 80)
s("settings.version", "Alt not", "Sürüm {v}", "Version {v}", 16)
# ---- paydos ----
s("break.title", "Başlık", "Paydos!", "Break time!", 14)
s("break.body", "Metin", "{n} dakika çalıştık. Makineler biraz dinlensin, sen de gözlerini dinlendir.", "We worked for {n} minutes. Let the machines rest, and rest your eyes too.", 90)
s("break.reopen", "Metin", "Fabrika {n} dakika sonra yeniden açılır", "The factory reopens in {n} minutes", 44)
s("break.parent", "Bağlantı", "Ebeveyn: süreyi ayarla", "Grown-up: set the time", 26)
# ---- ebeveyn ----
s("parent.title", "Başlık", "Ebeveyn köşesi", "Grown-up corner", 18)
s("parent.gate", "Kapı", "Devam etmek için sayıyı rakamla yazın:", "To continue, type this number in digits:", 50)
s("parent.gate_wrong", "Kapı hatası", "Olmadı, yeni bir sayı deneyin.", "Not quite. Try a new number.", 40)
s("parent.gate_wait", "Kapı 3 yanlış", "Lütfen {n} saniye bekleyin.", "Please wait {n} seconds.", 30)
s("parent.gate_note", "Alt not", "Satın alma, ayar ve dış bağlantılar yalnızca bu kapının arkasındadır.", "Purchases, settings and outside links are only behind this gate.", 90)
s("parent.club", "Kart başlığı", "Fabrika Kulübü", "Factory Club", 18)
s("parent.club_desc", "Kart metni", "Yeni katlar erken, Vida kostümleri, 30 Atölye yeri. Reklam zaten yok.", "New floors early, Vida outfits, 30 Workshop spots. There are no ads anyway.", 90)
s("parent.club_desc_13", "Kart metni (13+ profil)", "Yeni katlar erken, Vida kostümleri, 30 Atölye yeri ve reklamsız oyun.", "New floors early, Vida outfits, 30 Workshop spots and no ads.", 90)
s("parent.per_month", "Fiyat eki", "{price} / ay", "{price} / month", 16)
s("parent.per_year", "Fiyat eki", "{price} / yıl", "{price} / year", 16)
s("parent.noads", "Satır", "Reklamsız (13+ profil)", "No ads (13+ profile)", 26)
s("parent.ws_sharing", "Satır", "Atölye paylaşımı", "Workshop sharing", 22)
s("parent.on", "Değer", "Açık", "On", 8)
s("parent.off", "Değer", "Kapalı", "Off", 8)
s("parent.break", "Satır", "Paydos süresi", "Break timer", 18)
s("parent.break_val", "Değer", "{n} dk", "{n} min", 8)
s("parent.mode", "Satır", "Oyun modu", "Play mode", 14)
s("parent.language", "Satır", "Dil", "Language", 12)
s("parent.restore", "Buton", "Satın alımları geri yükle", "Restore purchases", 30)
s("parent.privacy", "Bağlantı", "Gizlilik politikası", "Privacy policy", 24)
s("parent.terms", "Bağlantı", "Kullanım koşulları", "Terms of use", 24)
s("parent.support", "Bağlantı", "Destek", "Support", 14)
s("parent.support_id", "Destek ekranı: kurulum kimliğinin ilk 8 karakteri; dokununca kopyalanır", "Destek kimliği: {id}", "Support ID: {id}", 30)
s("parent.support_mail", "Destek ekranı: e-posta ile yaz butonu (sistem e-posta uygulaması)", "Bize yazın", "Email us", 16)
s("parent.support_note", "Destek ekranı notu", "Veri silme veya soru için yazarken destek kimliğini ekleyin.", "Include your support ID when you write about data deletion or questions.", 90)
s("parent.reset", "Buton (basılı tut)", "İlerlemeyi sıfırla", "Reset progress", 22)
s("parent.reset_confirm", "Onay", "Tüm ilerleme bu cihazdan silinir. Geri alınamaz.", "All progress on this device will be deleted. This can't be undone.", 80)
s("parent.note", "Alt not", "Gizlilik: veri satışı yok, 13 altında analitik anonim.", "Privacy: we never sell data; analytics are anonymous under 13.", 80)
# ---- satın alma ----
s("iap.auto_renew", "Yasal metin", "Otomatik yenilenir. İstediğiniz zaman mağaza ayarlarından iptal edebilirsiniz.", "Renews automatically. Cancel anytime in your store settings.", 100)
s("iap.pending_title", "Durum", "Onay bekleniyor", "Waiting for approval", 24)
s("iap.pending_body", "Durum", "Aile düzenleyicisinin onayı istendi. Onaylanınca Kulüp kendiliğinden açılır.", "We asked the family organizer to approve. The Club opens by itself once approved.", 100)
s("iap.ok_title", "Durum", "Kulüp açıldı", "Club unlocked", 20)
s("iap.ok_body", "Durum", "Teşekkürler! Vida yeni kostümünü gösterecek.", "Thank you! Vida will show off a new outfit.", 60)
s("iap.fail_title", "Durum", "Satın alma yapılmadı", "No purchase made", 24)
s("iap.fail_body", "Durum", "İptal edildi ya da ödeme alınamadı. Hiçbir şey değişmedi.", "It was cancelled or payment didn't go through. Nothing changed.", 80)
s("iap.back", "Buton", "Oyuna dön", "Back to the game", 18)
s("iap.restored", "Tost", "Satın alımlar geri yüklendi.", "Purchases restored.", 34)
s("iap.nothing_to_restore", "Tost", "Geri yüklenecek satın alma bulunamadı.", "No purchases to restore.", 44)
s("ad.rewarded_cta", "Buton (yalnız 13+)", "Reklam izle, jetonu ikiye katla", "Watch an ad to double coins", 34)
# ---- sistem durumları ----
for k, title_tr, body_tr, cta_tr, title_en, body_en, cta_en in (
    ("offline", "İnternet uyuyor", "Fabrika çalışmaya devam ediyor! Bu kapı internet gelince açılır.", "Fabrikaya dön", "The internet is napping", "The factory keeps working! This door opens when the internet is back.", "Back to factory"),
    ("code_missing", "Bu kod boş çıktı", "Harfleri bir daha kontrol eder misin?", "Tekrar yaz", "That code is empty", "Can you check the letters again?", "Type again"),
    ("slots_full", "Rafların hepsi dolu", "Yeni bölüm için eskilerden birini sil.", "Bölümlerime git", "All spots are full", "Delete an old level to make a new one.", "Go to my levels"),
    ("publish_limit", "Bugünlük bu kadar", "Bölümün taslakta bekliyor. Yarın paylaşabilirsin.", "Tamam", "That's all for today", "Your level is saved as a draft. You can share it tomorrow.", "OK"),
    ("save_recovered", "Fabrika yeniden düzenlendi", "Son sağlam kayda döndük. Bir bölümü tekrar oynaman gerekebilir.", "Devam", "The factory was tidied up", "We went back to the last good save. You may need to replay a level.", "Continue"),
    ("update_required", "Yeni makineler geldi", "Oynamaya devam etmek için büyüklerinden güncellemeyi iste.", "Ebeveyn: güncelle", "New machines arrived", "Ask a grown-up to update the game to keep playing.", "Grown-up: update"),
    ("level_error", "Bu sipariş karışmış", "Vida düzeltiyor. Sonraki siparişle devam edelim.", "Sonraki sipariş", "This order got mixed up", "Vida is fixing it. Let's go on with the next order.", "Next order")):
    s(f"state.{k}.title", "Sistem durumu başlık", title_tr, title_en, 30)
    s(f"state.{k}.body", "Sistem durumu metin", body_tr, body_en, 90)
    s(f"state.{k}.cta", "Sistem durumu buton", cta_tr, cta_en, 20)
s("state.update_soft", "Fabrika rozeti", "Yeni sürüm var", "Update available", 20)
s("state.code_cooldown", "Kod denemesi sınırı", "Biraz bekleyelim, {n} saniye sonra tekrar dene.", "Let's wait a bit. Try again in {n} seconds.", 60)

# ---- isim üretici kelime listeleri (Atölye bölüm adı, Usta takma adı) ----
ADJ = [("Hızlı", "Speedy"), ("Mavi", "Blue"), ("Neşeli", "Happy"), ("Sessiz", "Quiet"), ("Turuncu", "Orange"), ("Minik", "Tiny"),
       ("Dev", "Giant"), ("Parlak", "Shiny"), ("Uykucu", "Sleepy"), ("Cesur", "Brave"), ("Yeşil", "Green"), ("Kırmızı", "Red"),
       ("Sarı", "Yellow"), ("Akıllı", "Clever"), ("Komik", "Funny"), ("Dönen", "Spinning"), ("Zıplayan", "Bouncy"), ("Uçan", "Flying"),
       ("Gizli", "Secret"), ("Pırıl", "Sparkly"), ("Tombul", "Chubby"), ("Çevik", "Nimble"), ("Sakin", "Calm"), ("Mor", "Purple")]
NOUN = [("Robot", "Robot"), ("Tren", "Train"), ("Vinç", "Crane"), ("Roket", "Rocket"), ("Dişli", "Gear"), ("Kepçe", "Digger"),
        ("Bant", "Belt"), ("Kutu", "Box"), ("Top", "Ball"), ("Araba", "Car"), ("Fabrika", "Factory"), ("Kule", "Tower"),
        ("Balon", "Balloon"), ("Ayıcık", "Teddy"), ("Mıknatıs", "Magnet"), ("Çekiç", "Hammer"), ("Vida", "Screw"), ("Somun", "Nut"),
        ("Pervane", "Propeller"), ("Kamyon", "Truck"), ("Uçak", "Plane"), ("Gemi", "Ship"), ("Lamba", "Lamp"), ("Zil", "Bell")]
for i, (tr, en) in enumerate(ADJ):
    s(f"name.adj.{i:02d}", "İsim üretici sıfat (kimlik indeksle saklanır)", tr, en, 10)
for i, (tr, en) in enumerate(NOUN):
    s(f"name.noun.{i:02d}", "İsim üretici isim", tr, en, 10)
s("name.format", "Ad formatı: sıfat + isim + sayı (1–99)", "{adj} {noun} {n}", "{adj} {noun} {n}", 24)

# ---- v0.2 düzeltmeleri (emülatör testi sonrası) ----
def u(key, tr, en, ctx="v0.2", mx=0):
    for i, row in enumerate(S):
        if row[0] == key:
            S[i] = (key, row[1], tr, en, row[4] if not mx else mx); return
    S.append((key, ctx, tr, en, mx))
u("mode.apprentice_desc", "Hazır parçalar, bol ipucu", "Ready pieces, lots of hints")
u("mode.engineer_desc", "Boş tahta, yıldız hedefleri", "Empty board, star goals")
u("mode.master_desc", "Az ipucu, zor hedefler", "Fewer hints, harder goals")
u("age.privacy_note", "Yaşın sadece bu cihazda kalır.", "Your age stays only on this device.")
u("plan.pieces_val", "{a} / {b}", "{a} / {b}")
u("plan.hint_rotate", "Parmağınla yol çiz · Dokun: çevir", "Draw a path · Tap: turn")
u("plan.ready", "Hazır! Başlat'a bas.", "Ready! Press Start.")
u("plan.no_corner", "Köşe kalmadı!", "No corners left!")
u("plan.no_belt", "Bant kalmadı!", "No belts left!")
u("run.fail_title", "Olmadı, tekrar deneyelim!", "Not yet, let's try again!")
u("run.no_penalty", "Ceza yok. 2. denemede ipucu açılır.", "No penalty. Hint opens on try 2.")
u("result.star2", "Az parçayla", "Few pieces")
u("tut.l2", "Parmağınla kutudan pakete yol çiz.", "Draw a path from the crate to the box.")
u("tut.l3", "Yol dönüyor! Çizerken köşe kendi gelir.", "The path turns! Corners come as you draw.")
u("tut.go", "Harika! Şimdi Başlat'a bas.", "Great! Now press Start.")
u("factory.decorate", "Süsle", "Decorate")
u("factory.vida_decor", "Fabrikanı süsle! Soluk resimli yerlere dokun, saksı ya da bayrak seç. Altındaki sayı jeton fiyatı.", "Decorate your factory! Tap a faded picture and pick a plant or a flag. The number below is the price in coins.")
u("factory.vida_all_done", "Bu katı bitirdin! Yeni kat yolda.", "You finished this floor! A new floor is coming.")
u("shelf.rare_note", "Üç yıldızla parlak renkler kazanırsın.", "Win shiny colors with three stars.")
u("break.parent_continue", "Ebeveyn: şimdi devam et", "Grown-up: continue now")
u("parent.reset_done", "İlerleme sıfırlandı.", "Progress reset.")
u("factory.vida_can_decor", "Jetonların var! Süsle'ye bas.", "You have coins! Tap Decorate.")
u("newel.belt.1", "Bant parçayı taşır.", "A belt carries the piece.")

# ---- v0.3: Atölye, tam sürüm, sürpriz sipariş, diller ----
u("atl.title", "Atölye", "Workshop", "v0.3")
u("atl.order", "Ne istersen yap! Sandığa dokun, malzeme seç.", "Make anything! Tap a crate to pick what's inside.", "v0.3")
u("atl.hint", "Sandıktan sepete bir yol çiz.", "Draw a path from a crate to the basket.", "v0.3")
u("atl.pick", "Sandıkta ne olsun?", "What goes in the crate?", "v0.3")
u("atl.empty", "Boş", "Empty", "v0.3")
u("atl.machine", "Makineyi ayarla", "Set up the machine", "v0.3")
u("atl.rotate", "Çevir", "Turn", "v0.3")
u("atl.remove", "Kaldır", "Remove", "v0.3")
u("atl.made", "Bunu sen yaptın!", "You made this!", "v0.3")
u("atl.again", "Devam et", "Keep building", "v0.3")
u("atl.locked", "Atölye {n}. bölümden sonra açılır.", "The Workshop opens after level {n}.", "v0.3")
u("atl.button", "Atölye", "Workshop", "v0.3")
u("atl.vida", "Atölye'de istediğini yapabilirsin!", "In the Workshop you can make anything!", "v0.3")
u("sur.title", "Sürpriz sipariş!", "Surprise order!", "v0.3")
u("sur.board", "Parlak oyuncak ödüllü", "Win a shiny toy", "v0.3")
u("sur.vida", "Sürpriz sipariş geldi! Bitirince parlak oyuncak senin.", "A surprise order! Finish it to win a shiny toy.", "v0.3")
u("lock.title", "Bu siparişler tam sürümde", "These orders are in the full version", "v0.3")
u("lock.body", "Bir büyüğüne göster. Atölye'de oynamaya devam edebilirsin!", "Show a grown-up. You can keep playing in the Workshop!", "v0.3")
u("lock.parent", "Büyüğüme göster", "Show a grown-up", "v0.3")
u("lock.workshop", "Atölye'ye git", "Go to the Workshop", "v0.3")
u("parent.full", "Tam sürüm", "Full version", "v0.3")
u("parent.full_desc", "Bölüm {a}–{b} ve gelecek katlar. Tek seferlik ödeme; abonelik ve reklam yok.", "Levels {a}–{b} and future floors. One-time payment; no subscription, no ads.", "v0.3")
u("parent.full_buy", "Satın al · {price}", "Buy · {price}", "v0.3")
u("parent.full_owned", "Tam sürüm açık", "Full version unlocked", "v0.3")
u("iap.ok_title", "Tam sürüm açıldı", "Full version is on", "v0.3")
u("iap.ok_body", "Teşekkürler! Tüm siparişler artık açık.", "Thank you! All orders are now open.", "v0.3")
u("iap.pending_body", "Aile düzenleyicisinin onayı istendi. Onaylanınca tam sürüm kendiliğinden açılır.", "We asked the family organizer to approve. The full version opens by itself once approved.", "v0.3")
u("iap.unavailable", "Mağazaya şu an ulaşılamıyor. Biraz sonra tekrar deneyin.", "The store can't be reached right now. Please try again later.", "v0.3")

# ---- v0.4: Oyuncak Dükkânı (ana oyun) ----
u("shop.title", "Oyuncak Dükkânı", "Toy Shop", "v0.4")
u("shop.day", "Gün {n}", "Day {n}", "v0.4")
u("shop.intro", "Müşterimiz geldi! Balondaki oyuncağı yapalım.", "A customer is here! Let's make the toy in the bubble.", "v0.4")
u("shop.step_cut", "Kalıba dokun, parçayı kes.", "Tap a shape to cut the piece.", "v0.4")
u("shop.step_paint", "Şimdi boyaya batır.", "Now dip it in paint.", "v0.4")
u("shop.step_mix", "İki rengi karıştır!", "Mix two colors!", "v0.4")
u("shop.step_wash", "Suya batır, rengi temizle.", "Dip it in water to wash the color off.", "v0.4")
u("shop.step_wheel", "Şimdi tekerlekleri takalım.", "Put the wheels on.", "v0.4")
u("shop.step_give", "Hazır! Müşteriye ver.", "Ready! Give it to the customer.", "v0.4")
u("shop.cut_first", "Önce parçayı kes.", "Cut the piece first.", "v0.4")
u("shop.need_body", "Tekerlek için araba gövdesi lazım.", "Wheels need a car body.", "v0.4")
u("shop.right", "Yaşasın! Çok sevdi.", "Hooray! They love it.", "v0.4")
u("shop.wrong", "Bu da güzel! Ama o başka bir şey istiyor.", "That's nice too! But they want something else.", "v0.4")
u("shop.day_done", "Gün bitti!", "Day done!", "v0.4")
u("shop.day_bonus", "Gün ödülü", "Day bonus", "v0.4")
u("shop.tomorrow", "Yarın yeni bir şey var:", "Something new tomorrow:", "v0.4")
u("shop.new.yellow", "Sarı boya", "Yellow paint", "v0.4")
u("shop.new.mix", "Renk karıştırma", "Color mixing", "v0.4")
u("shop.new.car", "Arabalar", "Cars", "v0.4")
u("shop.new.two", "Çift sipariş", "Double orders", "v0.4")
u("shop.next_day", "Yeni gün", "Next day", "v0.4")
u("shop.playroom", "Oyun odası", "Playroom", "v0.4")
u("shop.playroom_hint", "Oyuncaklara dokun, sürükle, fırlat!", "Tap, drag and toss the toys!", "v0.4")
u("shop.playroom_empty", "Henüz oyuncak yok. Dükkânda yapınca burada oynarsın.", "No toys yet. Make some in the shop and play with them here.", "v0.4")
u("shop.factory", "Fabrika bulmacaları", "Factory puzzles", "v0.4")
u("shop.back", "Dükkâna dön", "Back to the shop", "v0.4")
u("shop.vida_mix", "Kırmızı ile sarı turuncu olur. Dene!", "Red and yellow make orange. Try it!", "v0.4")
u("shop.vida_car", "Bugün araba yapıyoruz! Gövdeyi kes, tekerlek tak.", "Today we make cars! Cut a body, then add wheels.", "v0.4")
u("shop.vida_two", "Bu müşteri iki oyuncak istiyor!", "This customer wants two toys!", "v0.4")
u("color.orange", "turuncu", "orange", "v0.4")
u("color.purple", "mor", "purple", "v0.4")
u("shop.new.glitter", "Sim tozu", "Glitter", "v0.4")
u("shop.step_glitter", "Simle parlat!", "Add some glitter!", "v0.4")
u("shop.upgrades", "Dükkânı süsle", "Dress up the shop", "v0.5")
u("shop.hurry", "Bu müşterinin acelesi var! Çabuk olursan bonus kazanırsın.", "This customer is in a hurry! Be quick for a bonus.", "v0.5")
u("shop.new_toy", "Yeni oyuncak!", "New toy!", "v0.5")
u("shop.fast", "Hızlı!", "Fast!", "v0.5")
u("shop.collection", "Koleksiyon {a}/{b}", "Collection {a}/{b}", "v0.5")
u("shop.need_coins", "{n} jeton daha lazım", "{n} more coins needed", "v0.5")
u("shop.factory_big", "Fabrika bulmacaları (büyük çocuklar)", "Factory puzzles (older kids)", "v0.5")
u("shop.double", "×2 jeton (+{n})", "×2 coins (+{n})", "v0.6")
u("shop.noads_link", "Reklamsız oyna", "Play without ads", "v0.6")
u("parent.noads_title", "Reklamsız Minik Fabrika", "Minik Fabrika without ads", "v0.6")
u("parent.noads_desc", "Tek seferlik ödeme: tüm reklamlar kalkar, gün sonu jetonları hep ×2. Abonelik yok.", "One-time payment: all ads removed, end-of-day coins always ×2. No subscription.", "v0.6")
u("parent.noads_owned", "Reklamsız sürüm açık", "Ad-free version unlocked", "v0.6")
u("shop.step_reset", "Bu renk olmadı. Yeni parça al, baştan boya!", "That color won't mix. Grab a new piece and start over!", "v0.7")
u("shop.new_badge", "YENİ!", "NEW!", "v0.7")
u("shop.home", "Ana ekran", "Home", "v0.7")
u("shop.help", "Hadi birlikte yapalım! Parlayan yere dokun.", "Let's do it together! Tap where it glows.", "v0.7")
u("shop.co.yellow", "Yeni bir boya geldi: sarı! Oka bak.", "A new paint is here: yellow! Look at the arrow.", "v0.7")
u("shop.co.mix", "Renk karıştırma zamanı! Balonun altındaki tarife bak: iki boyaya sırayla batır.", "Time to mix colors! Look at the recipe under the bubble: dip into two paints, one after the other.", "v0.7")
u("shop.co.car", "Yeni: araba! Önce gövdeyi kes, sonra tekerlek tak.", "New: cars! First cut the body, then add wheels.", "v0.7")
u("shop.co.two", "Bu müşteri iki oyuncak istiyor! Birini ver, sonra ötekini yap.", "This customer wants two toys! Give one, then make the other.", "v0.7")
u("shop.co.glitter", "Yeni: sim tozu! Yıldızlı oyuncak istenirse simle parlat.", "New: glitter! If the toy has a sparkle, make it shine.", "v0.7")
u("home.play", "Dükkânı aç", "Open the shop", "v0.7")
u("home.vida", "Merhaba! Dükkânı açıp oyuncak yapalım mı?", "Hi! Shall we open the shop and make toys?", "v0.7")
u("play.goal", "Oyuncağı fırlat, sepete at! Sepet 3 puan, duvar 1 puan.", "Throw a toy! Into the basket: 3 points. Hit the wall: 1 point.", "v0.7")
u("play.coin", "jeton", "coin", "v0.7")
u("pin.row", "Ebeveyn şifresi", "Grown-up PIN", "v0.7")
u("pin.none", "Yok (öneririz)", "None (recommended)", "v0.7")
u("pin.change", "Değiştir", "Change", "v0.7")
u("pin.enter", "Ebeveyn şifresini gir", "Enter the grown-up PIN", "v0.7")
u("pin.wrong", "Şifre yanlış", "Wrong PIN", "v0.7")
u("pin.forgot", "Şifremi unuttum", "I forgot the PIN", "v0.7")
u("pin.forgot_body", "Şifreyi silmek için işlemi çöz.", "Solve this to remove the PIN.", "v0.7")
u("pin.reset_done", "Şifre silindi. Yenisini ebeveyn köşesinden koyabilirsiniz.", "PIN removed. You can set a new one in the grown-up corner.", "v0.7")
u("pin.create", "Ebeveyn şifresi belirleyin", "Set a grown-up PIN", "v0.7")
u("pin.create_body", "4 haneli bir şifre seçin. Mola süresi ve satın almalar bununla korunur.", "Choose a 4-digit PIN. Play-time limits and purchases are protected by it.", "v0.7")
u("pin.again", "Aynı şifreyi bir kez daha girin.", "Enter the same PIN again.", "v0.7")
u("pin.mismatch", "Şifreler aynı değil, baştan girin.", "The PINs don't match. Try again.", "v0.7")
u("pin.too_easy", "Çok kolay (ör. 1111). Başka bir şifre seçin.", "Too easy (like 1111). Choose another.", "v0.7")
u("pin.saved", "Şifre kaydedildi", "PIN saved", "v0.7")
u("atl.mission_n", "Atölye · Görev {n}/{m}", "Workshop · Task {n}/{m}", "v0.7")
u("atl.m.m1", "Kırmızı topları sepete taşı!", "Carry the red balls to the basket!", "v0.7")
u("atl.m.m2", "Ham parçadan top kes!", "Cut balls from the raw pieces!", "v0.7")
u("atl.m.m3", "Topları maviye boya!", "Paint the balls blue!", "v0.7")
u("atl.m.m4", "Sarı blok yap: önce kes, sonra boya!", "Make yellow blocks: cut first, then paint!", "v0.7")
u("atl.m.m5", "İki sandık: kırmızı ve mavi topları sepete taşı!", "Two crates: bring the red and blue balls to the basket!", "v0.7")
u("atl.guided", "Birlikte yapalım! Parlayan kareye dokun, parça kendisi gelir.", "Let's do it together! Tap the glowing square and the piece appears.", "v0.7")
u("atl.guided_start", "Yol hazır! Şimdi kırmızı Başlat'a bas.", "The path is ready! Now press the red Start.", "v0.7")
u("atl.tap_glow", "Parlayan kareye dokun!", "Tap the glowing square!", "v0.7")
u("atl.crate_fixed", "Bu görevde sandık hazır, dokunmana gerek yok.", "The crate is ready for this task.", "v0.7")
u("atl.mission_done", "Görev tamam!", "Task done!", "v0.7")
u("atl.mission_almost", "Bu da güzel!", "That's nice too!", "v0.7")
u("atl.next_mission", "Sıradaki görev seni bekliyor. +5 jeton!", "The next task is waiting. +5 coins!", "v0.7")
u("atl.all_done", "Bütün görevleri bitirdin! Artık atölyede istediğini yap. +5 jeton!", "You finished every task! Now build anything you like. +5 coins!", "v0.7")
u("atl.go_next", "Sıradaki görev", "Next task", "v0.7")
u("atl.free", "Serbest atölye", "Free building", "v0.7")
u("atl.mission_hint", "Ama görev başka bir oyuncak istiyor. Üstteki resme bak.", "But the task wants a different toy. Look at the picture at the top.", "v0.7")
u("atl.try_again", "Tekrar dene", "Try again", "v0.7")
u("decor.need_go", "{n} jeton daha · Kazanmaya git ▶", "{n} more coins · Go earn them ▶", "v0.7")
u("shop.co.three", "Bu müşteri üç oyuncak istiyor! Sırayla yap, sırayla ver.", "This customer wants three toys! Make them one by one.", "v0.8")
u("shop.new.three", "Üçlü sipariş", "Triple orders", "v0.8")
u("play.goal_n", "Sepete at: {a}/{b}", "Into the basket: {a}/{b}", "v0.8")
u("play.round_done", "Tur {n} tamam!", "Round {n} done!", "v0.8")
u("play.round_say", "Harika! Şimdi sepet kayıyor, yakalayabilir misin?", "Great! Now the basket moves. Can you catch it?", "v0.8")
u("factory.floor2_name", "Şekerci", "Candy Floor", "v0.8")
u("factory.lift", "Asansör", "Elevator", "v0.8")
u("factory.lift_locked", "Önce {n}. katı bitir!", "Finish floor {n} first!", "v0.8")
u("factory.vida_lift", "Bu kat bitti! Asansörle yukarı çıkalım mı?", "This floor is done! Shall we take the elevator up?", "v0.8")
u("factory.new_floor", "Yeni kat açıldı!", "A new floor is open!", "v0.8")
u("factory.new_floor_2", "Şekerci katında renk ayırıcı seni bekliyor: kırmızılar bir yana, maviler öbür yana!", "The candy floor has a color sorter: reds go one way, blues go the other!", "v0.8")
u("factory.go_up", "Yukarı çık", "Go up", "v0.8")
u("factory.stay", "Şimdi değil", "Not now", "v0.8")
u("newel.splitter.1", "Ayırıcı parçanın rengine bakar: rengi tutarsa düz gider, tutmazsa yana döner.", "The sorter checks the color: a match goes straight, anything else turns aside.", "v0.8")
u("tut.l21", "Ayırıcıya dokunma, sadece yolları kur: kırmızılar sağa, maviler aşağı!", "Just build the paths: reds go right, blues go down!", "v0.8")

u("factory.floor3_name", "Tren Atölyesi", "Train Works", "v0.9")
u("factory.new_floor_3", "Tren atölyesinde köprü var: iki yol birbirinin üstünden geçebilir!", "The train works has a bridge: two paths can cross over each other!", "v0.9")
u("newel.bridge.1", "Köprü iki yolu kesiştirir: biri üstten, biri alttan geçer, birbirine karışmaz.", "A bridge lets two paths cross: one goes over, one goes under, and they never mix.", "v0.9")
u("tut.l33", "İkinci yolu birincinin üstünden çiz: köprü kendiliğinden kurulur!", "Draw the second path right across the first: the bridge builds itself!", "v0.9")
u("state.update_optional.title", "Yeni sürüm hazır", "A new version is ready", "v0.9.1")
u("state.update_optional.body", "Fabrikaya yeni şeyler geldi. Büyüklerinden güncellemesini isteyebilirsin.", "New things arrived at the factory. You can ask a grown-up to update.", "v0.9.1")
u("state.update_optional.later", "Sonra", "Later", "v0.9.1")
u("factory.gate_done", "Hediye alındı", "Gift collected", "v0.9")
u("factory.gate_open", "Yıldız kapısı açıldı! Hediyen hazır!", "The star gate is open! Your gift is ready!", "v0.9")
u("factory.gate_reward", "Yıldız kapısı: +{n} jeton!", "Star gate: +{n} coins!", "v0.9")
u("factory.gate_need", "{n} yıldız daha topla, hediye kapısı açılsın!", "Collect {n} more stars to open the gift gate!", "v0.9")
u("result.crate", "Dükkân kolisine {n} oyuncak gitti!", "{n} toys went to the shop crate!", "v0.9")
u("shop.crate_none", "Kolide bu oyuncak yok. Fabrikada yapınca buraya gelir!", "This toy isn't in the crate. Make it in the factory and it comes here!", "v0.9")
u("shop.crate_from", "Fabrikadan!", "From the factory!", "v0.9")
u("shop.crate_use", "Fabrikada yaptığın oyuncaklar kolide! Dokun, hazır oyuncak gelsin.", "The toys you made in the factory are in the crate! Tap it to get a ready toy.", "v0.9")
u("shop.big", "BÜYÜK SİPARİŞ!", "BIG ORDER!", "v0.9")
u("shop.big_say", "Büyük sipariş geldi! Hepsini yap, çok jeton kazan!", "A big order is here! Make them all and win lots of coins!", "v0.9")
u("shop.big_done", "Büyük sipariş tamam!", "Big order done!", "v0.9")
u("play.themes", "Oda teması", "Room theme", "v0.9")
u("play.theme.oda", "Oda", "Room", "v0.9")
u("play.theme.orman", "Orman", "Forest", "v0.9")
u("play.theme.deniz", "Deniz", "Sea", "v0.9")
u("play.theme.uzay", "Uzay", "Space", "v0.9")
u("play.theme_own", "Senin", "Yours", "v0.9")

def main():
    keys = [k for k, *_ in S]
    assert len(keys) == len(set(keys)), "çift anahtar"
    import re
    for k, ctx, tr, en, mx in S:
        a, b = set(re.findall(r"\{\w+\}", tr)), set(re.findall(r"\{\w+\}", en))
        assert a == b, (k, a, b)
        if mx:
            assert len(tr) <= mx and len(en) <= mx, (k, len(tr), len(en), mx)  # yer tutucular dahil
    with open(os.path.join(HERE, "strings.csv"), "w", encoding="utf-8", newline="") as fh:
        w = csv.writer(fh)
        w.writerow(["Key", "Context", "tr", "en", "MaxLength"])
        for row in S:
            w.writerow(row)
    for lang, idx in (("tr", 2), ("en", 3)):
        with open(os.path.join(HERE, f"{lang}.json"), "w", encoding="utf-8") as fh:
            json.dump({r[0]: r[idx] for r in S}, fh, ensure_ascii=False, indent=1)
    # Çeviriler (i18n/*.json): eksik anahtar İngilizceye düşer; yer tutucular kaynakla aynı olmalı
    en = {r[0]: r[3] for r in S}
    for lang in ("es", "de", "ar"):
        tr_ = json.load(open(os.path.join(HERE, "i18n", f"{lang}.json"), encoding="utf-8"))
        for k, v in tr_.items():
            base = en.get(k)
            if base is None:
                assert k.startswith("color."), (lang, "bilinmeyen anahtar", k)   # cinsiyet/çekim biçimleri (color.red.top)
                continue
            assert set(re.findall(r"\{\w+\}", v)) == set(re.findall(r"\{\w+\}", base)), (lang, k)
        out = dict(en); out.update(tr_)
        with open(os.path.join(HERE, f"{lang}.json"), "w", encoding="utf-8") as fh:
            json.dump(out, fh, ensure_ascii=False, indent=1)
    print(len(S), "metin")

if __name__ == "__main__":
    main()
