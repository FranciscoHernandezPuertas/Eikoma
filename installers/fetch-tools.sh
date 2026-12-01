#!/usr/bin/env bash
# Descarga ab-av1, ffmpeg y ffprobe para una RID según installers/tools.json, comprueba su
# SHA-256 y los deja en <destino>. Cualquier hash que no cuadre aborta (no se empaqueta nada).
# Uso: installers/fetch-tools.sh <rid> <destino>
set -euo pipefail
RID="$1"; DEST="$2"
HERE="$(cd "$(dirname "$0")" && pwd)"
TOOLS="$HERE/tools.json"
WORK="$(mktemp -d)"; trap 'rm -rf "$WORK"' EXIT
mkdir -p "$DEST"

sha256() { if command -v sha256sum >/dev/null 2>&1; then sha256sum "$1"; else shasum -a 256 "$1"; fi | cut -d' ' -f1; }
PY="${PYTHON:-$(command -v python3 || command -v python)}"
q() { "$PY" -c "import json,sys; d=json.load(open(sys.argv[1]))['$RID']; print($1)" "$TOOLS"; }

# Descarga y verifica; deja el fichero en $WORK/<n>.
fetch() { # url sha256 nombre
  curl -fsSL --retry 3 -o "$WORK/$3" "$1"
  local got; got="$(sha256 "$WORK/$3")"
  if [ "$got" != "$2" ]; then echo "::error::SHA-256 de $1 no coincide: $got != $2" >&2; exit 1; fi
}

# Extrae un archivo (.zip, .tar.xz, .tar.zst) y copia los binarios pedidos (por nombre).
extract() { # archivo carpeta miembros...
  local file="$1" dir="$2"; shift 2
  mkdir -p "$dir"
  case "$file" in
    *.zip) if command -v unzip >/dev/null 2>&1; then unzip -q -o "$file" -d "$dir"; else tar -xf "$file" -C "$dir"; fi ;;
    *.tar.zst) zstd -dc "$file" | tar -x -C "$dir" ;;
    *) tar -xf "$file" -C "$dir" ;;
  esac
  for m in "$@"; do
    local hit; hit="$(find "$dir" -type f -name "$m" | head -n 1)"
    [ -n "$hit" ] || { echo "::error::$m no está en $file" >&2; exit 1; }
    cp "$hit" "$DEST/$m"; chmod +x "$DEST/$m"
  done
}

# ab-av1
if [ "$(q "'cargo' in d['ab-av1']")" = "True" ]; then
  cargo install ab-av1 --version "$(q "d['ab-av1']['cargo']")" --locked --root "$WORK/cargo"
  cp "$WORK/cargo/bin/ab-av1" "$DEST/ab-av1"; chmod +x "$DEST/ab-av1"
else
  url="$(q "d['ab-av1']['url']")"; name="$(basename "$url")"
  fetch "$url" "$(q "d['ab-av1']['sha256']")" "$name"
  case "$name" in
    *.exe) cp "$WORK/$name" "$DEST/ab-av1.exe" ;;
    *) extract "$WORK/$name" "$WORK/ab-av1" ab-av1 ;;
  esac
fi

# ffmpeg y ffprobe
count="$(q "len(d['ffmpeg'])")"
for i in $(seq 0 $((count - 1))); do
  url="$(q "d['ffmpeg'][$i]['url']")"; name="ff$i-$(basename "$url")"
  fetch "$url" "$(q "d['ffmpeg'][$i]['sha256']")" "$name"
  # shellcheck disable=SC2046
  extract "$WORK/$name" "$WORK/ff$i" $(q "' '.join(d['ffmpeg'][$i]['members'])")
done
ls -l "$DEST"
