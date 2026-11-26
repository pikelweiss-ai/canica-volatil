#!/usr/bin/env bash
# Canica Volatil 1.6.2 V3 - diagnostic de xarxa per a l'online (Linux Mint / qualsevol Linux amb curl).
# Comprova, SENSE obrir el joc, si des d'esta xarxa es pot arribar al relay: DNS, ntfy.sh, el relay que
# algu tinga en marxa i el WebSocket. Es pot executar a Batoi abans de jugar.
# Us:  bash Diagnostic-xarxa.sh            (tema per defecte)   |   bash Diagnostic-xarxa.sh <tema>
# Escriu tambe l'informe a Diagnostic-xarxa.txt (la carpeta actual) per a passar-lo.
set -u

# --- Prova entre aules (sense Internet): un PC escolta i l'altre, d'una altra aula, hi connecta ---
#   PC A:  bash Diagnostic-xarxa.sh escolta            (mostra la IP i espera connexions al port 7777)
#   PC B:  bash Diagnostic-xarxa.sh prova 10.0.5.23    (la IP de A; opcionalment IP:port)
case "${1:-}" in
  escolta)
    echo "IPs d'este PC: $(hostname -I 2>/dev/null)"
    echo "Escoltant al port TCP 7777. Des de l'altre PC: bash Diagnostic-xarxa.sh prova <una-de-estes-IPs>"
    echo "(Ctrl+C per a parar)"
    if ! python3 -c "pass" 2>/dev/null; then
      if command -v nc >/dev/null; then
        while true; do echo "hola des de $(hostname)" | nc -l -p 7777 -q1 2>/dev/null || echo "hola des de $(hostname)" | nc -l 7777; echo "$(date +%H:%M:%S) CONNEXIO REBUDA (o error del listener)"; done
      fi
      echo "Cal python3 o nc (sudo apt install netcat-openbsd)."; exit 1
    fi
    exec python3 - <<'PY'
import socket, datetime
s = socket.socket(); s.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
s.bind(("0.0.0.0", 7777)); s.listen(5)
while True:
    c, a = s.accept()
    print(datetime.datetime.now().strftime("%H:%M:%S"), "CONNEXIO REBUDA de", a[0], flush=True)
    try: c.sendall(("hola des de " + socket.gethostname() + "\n").encode())
    except Exception: pass
    c.close()
PY
    ;;
  prova)
    target="${2:?Falta la IP de l altre PC (o IP:port)}"
    host="${target%%:*}"; port="${target##*:}"; [ "$port" = "$target" ] && port=7777
    echo "Provant TCP a $host:$port ..."
    if reply=$(timeout 6 bash -c "exec 3<>/dev/tcp/$host/$port && head -n1 <&3" 2>/dev/null); then
      echo "  [ OK ]  Connexio establida: $reply"
      echo "  Les aules es poden veure per TCP: la sala LAN val entre aules (UNIR-SE AMB CODI amb $host:$port)."
    else
      echo "  [FALLA] No hi ha connexio. O l'altre PC no escolta, o Batoi no deixa passar el trafic entre aules/xarxes."
      echo "  (Si l'altre PC no escolta, executa-hi 'escolta'. Si escolta i falla, cal un relay fora de Batoi.)"
    fi
    exit 0
    ;;
esac
TOPIC="${1:-canica-volatil-v3-relay}"
OUT="Diagnostic-xarxa.txt"
exec > >(tee "$OUT") 2>&1

ok()   { printf '  [ OK ]  %s\n' "$*"; }
bad()  { printf '  [FALLA] %s\n' "$*"; FAILS=$((FAILS+1)); }
info() { printf '  [ -- ]  %s\n' "$*"; }
FAILS=0

echo "== Canica 1.6.2 V3 - diagnostic de xarxa =="
echo "Data: $(date -Is)   Equip: $(hostname)   Tema: $TOPIC"
command -v curl >/dev/null || { echo "Falta curl (sudo apt install curl)."; exit 1; }
echo

