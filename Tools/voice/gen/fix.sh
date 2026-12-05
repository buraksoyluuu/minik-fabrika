#!/bin/bash
# fix.sh DİL: doğrulamadan geçmeyen satırları farklı tohumlarla yeniden üretir (en çok 6 tur)
L=$1; cd /home/claude
for s in 11 12 13 14 15 16; do
  BAD=$(. asrenv/bin/activate; python vo/check.py $L 2>/dev/null | grep "^KOTU" | cut -d' ' -f3-)
  [ -z "$BAD" ] && { echo "$L: hepsi temiz"; exit 0; }
  echo "$L tur $s: $BAD"
  (. cbenv/bin/activate; python vo/gen.py $L $s $BAD 2>/dev/null | grep -c . )
done
. asrenv/bin/activate; python vo/check.py $L 2>/dev/null | grep -E "^(!!|KOTU)"
