#!/bin/bash
# On GitHub: runs the builds. The machine stays ready for a while after each one, so the next push skips all the setting up.
# The hidden draft release "signin" says how things stand: "<run> <time> <state> <commit>". States: a locked sign-in page for
# the owner's phone, used, building, then ok (released), look (pictures only) or bad. round.tgz there has the log and pictures.
K=$RUNNER_TEMP/link; S=$RUNNER_TEMP/sess; mkdir -p "$K" "$S" out; [ -s "$RUNNER_TEMP/axe.p12" ] || exit 1
gh release view signin > /dev/null 2>&1 || gh release create signin --draft --title "Sign-in (automatic)" --notes - > /dev/null
say(){ gh release edit signin --draft --notes "$GITHUB_RUN_ID $(date +%s) $1 $(git rev-parse HEAD)" > /dev/null; }
number(){ echo $(($(gh release list -L 30 --json tagName -q '.[].tagName' | sed -n 's/^build-//p' | sort -n | tail -1) + 1)) > "$K/number"; }
say building; number; bash ci/move.sh || exit 1; bash ci/car.sh || exit 1
[ "$UNITY_SESSION" ] && printf '%s' "$UNITY_SESSION" | base64 -d | xz -d | tar x -C "$S"
docker run -d --name game -v "$PWD:/work" -v "$K:/link" -v "$RUNNER_TEMP/axe.p12:/axe.p12:ro" -v "$S:/sess:ro" -e ASK -e KEYSTORE_PASS "$IMAGE" bash /work/ci/build.sh > /dev/null || exit 1
docker logs -f game & last=; how=bad
finish(){ # the round is over: release it if it is an app, and put its log and pictures where the phone finds them
  how=$(cat "$K/round"); n=$(cat "$K/number")
  if [ "$how" = ok ]; then
    gh release create "build-$n" out/schizo-axe.apk --target "$(git rev-parse HEAD)" --title "Schizo Axe build $n" --notes "Download schizo-axe.apk and open it to install." && echo "RELEASED build-$n" || how=bad
  fi
  tar czf "$RUNNER_TEMP/round.tgz" --exclude='*.apk' out && gh release upload signin "$RUNNER_TEMP/round.tgz" --clobber > /dev/null
  say "$how"; echo "round over: $how"
}
again(){ # waits for the next push; fails when none comes, or when it changes the machine's own scripts (a new machine takes it)
  local old=$(git rev-parse HEAD) end=$((SECONDS + 1800))
  while [ $SECONDS -lt $end ] && [ $SECONDS -lt 9000 ]; do
    sleep 4; git fetch -q --depth 1 origin main || continue
    [ "$(git rev-parse FETCH_HEAD)" = "$old" ] && continue
    git diff --quiet "$old" FETCH_HEAD -- ci/host.sh ci/build.sh .github || return 1
    git reset -q --hard FETCH_HEAD; echo "next: $(git log -1 --format='%h %s')"; say building; number
    bash ci/move.sh > /dev/null && bash ci/car.sh > /dev/null && python3 ci/move_test.py && return 0
    how=bad; say bad; echo "the movement library does not work"; old=$(git rev-parse HEAD); end=$((SECONDS + 1800))
  done
  return 1
}
while [ "$(docker inspect -f '{{.State.Running}}' game)" = true ]; do
  now=$(cat "$K/url" 2> /dev/null)
  if [ "$now" != "$last" ]; then
    n=used; [ "$now" ] && n=$(printf '%s' "$now" | openssl enc -aes-256-cbc -pbkdf2 -a -A -pass env:KEYSTORE_PASS)
    say "$n" && last=$now
  fi
  if [ -e "$K/round" ]; then finish; if again; then sudo rm -f "$K/round"; else sudo touch "$K/stop"; break; fi; fi
  sleep 1
done
docker wait game > /dev/null; wait
[ -e "$K/round" ] || say bad
[ "$how" != bad ]
