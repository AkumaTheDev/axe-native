#!/bin/bash
# On GitHub: runs the build and leaves each new Unity sign-in page, encrypted, in a hidden draft release for the phone.
K=$RUNNER_TEMP/link; mkdir -p "$K" out; printf '%s' "$KEYSTORE_B64" | base64 -d > "$RUNNER_TEMP/axe.p12"
gh release view signin > /dev/null 2>&1 || gh release create signin --draft --title "Sign-in (automatic)" --notes - > /dev/null
gh release edit signin --draft --notes - > /dev/null
docker run -d --name game -v "$PWD:/work" -v "$K:/link" -v "$RUNNER_TEMP/axe.p12:/axe.p12:ro" -e KEYSTORE_FILE=/axe.p12 -e KEYSTORE_PASS -e BUILD_NUMBER "$IMAGE" bash /work/ci/build.sh > /dev/null || exit 1
docker logs -f game & last=
while [ "$(docker inspect -f '{{.State.Running}}' game)" = true ]; do
  now=$(cat "$K/url" 2> /dev/null)
  if [ "$now" != "$last" ]; then
    n=used; [ "$now" ] && n=$(printf '%s' "$now" | openssl enc -aes-256-cbc -pbkdf2 -a -A -pass env:KEYSTORE_PASS)
    gh release edit signin --draft --notes "$GITHUB_RUN_ID $(date +%s) $n" > /dev/null && last=$now
  fi
  sleep 3
done
wait; exit "$(docker wait game)"
