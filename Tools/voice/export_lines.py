#!/usr/bin/env python3
"""Seslendirme sanatçısı için replik listesi (dil başına CSV). Kayıtlar Resources/voice/{dil}/{anahtar}.ogg adıyla
konursa oyun cihaz sesi yerine onları çalar (Speech.PlayRecorded). Yer tutuculu ({n}) satırlar cihaz sesiyle kalır."""
import csv, json, os
HERE = os.path.dirname(os.path.abspath(__file__))
LOC = os.path.join(HERE, "..", "loc")
SPOKEN = ("onb.vida_door", "age.title", "factory.vida_", "tut.", "fail.", "newel.", "result.title", "plan.ready",
          "plan.hint_rotate", "plan.no_", "run.fail_title", "sur.vida", "atl.hint", "atl.made", "atl.vida", "lock.", "break.title",
          "shop.intro", "shop.step_", "shop.co.", "shop.help", "home.vida", "play.goal", "atl.m.", "atl.guided", "atl.tap_glow", "atl.crate_fixed", "atl.mission_done", "atl.mission_almost", "atl.mission_hint", "atl.next_mission", "atl.all_done", "shop.cut_first", "shop.need_body", "shop.right", "shop.wrong", "shop.day_done", "shop.vida_", "shop.playroom_hint", "shop.hurry", "play.round_say", "factory.new_floor", "shop.crate_use", "shop.crate_none", "shop.big_say", "factory.gate_open", "atl.pick_glow", "play.vida_hint", "play.vida_super", "gift.got", "gift.free", "push.ask_title", "push.child_title", "push.child_body", "daily.cal_title", "daily.title", "daily.t_", "daily.chest", "play.gold_hint", "daily.wish_red", "daily.wish_blue", "daily.wish_yellow", "shop.step_cut_top", "shop.step_cut_blok", "shop.step_cut_govde", "play.demo", "plan.rescue", "plan.erased", "plan.flow_go", "plan.resume_q", "plan.together", "atl.not_yet", "play.combo_say", "break.soon", "season.", "atl2.making", "atl2.name_q", "atl2.need_part", "atl2.shelf_empty", "atl2.surprise_say", "atl2.tip_move", "atl2.tip_paint", "atl2.welcome", "atl2.tip_start", "atl2.full", "atl2.tip_bucket", "atl2.idea_done", "town.first_ready.", "town.grow_q.", "town.built.", "town.new_part.", "town.part_gate.", "town.need_coins_say", "town.vitrin_tip", "town.vitrin_full", "town.vitrin_more", "town.vitrin_pick", "town.all_on_show", "atl2.cleared", "atl2.made_say", "atl2.edit_say2", "atl2.st.", "atl2.sb.", "atl2.sc.", "atl2.sp.", "atl2.order_say", "atl2.order_new", "atl2.order_done", "atl2.packs_say", "atl2.pack_say", "atl2.pack_new_say", "ad.week_desc", "ad.week_done", "ad.week_got", "ad.limit", "ad.not_ready", "lock.body2", "wish.added_say", "sell.ask", "sell.done", "next.build", "next.order", "next.sell", "next.shop", "next.vitrin", "next.atelier", "next.factory", "next.playroom", "town.first_build", "atl2.order_miss_say", "decor.say", "decor.more", "decor.done", "town.festival", "vitrin.visitor_say", "vitrin.badge", "shop.thanks", "paint.new.gold", "paint.new.silver", "atl2.sc.gold", "atl2.sc.silver", "atl2.trial_say", "atl2.show_say", "plan.auto_flip", "plan.src_dir", "plan.mach_dir", "play.cup_say", "play.praise", "play.change_", "atl2.trial_over", "play.mode_", "badge.new_say", "town.got.")
for lang in ("tr", "en", "es", "de", "ar"):
    d = json.load(open(os.path.join(LOC, f"{lang}.json"), encoding="utf-8"))
    rows = [(k, v) for k, v in d.items() if k.startswith(SPOKEN) and "{" not in v and not k.startswith("lock.parent") and not k.startswith("lock.workshop") and not k.startswith("lock.shop")]
    with open(os.path.join(HERE, f"lines_{lang}.csv"), "w", encoding="utf-8", newline="") as fh:
        w = csv.writer(fh)
        w.writerow(["file", "text", "note"])
        for k, v in rows:
            w.writerow([f"{k}.ogg", v, "Vida: sıcak, neşeli, yavaş; 5–8 yaş"])
    print(lang, len(rows))
