#!/bin/bash
# CI: bir dilin eksik (yeni) ve zorunlu satırlarını üretir, doğrular (4 tohum), oyuna koyar.
# kullanım: ci_gen.sh DİL "zorla1 zorla2" "yalnız1 yalnız2"   (3. değer verilirse yalnız o anahtarlar üretilir)
set -u
L="$1"; FORCE="${2:-}"; ONLY="${3:-}"
export REPO="$PWD" VO="$PWD/_vo"; mkdir -p "$VO"
NEW="shop.miss_ shop.star_tip paint.new. atl2.sc. fest.ask fest.say badge.h. badge.got_say result.master_say atl2.order_pack_say wish.ask town.got. plan.master"
MISS=$(python3 - "$L" "$FORCE" "$NEW" "$ONLY" <<'P'
import csv, os, sys
L, force, new, only = sys.argv[1], set(sys.argv[2].split()), tuple(sys.argv[3].split()), sys.argv[4].split()
have = set(os.listdir(f"Unity/MinikFabrika/Assets/MinikFabrika/Resources/voice/{L}"))
ks = [r["file"][:-4] for r in csv.DictReader(open(f"Tools/voice/lines_{L}.csv", encoding="utf-8"))]
print(" ".join(k for k in ks if k in only) if only else " ".join(k for k in ks if k in force or (k.replace(".", "_") + ".ogg" not in have and k.startswith(new))))
P
)
echo "== $L satırlar ($(echo $MISS | wc -w)): $MISS"
[ -z "$MISS" ] && { echo "üretilecek satır yok"; exit 0; }
SEEDS=(${SEEDS:-7 11 12 13 14})
cb/bin/python Tools/voice/ci/gen.py "$L" "${SEEDS[0]}" $MISS
BAD="$MISS"
for s in "${SEEDS[@]:1}"; do
  BAD=$(asr/bin/python Tools/voice/ci/check_keys.py "$L" $BAD | grep "^KOTU" | cut -d' ' -f2-)
  echo "$L tur $s kötü: $BAD"
  [ -z "$BAD" ] && break
  cb/bin/python Tools/voice/ci/gen.py "$L" $s $BAD
done
[ -n "$BAD" ] && BAD=$(asr/bin/python Tools/voice/ci/check_keys.py "$L" $BAD | grep "^KOTU" | cut -d' ' -f2-)
mkdir -p "$VO/ok/$L"
for k in $MISS; do echo " $BAD " | grep -q " $k " || cp "$VO/raw/$L/$k.wav" "$VO/ok/$L/"; done
echo "$L HALA KOTU (eklenmedi): $BAD" | tee "$VO/bad_$L.txt"
asr/bin/python Tools/voice/postprocess.py "$VO/ok"
