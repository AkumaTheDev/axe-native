#!/bin/bash
# Signs in the free Unity licence, builds the game, always hands the licence back.
C=$(find /opt/unity/Editor/Data -name Unity.Licensing.Client -type f | head -1); cat /proc/sys/kernel/random/uuid | tr -d - > /etc/machine-id
back(){ xvfb-run -a unity-editor -batchmode -nographics -quit -returnlicense -username "$UNITY_EMAIL" -password "$UNITY_PASSWORD" -logFile /tmp/back.log >/dev/null 2>&1; grep -iE 'returned|failed to return' /tmp/back.log | head -3; }
trap back EXIT; trap 'exit 130' INT TERM
for i in 1 2 3 4; do "$C" --activate-all --include-personal --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD" 2>&1 | tee /tmp/act.log | grep -v -F "$UNITY_PASSWORD"; [ ${PIPESTATUS[0]} = 0 ] && ok=1 && break; sleep $((i*15)); done
[ "$ok" ] || { echo "::error::Unity sign-in failed. Check the email and password secrets."; exit 1; }
cd /work; mkdir -p out/shots; export SHOTS=/work/out/shots APK=/work/out/schizo-axe.apk
xvfb-run -a -s "-screen 0 1280x720x24" unity-editor -batchmode -quit -force-glcore -buildTarget Android -projectPath /work/unity -executeMethod Build.All -logFile /work/out/unity.log; X=$?
grep -E '^AXE|error CS|Shader error|Exception|BuildFailed' out/unity.log | sort -u | head -60; ls -la out out/shots; chmod -R a+rwX out unity; [ $X = 0 ] && [ -s "$APK" ]
