#!/usr/bin/env python3
"""Seslendirme sanatçısı için replik listesi (dil başına CSV). Kayıtlar Resources/voice/{dil}/{anahtar}.ogg adıyla
konursa oyun cihaz sesi yerine onları çalar (Speech.PlayRecorded). Yer tutuculu ({n}) satırlar cihaz sesiyle kalır."""
import csv, json, os, re
try:
    from num2words import num2words
except ImportError:   # yoksa rakamlar olduğu gibi kalır
    num2words = None
# Rakamlı rozet ipuçları seslendirmede yazıyla okunur (ekranda rakam kalır). Arapçada sayı-isim uyumu elle yazıldı.
SPELL = ("badge.h.",)
AR_SAY = {
    "badge.h.gun5": "اعمل خمسة أيام في المتجر", "badge.h.gun15": "اعمل خمسة عشر يومًا في المتجر", "badge.h.gun30": "اعمل ثلاثين يومًا في المتجر",
    "badge.h.karisim": "اصنع عشر ألعاب بألوان ممزوجة", "badge.h.oyuncak12": "اصنع اثنتي عشرة لعبة مختلفة في المتجر",
    "badge.h.bulmaca5": "أكمل خمس مراحل في المصنع", "badge.h.bulmaca15": "أكمل خمس عشرة مرحلة في المصنع", "badge.h.yildiz3": "أكمل عشر مراحل بثلاث نجوم",
    "badge.h.tasarimci30": "صمّم ثلاثين لعبة", "badge.h.siparis15": "أنجز خمسة عشر طلبًا خاصًا", "badge.h.satici": "بِع عشرًا من ألعابك في المتجر",
    "badge.h.kupa10": "اربح عشر كؤوس في غرفة الألعاب", "badge.h.yildiz500": "اجمع خمسمئة نجمة في غرفة الألعاب", "badge.h.yildiz2000": "اجمع ألفي نجمة في غرفة الألعاب",
    "badge.h.insaat5": "كبّر المباني خمس مرات في البلدة", "badge.h.insaat12": "كبّر المباني اثنتي عشرة مرة في البلدة", "badge.h.sus6": "ضع ست زينات في ساحة البلدة",
    "badge.h.koleksiyon1": "املأ ثلاثة أماكن في الواجهة", "badge.h.koleksiyon2": "كبّر الواجهة واملأ ستة أماكن", "badge.h.koleksiyon3": "كبّر الواجهة واملأ تسعة أماكن",
    "badge.h.tasarimci": "صمّم عشر ألعاب", "badge.h.kupa": "اربح ثلاث كؤوس في غرفة اللعب", "badge.h.siparis": "أنجز خمسة طلبات خاصة",
}
# Kısa cümlede ses modeli uyduruk ek ses üretiyorsa (8 tohumda da): yalnız SÖYLENEN cümle biraz uzatılır; ekrandaki yazı aynı kalır.
SAY = {
    ("tr", "atl2.sc.pink"): "Pembe boya, çok güzel!",
    ("en", "atl2.sc.turquoise"): "Turquoise paint, so pretty!",
    ("en", "badge.h.tasarimci30"): "Design thirty toys in the workshop.",
    ("es", "badge.h.tasarimci30"): "Diseña treinta juguetes en el taller.",
    # eski boşluklar (bu satırlar sessiz kalıyordu)
    ("tr", "atl2.sp.kask"): "Bak, astronot kaskı!", ("tr", "atl2.st.hat"): "Şapkalar burada.", ("tr", "atl2.sb.blok"): "Bu bir blok gövde.",
    ("tr", "atl2.sb.vagon"): "Bu bir vagon gövdesi.", ("tr", "atl2.sp.goz"): "Bak, gözler geldi!",
    ("en", "daily.title"): "Here are today's tasks.", ("en", "atl2.sp.boynuz"): "Look, a magic horn!", ("en", "atl2.st.hat"): "Here are the hats.",
    ("en", "atl2.sp.anten"): "Look, an antenna!",
    # Arapça: iki kelimelik boya cümleleri 5 tohumda da bozuk çıktı
    ("ar", "atl2.sp.yumurta"): "انظر هنا، هذه بيضة ديناصور كبيرة!", ("ar", "atl2.sp.uydu"): "انظر هنا، هذا طبق قمر صناعي كبير!",
    ("ar", "atl2.sp.asa"): "انظر هنا، هذه عصا سحرية لامعة!", ("ar", "atl2.sp.periskop"): "انظر هنا، هذا منظار للغواصة!",
    ("ar", "atl2.sp.agiz"): "انظر هنا، هذا فم مبتسم جميل!",
    ("ar", "atl2.sc.pink"): "هذا لون وردي جميل!", ("ar", "atl2.sc.turquoise"): "هذا لون فيروزي جميل!", ("ar", "atl2.sc.silver"): "هذا لون فضي لامع!",
    ("ar", "atl2.sc.red"): "هذا لون أحمر جميل!", ("ar", "atl2.sc.yellow"): "هذا لون أصفر جميل!", ("ar", "atl2.sc.purple"): "هذا لون بنفسجي جميل!",
    ("ar", "atl2.sc.none"): "هذا لون أبيض جميل!", ("ar", "badge.h.tasarimci"): "صمّم عشر ألعاب في الورشة",
    # Almanca: aynı kısa cümleler
    ("de", "atl2.sc.pink"): "Rosa Farbe, wie schön!", ("de", "atl2.sc.turquoise"): "Türkise Farbe, wie schön!", ("de", "atl2.sc.red"): "Rote Farbe, wie schön!",
    ("de", "atl2.sc.yellow"): "Gelbe Farbe, wie schön!", ("de", "atl2.sc.none"): "Weiße Farbe, wie schön!",
    ("de", "badge.h.tasarimci"): "Entwirf zehn Spielzeuge in der Werkstatt.", ("de", "badge.h.tasarimci30"): "Entwirf dreißig Spielzeuge in der Werkstatt.",
    ("de", "badge.h.bulmaca5"): "Schaffe fünf Level in der Fabrik.",
    ("de", "atl2.sc.turquoise"): "Die Farbe Türkis, wie schön!",
    ("de", "newel.joiner.1"): "Sie nimmt zwei Teile und baut daraus ein Spielzeug.", ("de", "atl2.sp.kulak"): "Schau mal, süße Ohren!",
    ("de", "atl2.sp.sapka_kep"): "Schau mal, eine Mütze!",
    # Arapça eski boşluklar (8 tohumda da bozuk çıkan kısa satırlar)
    ("ar", "newel.cta"): "هيا بنا، لنجرب!", ("ar", "atl2.sp.yumurta"): "انظر، بيضة ديناصور!", ("ar", "atl2.sp.kask"): "انظر، خوذة رائد فضاء!",
    ("ar", "atl2.sp.alev"): "انظر، لهب الصاروخ!", ("ar", "atl2.sp.uydu"): "انظر، طبق قمر صناعي!", ("ar", "atl2.sp.boynuz"): "انظر، قرن سحري!",
    ("ar", "atl2.sp.asa"): "انظر، عصا سحرية!", ("ar", "atl2.sp.yuzgec"): "انظر، هذه زعنفة!", ("ar", "atl2.sp.periskop"): "انظر، هذا منظار!",
    ("ar", "town.built.fabrika"): "رائع، لقد كبر مصنعك!", ("ar", "atl2.st.face"): "هذه أجزاء الوجه.", ("ar", "atl2.sb.top"): "هذا جسم على شكل كرة.",
    ("ar", "atl2.sb.blok"): "هذا جسم على شكل مكعب.", ("ar", "atl2.sb.vagon"): "هذا جسم على شكل عربة.", ("ar", "atl2.sp.agiz"): "انظر، فم مبتسم!",
    ("ar", "atl2.sp.kulak"): "انظر، آذان لطيفة!", ("ar", "atl2.sp.sapka_sihir"): "انظر، قبعة سحرية!", ("ar", "atl2.sp.teker"): "انظر، هذه عجلة!",
    ("ar", "atl2.making"): "انتظر قليلًا، الآلة تعمل!",
    # 1.6.5: "+15" model tarafından "bir beş" okunuyordu: sayı yazıyla
    ("en", "event.parti"): "It's party day! Fifteen extra coins at the end of the day.",
    ("es", "event.parti"): "¡Hoy es día de fiesta! Quince monedas extra al final del día.",
    ("de", "event.parti"): "Heute ist Partytag! Fünfzehn Extra-Münzen am Tagesende.",
    ("ar", "atl2.mot.ucus"): "انظر، لعبتك تطير عاليًا!",
}
def spoken(key, text, lang):
    if (lang, key) in SAY: return SAY[(lang, key)]
    if not key.startswith(SPELL): return text
    if lang == "ar": return AR_SAY.get(key, text)
    if num2words is None: return text
    t = re.sub(r"\d+", lambda m: num2words(int(m.group()), lang=lang), text)
    for a, b in (("quinientos estrellas", "quinientas estrellas"), ("onbeş", "on beş"), ("oniki", "on iki"), ("beşyüz", "beş yüz"), ("ikibin", "iki bin")): t = t.replace(a, b)
    return t[:1].upper() + t[1:]
