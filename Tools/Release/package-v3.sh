#!/usr/bin/env bash
# Empaqueta la 1.6.2 V3 sense Node: Linux (.tar.gz amb permisos d'execució), Windows (.zip)
# i el pont del relay a part (CanicaRelayGateway-<versió>.tar.gz). Escriu SHA256SUMS.txt.
# Ús (Git Bash a Windows o Linux):  bash Tools/Release/package-v3.sh <carpeta-de-builds>
# <carpeta-de-builds> ha de tindre Linux/ i, opcionalment, Windows/ (eixida de build-alpha.ps1 -BuildRoot).
set -euo pipefail
worktree="$(cd "$(dirname "$0")/../.." && pwd)"
out="$(cd "${1:?Falta la carpeta de builds}" && pwd)"
version="$(sed -n 's/.*Package="\(.*\)";.*/\1/p' "$worktree/Assets/Scripts/GameVersion.cs")"
protocol="$(sed -n 's/.*const int Version = \([0-9]*\);.*/\1/p' "$worktree/Assets/Scripts/Net/NetProtocol.cs")"
commit="$(git -C "$worktree" rev-parse HEAD)"
dirty="$(git -C "$worktree" status --porcelain -- Assets/Scripts Tools | head -c1)"
[ -n "$version" ] && [ -n "$protocol" ] || { echo "No es pot llegir versió/protocol" >&2; exit 1; }
[ -z "$dirty" ] || echo "AVÍS: hi ha canvis sense commit a Assets/Scripts o Tools; SOURCE_COMMIT no els inclou." >&2

check_manifest() { # $1 carpeta de build
  local m="$1/compatibility.json"
  [ -f "$m" ] || { echo "Falta $m" >&2; return 1; }
  grep -q "\"version\": *\"$version\"" "$m" && grep -q "\"protocol\": *$protocol" "$m" || { echo "Manifest inesperat a $m (volia $version, protocol $protocol)" >&2; return 1; }
}
copy_build() { # $1 origen, $2 destí
  mkdir -p "$2"
  (cd "$1" && find . -mindepth 1 -maxdepth 1 ! -name '*DoNotShip*' ! -name '*BackUpThisFolder*' ! -name 'build-result.txt' ! -name '*.log' ! -name '*.tmp' ! -name '*.pdb' -exec cp -r {} "$2/" \;)
}

stage="$out/staging"; rm -rf "$stage"; mkdir -p "$stage"
sums="$out/SHA256SUMS.txt"; : > "$sums"

# ---- Linux / Mint
if [ -d "$out/Linux" ]; then
  check_manifest "$out/Linux"
  name="CanicaVolatil-$version-Linux-Mint-x86_64"
  dir="$stage/$name"; copy_build "$out/Linux" "$dir"
  printf '#!/usr/bin/env bash\ncd -- "$(dirname -- "$0")" || exit 1\nchmod u+x ./CanicaAlphaReview.x86_64 || exit 1\nexec ./CanicaAlphaReview.x86_64 "$@"\n' > "$dir/Jugar.sh"
  cp "$worktree/Tools/Net/RelayGateway/README.md" "$dir/LLEGIR.md"
  cp "$worktree/Tools/Net/Diagnostic-xarxa.sh" "$dir/Diagnostic-xarxa.sh"
  printf '%s\n' "$commit" > "$dir/SOURCE_COMMIT.txt"
  tarfile="$out/$name.tar"
  # Primer tot amb 644/755 (X = només carpetes), després els dos executables amb 755
  (cd "$stage" && tar --format=ustar --owner=0 --group=0 --mode='u=rwX,go=rX' \
      --exclude="$name/Jugar.sh" --exclude="$name/CanicaAlphaReview.x86_64" -cf "$tarfile" "$name")
  (cd "$stage" && chmod 755 "$name/Jugar.sh" "$name/CanicaAlphaReview.x86_64" 2>/dev/null || true
   tar --format=ustar --owner=0 --group=0 --mode=755 -rf "$tarfile" "$name/Jugar.sh" "$name/CanicaAlphaReview.x86_64")
  gzip -9 -f "$tarfile"
  tar -tvzf "$tarfile.gz" "$name/Jugar.sh" "$name/CanicaAlphaReview.x86_64" | grep -q '^-rwxr-xr-x.*Jugar.sh' || { echo "Jugar.sh sense 755" >&2; exit 1; }
  (cd "$out" && sha256sum "$name.tar.gz" >> "$sums")
fi

# ---- Windows
if [ -d "$out/Windows" ]; then
  check_manifest "$out/Windows"
  name="CanicaVolatil-$version-Windows-x64"
  dir="$stage/$name"; copy_build "$out/Windows" "$dir"
  cp "$worktree/Tools/Net/RelayGateway/README.md" "$dir/LLEGIR.md"
  printf '%s\n' "$commit" > "$dir/SOURCE_COMMIT.txt"
  rm -f "$out/$name.zip"
  if command -v powershell.exe >/dev/null; then
    powershell.exe -NoProfile -Command "Compress-Archive -Path '$(cygpath -w "$dir")' -DestinationPath '$(cygpath -w "$out/$name.zip")'"
  else
    (cd "$stage" && zip -qr "$out/$name.zip" "$name")
  fi
  (cd "$out" && sha256sum "$name.zip" >> "$sums")
fi

# ---- Pont del relay (a part, no va dins del joc)
gname="CanicaRelayGateway-$version"
gdir="$stage/$gname"; mkdir -p "$gdir"
for f in gateway.mjs package.json package-lock.json start-relay.ps1 Iniciar-relay.bat ../Diagnostic-xarxa.sh; do cp "$worktree/Tools/Net/RelayGateway/$f" "$gdir/"; done
cp "$worktree/Tools/Net/RelayGateway/README.md" "$gdir/LLEGIR.md"
printf '%s\n' "$commit" > "$gdir/SOURCE_COMMIT.txt"
(cd "$stage" && tar --format=ustar --owner=0 --group=0 --mode='u=rwX,go=rX' -czf "$out/$gname.tar.gz" "$gname")
(cd "$out" && sha256sum "$gname.tar.gz" >> "$sums")

echo "Versió $version · protocol $protocol · commit $commit"
cat "$sums"
echo "PAQUET OK $out"
