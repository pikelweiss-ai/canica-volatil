#!/usr/bin/env bash
# Compilació ràpida dels scripts del joc amb el compilador d'Unity (sense obrir l'editor).
cd "$(dirname "$0")/../.." || exit 1
S="$(mktemp -d)"   # eixides temporals
E="/c/Program Files/Unity/Hub/Editor/6000.0.53f1/Editor/Data"
for cfg in 1900b0aP 1900b0aE; do
  R="Library/Bee/artifacts/$cfg.dag/Assembly-CSharp.rsp"
  [ -f "$R" ] || continue
  # Totes les opcions menys les fonts i les eixides; les fonts es llisten de nou (inclou fitxers nous)
  grep -vE '^"?Assets/|\.cs"?\s*$|^-out:|^-refout:|^"?@' "$R" | tr -d '\r' > "$S/check.rsp"
  find Assets -name '*.cs' -not -path '*/Editor/*' | sed 's/.*/"&"/' >> "$S/check.rsp"
  echo "-out:\"$(cygpath -m "$S")/check.dll\"" >> "$S/check.rsp"
  echo "== $cfg"
  "$E/NetCoreRuntime/dotnet.exe" "$(cygpath -w "$E/DotNetSdkRoslyn/csc.dll")" -nologo "@$(cygpath -w "$S/check.rsp")" 2>&1 | grep -E 'error' | sort -u | head -40
done
