#!/bin/bash
# One try at building the game. Unity is already signed in.
cd /work; export BUILD_NUMBER=$(cat /link/number); rm -rf out/*; mkdir -p out/shots; export SHOTS=/work/out/shots APK=/work/out/schizo-axe.apk
xvfb-run -a -s "-screen 0 1280x720x24" unity-editor -batchmode -quit -force-glcore -buildTarget Android -projectPath /work/unity -executeMethod Build.All -logFile /tmp/unity.log > /dev/null 2>&1; X=$?
sed -E "s/${KEYSTORE_PASS:-none}/***/g" /tmp/unity.log | sed -E 's/[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]+/(email)/g; /[Ll]icens|[Aa]ccess.?[Tt]oken|[Ss]erial/d' > out/unity.log
grep -E '^AXE|error CS|Shader error|Exception:|BuildFailed' out/unity.log | sort -u | head -60
# a drawing the phone cannot use is no small thing: it falls back to another one there, and the roads looked like paving (build 46)
grep -q "Shader error" out/unity.log && { echo "a drawing does not go into the phone's language"; X=1; }
[ $X = 3 ] && { echo "pictures ready to look at"; chmod -R a+rwX out unity; exit 3; }
if [ $X = 0 ] && command -v python3 > /dev/null; then python3 -I ci/physics.py "$APK" || X=1; fi
if [ $X = 0 ] && [ -s "$APK" ]; then bash ci/sign.sh "$APK" 2>&1 | tee out/sign.log; X=${PIPESTATUS[0]}; else X=1; fi
ls -la out; chmod -R a+rwX out unity; exit $X
