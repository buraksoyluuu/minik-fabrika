#!/usr/bin/env bash
# Firebase Unity SDK paketlerini (UPM .tgz) indirip Packages/ altına gömülü paket olarak açar.
# Depoya eklenmez (.gitignore); her CI derlemesinde çalışır. Unity'nin .tgz okuyucusundaki hatadan kaçınmak için
# arşivler sistem tar'ı ile açılır.
set -euo pipefail
VER="${FIREBASE_UNITY_VERSION:-14.1.0}"
DEST="${1:-Unity/MinikFabrika/Packages}"
for p in app analytics crashlytics remote-config; do
  name="com.google.firebase.$p"
  if [ -f "$DEST/$name/package.json" ]; then echo "$name hazır"; continue; fi
  url="https://dl.google.com/games/registry/unity/$name/$name-$VER.tgz"
  tmp=$(mktemp -d)
  curl -fsSL --retry 3 "$url" -o "$tmp/p.tgz"
  tar -xzf "$tmp/p.tgz" -C "$tmp"
  rm -rf "$DEST/$name"; mv "$tmp/package" "$DEST/$name"
  echo "$name $VER → $DEST/$name ($(du -sh "$DEST/$name" | cut -f1))"
  rm -rf "$tmp"
done
grep -h '"com.google.external-dependency-manager"' "$DEST"/com.google.firebase.*/package.json | sort -u || true