HERE = os.path.dirname(os.path.abspath(__file__))
LOC = os.path.join(HERE, "..", "loc")
SPOKEN = ("onb.vida_door", "age.title", "factory.vida_", "tut.", "fail.", "newel.", "result.title", "plan.ready",
          "plan.hint_rotate", "plan.no_", "run.fail_title", "sur.vida", "atl.hint", "atl.made", "atl.vida", "lock.", "break.title",
          "shop.intro", "shop.step_", "shop.co.", "shop.help", "home.vida", "play.goal", "atl.m.", "atl.guided", "atl.tap_glow", "atl.crate_fixed", "atl.mission_done", "atl.mission_almost", "atl.mission_hint", "atl.next_mission", "atl.all_done", "shop.cut_first", "shop.need_body", "shop.right", "shop.wrong", "shop.day_done", "shop.vida_", "shop.playroom_hint", "shop.hurry", "play.round_say", "factory.new_floor", "shop.crate_use", "shop.crate_none", "shop.big_say", "factory.gate_open", "atl.pick_glow", "play.vida_hint", "play.vida_super", "gift.got", "gift.free", "push.ask_title", "push.child_title", "push.child_body", "daily.cal_title", "daily.title", "daily.t_", "daily.chest", "play.gold_hint", "daily.wish_red", "daily.wish_blue", "daily.wish_yellow", "shop.step_cut_top", "shop.step_cut_blok", "shop.step_cut_govde", "play.demo", "plan.rescue", "plan.erased", "plan.flow_go", "plan.resume_q", "plan.together", "atl.not_yet", "play.combo_say", "break.soon", "season.", "atl2.making", "atl2.name_q", "atl2.need_part", "atl2.shelf_empty", "atl2.surprise_say", "atl2.tip_move", "atl2.tip_paint", "atl2.welcome", "atl2.tip_start", "atl2.full", "atl2.tip_bucket", "atl2.idea_done", "town.first_ready.", "town.grow_q.", "town.built.", "town.new_part.", "town.part_gate.", "town.need_coins_say", "town.vitrin_tip", "town.vitrin_full", "town.vitrin_more", "town.vitrin_pick", "town.all_on_show", "atl2.cleared", "atl2.made_say", "atl2.edit_say2", "atl2.st.", "atl2.sb.", "atl2.sc.", "atl2.sp.", "atl2.order_say", "atl2.order_new", "atl2.order_done", "atl2.packs_say", "atl2.pack_say", "atl2.pack_new_say", "ad.week_desc", "ad.week_done", "ad.week_got", "ad.limit", "ad.not_ready", "lock.body2", "wish.added_say", "sell.ask", "sell.done", "next.build", "next.order", "next.sell", "next.shop", "next.vitrin", "next.atelier", "next.factory", "next.playroom", "town.first_build", "atl2.order_miss_say", "decor.say", "decor.more", "decor.done", "town.festival", "vitrin.visitor_say", "vitrin.badge", "shop.thanks", "paint.new.gold", "paint.new.silver", "atl2.sc.gold", "atl2.sc.silver", "atl2.trial_say", "atl2.show_say", "plan.auto_flip", "plan.src_dir", "plan.mach_dir", "play.cup_say", "play.praise", "play.change_", "atl2.trial_over", "play.mode_", "badge.new_say", "town.got.", "shop.miss_", "shop.star_tip", "paint.new.", "atl2.sc.", "fest.ask", "fest.say", "badge.h.", "badge.got_say", "result.master_say", "atl2.order_pack_say", "wish.ask", "plan.master", "coins.need_say", "album.sub", "album.ready", "badge.more_say", "factory.goal_say", "event.yagmur", "event.parti", "event.yildiz", "shop.design_want", "shop.design_thanks", "shop.day_why3", "atl2.mot.", "atl2.idea_close", "week.say.", "week.bonus_say")
for lang in ("tr", "en", "es", "de", "ar"):
    d = json.load(open(os.path.join(LOC, f"{lang}.json"), encoding="utf-8"))
    rows = [(k, v) for k, v in d.items() if k.startswith(SPOKEN) and "{" not in v and not k.startswith("lock.parent") and not k.startswith("lock.workshop") and not k.startswith("lock.shop")]
    with open(os.path.join(HERE, f"lines_{lang}.csv"), "w", encoding="utf-8", newline="") as fh:
        w = csv.writer(fh)
        w.writerow(["file", "text", "note"])
        for k, v in rows:
            w.writerow([f"{k}.ogg", spoken(k, v, lang), "Vida: sıcak, neşeli, yavaş; 5–8 yaş"])
    print(lang, len(rows))