echo "1) DNS"
resolve() {
  if command -v getent >/dev/null; then getent ahostsv4 "$1" 2>/dev/null | awk 'NR==1{print $1}'
  else curl -4 -sS -o /dev/null -m 8 -w '%{remote_ip}' "https://$1/" 2>/dev/null; fi
}
for h in ntfy.sh trycloudflare.com bore.pub; do
  ip=$(resolve "$h")
  [ "$ip" = "0.0.0.0" ] && ip=""
  if [ -n "$ip" ]; then ok "$h -> $ip"; else bad "$h no es resol"; fi
done
echo

echo "2) ntfy.sh (directori on es publica l'adreca del relay)"
code=$(curl -4 -sS -o /dev/null -m 10 -w '%{http_code}' https://ntfy.sh/ 2>/dev/null)
if [ "$code" = "200" ]; then ok "HTTPS a ntfy.sh: $code"; else bad "HTTPS a ntfy.sh: ${code:-sense resposta}"; fi
echo

echo "3) Hi ha algun relay en marxa ara mateix?"
RELAY=""
body=$(curl -4 -sS -m 10 "https://ntfy.sh/$TOPIC/json?poll=1&since=3m" 2>/dev/null)
last=$(printf '%s\n' "$body" | grep '"event":"message"' | tail -1)
if [ -z "$last" ]; then
  info "No hi ha cap anunci en els ultims 3 minuts: el PC de Ferran no te l'script (Iniciar-relay.bat) en marxa."
elif printf '%s' "$last" | grep -q '\\"closed\\":true'; then
  info "L'ultim anunci diu que el relay s'ha TANCAT."
else
  RELAY=$(printf '%s' "$last" | grep -o 'wss://[a-z0-9.-]*\.trycloudflare\.com/canica' | tail -1)
  if [ -n "$RELAY" ]; then ok "Relay anunciat: $RELAY"; else info "L'anunci no te una adreca valida (wss://*.trycloudflare.com/canica)."; fi
fi
echo

echo "4) Arriba el trafic a Cloudflare / trycloudflare.com des d'esta xarxa?"
code=$(curl -4 -sS -o /dev/null -m 10 -w '%{http_code}' https://api.trycloudflare.com/ 2>/dev/null)
if [ -n "$code" ] && [ "$code" != "000" ]; then ok "HTTPS a api.trycloudflare.com: $code"; else bad "HTTPS a api.trycloudflare.com sense resposta (filtre de xarxa o de categoria?)"; fi
if [ -n "$RELAY" ]; then
  host=${RELAY#wss://}; host=${host%%/*}
  code=$(curl -4 -sS -o /dev/null -m 10 -w '%{http_code}' "https://$host/" 2>/dev/null)
  if [ -n "$code" ] && [ "$code" != "000" ]; then ok "HTTPS a $host: $code"; else bad "HTTPS a $host sense resposta"; fi
  head=$(curl -4 -sS -i -m 10 --http1.1 -H 'Connection: Upgrade' -H 'Upgrade: websocket' -H 'Sec-WebSocket-Version: 13' \
        -H 'Sec-WebSocket-Key: dGhlIHNhbXBsZSBub25jZQ==' "https://$host/canica" -o - 2>/dev/null | head -1 | tr -d '\r')
  case "$head" in
    *101*) ok "WebSocket al relay: 101 Switching Protocols  <- el joc podra jugar per aci" ;;
    "")    bad "WebSocket al relay sense resposta" ;;
    *)     bad "WebSocket al relay: $head" ;;
  esac
else
  info "Sense relay anunciat no es pot provar el WebSocket final."
fi
echo

echo "5) Per comparar: el camp antic (Bore) i el control"
if timeout 6 bash -c 'exec 3<>/dev/tcp/bore.pub/7835' 2>/dev/null; then ok "TCP bore.pub:7835"; else info "TCP bore.pub:7835 sense resposta (a Batoi es sap que esta bloquejat)"; fi
echo

if [ "$FAILS" -eq 0 ] && [ -n "$RELAY" ]; then
  echo "VEREDICTE: tot arriba. Obri el joc en mode AUTOMATIC i crea/entra a una sala."
elif [ "$FAILS" -eq 0 ]; then
  echo "VEREDICTE: la xarxa arriba, pero ara mateix no hi ha cap relay en marxa. Que s'obrisca Iniciar-relay.bat a casa."
else
  echo "VEREDICTE: hi ha $FAILS prova(es) que fallen; mira les linies [FALLA]. Envia aquest informe ($OUT)."
fi
