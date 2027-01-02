#!/bin/bash
# On GitHub: one machine's share of a build (.github/workflows/quick.yml). SHARE: app makes the app; 1 to 8 each do an eighth of the checks (Look.cs).
# What it made goes to the hidden draft release, where no one but the owner sees it, and finish.sh puts the shares together.
K=$RUNNER_TEMP/link; S=$RUNNER_TEMP/sess; mkdir -p "$K" "$S" out; echo "$NUMBER" > "$K/number"; touch "$K/stop"
if [ "$SHARE" = app ]; then printf '%s' "$KEYSTORE_B64" | base64 -d > "$RUNNER_TEMP/axe.p12"; else touch "$RUNNER_TEMP/axe.p12"; fi
if [ "$SHARE" = app ]; then docker run --rm -v "$PWD:/work" -v "$RUNNER_TEMP/axe.p12:/axe.p12:ro" -e KEYSTORE_PASS "$IMAGE" bash /work/ci/sign.sh test || exit 1; fi
if [ "$SHARE" = 8 ]; then docker run --rm -v "$PWD:/work" "$IMAGE" bash /work/ci/compile.sh || exit 1; fi
bash ci/move.sh && bash ci/car.sh && python3 ci/move_test.py || exit 1
printf '%s' "$UNITY_SESSION" | base64 -d | xz -d | tar x -C "$S" || exit 1
docker run --rm --name game -v "$PWD:/work" -v "$K:/link" -v "$RUNNER_TEMP/axe.p12:/axe.p12:ro" -v "$S:/sess:ro" -e ASK=no -e SHARE -e KEYSTORE_PASS "$IMAGE" bash /work/ci/build.sh
how=$(cat "$K/round" 2> /dev/null || echo none); echo "share $SHARE: $how"
sudo chmod -R a+rwX out; mkdir -p "$RUNNER_TEMP/up"; echo "$how" > out/how
tar czf "$RUNNER_TEMP/up/$GITHUB_RUN_ID-$SHARE.tgz" --exclude='*.apk' out; [ "$how" = ok ] && mv out/schizo-axe.apk "$RUNNER_TEMP/up/$GITHUB_RUN_ID.apk"
for n in 1 2 3; do gh release upload signin "$RUNNER_TEMP"/up/* --clobber > /dev/null && break; sleep 5; done
if [ "$SHARE" = app ]; then [ "$how" = ok ]; else [ "$how" = look ]; fi
