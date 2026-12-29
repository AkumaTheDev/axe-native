#!/bin/bash
# One round. Unity is already signed in. ci/stage says what: "app" makes, checks and releases it; "try" is the same without releasing;
# "look guns desk" only takes the pictures of those parts.
cd /work; export BUILD_NUMBER=$(cat /link/number); rm -rf out/*; mkdir -p out/shots; export SHOTS=/work/out/shots APK=/work/out/schizo-axe.apk
STAGE=$(tr -d '\n' < ci/stage)
clean(){ sed -E "s/${KEYSTORE_PASS:-none}/***/g" "$1" | sed -E 's/[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]+/(email)/g; /[Ll]icens|[Aa]ccess.?[Tt]oken|[Ss]erial/d'; }
# a copy of Unity at work: its name, screen, folder and job
unity(){
  local at=$SECONDS; rm -f "/tmp/unity-$1.log"
  xvfb-run -n "$2" -s "-screen 0 1280x720x24" unity-editor -batchmode -quit -force-glcore -buildTarget Android -projectPath "$3" -executeMethod "Build.$4" -logFile "/tmp/unity-$1.log" > /dev/null 2>&1
  local x=$?; echo $x > "/tmp/end-$1"; echo "AXE $1 ended with $x after $((SECONDS - at)) s"
}
# Two copies cannot share a folder, so each has its own, kept for the next round. Only what is written by hand is brought over then.
folder(){
  if [ -d "$1" ]; then
    rm -rf "$1/../made"; mv "$1/Assets/Game/Made" "$1/../made" 2> /dev/null; rm -rf "$1/Assets" "$1/Packages" "$1/ProjectSettings"
    tar c -C unity --exclude=./Library --exclude=./Temp --exclude=./Assets/Game/Made . | tar x -C "$1"
    [ -d "$1/../made" ] && mv "$1/../made" "$1/Assets/Game/Made"
  else mkdir -p "$1"; tar c -C unity --exclude=./Temp --exclude=./Library/Bee . | tar x -C "$1"; fi
  mkdir -p "$1/../ci"; cp ci/stage "$1/../ci/stage"
}
rm -f /tmp/end-* /tmp/unity-*.log; T=$SECONDS
if [ "$STAGE" = app ] || [ "$STAGE" = try ]; then
  # the app and the checks at the same time; the checks are shared out so that each lot takes about as long as the others
  L=("first button feet swings marker ware fort heights" "hills guns" "shop" "desk air falls plants")
  for i in 0 1 2 3; do folder "/tmp/look$i/unity" & done; wait; echo "AXE folders ready after $((SECONDS - T)) s, $(du -sh /tmp/look0 | cut -f1) each"
  unity app 90 /work/unity Make &
  for i in 0 1 2 3; do PARTS=${L[$i]} unity "look$i" $((91 + i)) "/tmp/look$i/unity" Check & done
  while [ "$(ls /tmp/end-* 2> /dev/null | wc -l)" -lt 5 ]; do sleep 20; echo "AXE machine: $(awk '/MemAvailable/{print int($2/1024)}' /proc/meminfo) MB free, load $(cut -d' ' -f1 /proc/loadavg)"; done & wait
  X=0; for n in app look0 look1 look2 look3; do [ "$(cat "/tmp/end-$n")" = 0 ] || X=1; done
  [ "$(grep -h '^AXE sum' /tmp/unity-*.log | sort | uniq -c | awk '{print $1}')" = 5 ] || { echo "AXE note: the scenes differ"; grep -H '^AXE sum' /tmp/unity-*.log; }
  [ "$(cat /tmp/unity-look?.log | grep -c '^AXE part .* took')" = 15 ] || { echo "AXE WRONG not every part was checked"; X=1; }
  [ $X = 0 ] && [ "$STAGE" = try ] && X=3
else
  unity all 90 /work/unity All; X=$(cat /tmp/end-all)
fi
for f in /tmp/unity-*.log; do echo "======== $(basename "$f" .log)"; clean "$f"; done > out/unity.log
grep -E '^AXE|error CS|Shader error|Exception:|BuildFailed' out/unity.log | sort -u | head -80
[ $X = 3 ] && { echo "pictures ready to look at"; chmod -R a+rwX out unity; exit 3; }
if [ $X = 0 ] && command -v python3 > /dev/null; then python3 -I ci/physics.py "$APK" || X=1; fi
if [ $X = 0 ] && [ -s "$APK" ]; then bash ci/sign.sh "$APK" 2>&1 | tee out/sign.log; X=${PIPESTATUS[0]}; else X=1; fi
ls -la out; chmod -R a+rwX out unity; exit $X
