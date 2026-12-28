#!/bin/bash
# Signs in to Unity through the owner's phone, takes the free licence, builds the game, always hands the licence back.
cat /proc/sys/kernel/random/uuid | tr -d - > /etc/machine-id
export CI=1 UNITY_NO_BANNER=1 UNITY_NO_CRASH_REPORT=1; U=$HOME/.local/bin/unity
curl -fsSL https://unity.com/install.sh | bash > /tmp/install.log 2>&1 || { tail -5 /tmp/install.log; exit 1; }
# this log is public: only error codes are shown, never the account
code(){ grep -hoE '"code": *"[A-Z_]+"' "$@" | sort -u; }
back(){ [ "$lic" ] && "$U" license return --yes --non-interactive --format json > /tmp/back.log 2>&1 && echo "licence handed back" || code /tmp/back.log 2>/dev/null; [ "$kept" ] || { "$U" auth logout > /dev/null 2>&1 && echo "signed out"; }; }
trap back EXIT; trap 'exit 130' INT TERM
# the owner's kept sign-in (a locked GitHub secret, unpacked by host.sh); without it, a page goes to their phone
if [ -s /sess/.local/share/unity-keyring/credentials.json ]; then
  export UNITY_INSECURE_STORAGE=1; mkdir -p ~/.config ~/.local/share; cp -r /sess/.config /sess/.local ~/; chmod -R go-rwx ~/.config/unityhub ~/.local/share/unity-keyring
  for n in 1 2 3; do "$U" cloud org --format json > /tmp/in.out 2> /tmp/in.err && ok=1 kept=1 && echo "signed in by itself" && break; code /tmp/in.out /tmp/in.err; sleep 5; done
fi
[ "$ok" ] || [ "$ASK" != no ] || { echo "::error::The kept Unity sign-in no longer works: sign in again on the phone"; exit 1; }
for n in 1 2 3 4 5 6; do
  [ "$ok" ] && break
  "$U" auth login --insecure-storage --format json > /tmp/in.out 2> /tmp/in.err & L=$!
  for i in $(seq 40); do grep -ohE 'https://services\.api\.unity\.com/app-linking[^" ]+' /tmp/in.err /tmp/in.out | head -1 > /tmp/url; [ -s /tmp/url ] && break; sleep 1; done
  [ -s /tmp/url ] && cp /tmp/url /link/tmp && mv /link/tmp /link/url; echo "sign-in page $n of 6 is ready"
  wait $L && ok=1 && break
  code /tmp/in.out /tmp/in.err
done
rm -f /link/url; [ "$ok" ] || { echo "::error::Not signed in to Unity"; exit 1; }
echo "signed in"
"$U" license activate --personal --accept-eula --non-interactive --format json > /tmp/act.log 2>&1 || { echo "::error::No free Unity licence"; code /tmp/act.log; exit 1; }
lic=1; echo "licence ok"
# one round after another, for as long as host.sh finds new pushes
while :; do
  bash /work/ci/once.sh; case $? in 0) r=ok;; 3) r=look;; *) r=bad;; esac
  echo $r > /link/tmp && mv /link/tmp /link/round
  while [ -e /link/round ]; do [ -e /link/stop ] && exit 0; sleep 1; done
done
