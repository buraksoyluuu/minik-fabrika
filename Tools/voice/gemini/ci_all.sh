#!/bin/bash
# Bir dilin TÜM satırlarını Gemini (Leda) ile üretir, Whisper ile doğrular (en çok 4 tur), oyuna koyar.
set -u
L="$1"; ONLY="${2:-}"
export REPO="$PWD" VO="$PWD/_vo"; mkdir -p "$VO"
ALL=${ONLY:-$(python3 -c "import csv;print(' '.join(r['file'][:-4] for r in csv.DictReader(open('Tools/voice/lines_$L.csv',encoding='utf-8'))))")}
echo "== $L: $(echo $ALL | wc -w) satır"
python3 Tools/voice/gemini/gen_cloud.py "$L" $ALL
BAD="$ALL"
for t in 1 2 3 4; do
  [ -n "${NOCHECK:-}" ] && { BAD=""; break; }
  BAD=$(asr/bin/python Tools/voice/ci/check_keys.py "$L" $BAD | grep "^KOTU" | cut -d' ' -f2-)
  echo "$L tur $t kötü ($(echo $BAD | wc -w)): $BAD"
  [ -z "$BAD" ] && break
  [ $t -lt 4 ] && python3 Tools/voice/gemini/gen_cloud.py "$L" $BAD
done
mkdir -p "$VO/ok/$L"
for k in $ALL; do echo " $BAD " | grep -q " $k " || { [ -f "$VO/raw/$L/$k.wav" ] && cp "$VO/raw/$L/$k.wav" "$VO/ok/$L/"; }; done
echo "$L HALA KOTU (eklenmedi): $BAD" | tee "$VO/bad_$L.txt"
asr/bin/python Tools/voice/gemini/post.py "$VO/ok"
