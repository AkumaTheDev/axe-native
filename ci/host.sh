#!/bin/bash
# On GitHub: runs the build. Each new Unity sign-in page goes, encrypted, into a hidden draft release for the phone.
# When a try fails, its log goes there too, and the next push to main starts another try.
K=$RUNNER_TEMP/link; mkdir -p "$K" out; [ -s "$RUNNER_TEMP/axe.p12" ] || exit 1
gh release view signin > /dev/null 2>&1 || gh release create signin --draft --title "Sign-in (automatic)" --notes - > /dev/null
say(){ gh release edit signin --draft --notes "$GITHUB_RUN_ID $(date +%s) $1" > /dev/null; }
gh release edit signin --draft --notes - > /dev/null
bash ci/move.sh || exit 1
mkdir -p "$RUNNER_TEMP/sess"; [ "$UNITY_SESSION" ] && printf '%s' "$UNITY_SESSION" | base64 -d | xz -d | tar x -C "$RUNNER_TEMP/sess"
docker run -d --name game -v "$PWD:/work" -v "$K:/link" -v "$RUNNER_TEMP/axe.p12:/axe.p12:ro" -v "$RUNNER_TEMP/sess:/sess:ro" -e ASK -e KEYSTORE_PASS -e BUILD_NUMBER "$IMAGE" bash /work/ci/build.sh > /dev/null || exit 1
docker logs -f game & last=
while [ "$(docker inspect -f '{{.State.Running}}' game)" = true ]; do
  now=$(cat "$K/url" 2> /dev/null)
  if [ "$now" != "$last" ]; then
    n=used; [ "$now" ] && n=$(printf '%s' "$now" | openssl enc -aes-256-cbc -pbkdf2 -a -A -pass env:KEYSTORE_PASS)
    say "$n" && last=$now
  fi
  if [ -e "$K/failed" ]; then
    tar czf "$RUNNER_TEMP/failed.tgz" out && gh release upload signin "$RUNNER_TEMP/failed.tgz" --clobber > /dev/null; say failed
    old=$(git rev-parse HEAD); end=$((SECONDS + 2700))
    while [ $SECONDS -lt $end ]; do
      git fetch -q --depth 1 origin main && [ "$(git rev-parse FETCH_HEAD)" != "$old" ] && git reset -q --hard FETCH_HEAD && break; sleep 10
    done
    if [ "$(git rev-parse HEAD)" = "$old" ]; then sudo touch "$K/stop"; else echo "new try with $(git log -1 --format=%h)"; bash ci/move.sh; say building; sudo rm -f "$K/failed"; fi
  fi
  sleep 3
done
wait; exit "$(docker wait game)"
