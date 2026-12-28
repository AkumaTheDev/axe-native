#!/bin/bash
# On the phone. start: starts a build on GitHub. open: opens its newest Unity sign-in page here. test: like open, without opening it.
R=AkumaTheDev/axe-native; cd ~/projects/axe-native || exit 1
if [ "$1" = start ]; then gh workflow run game.yml -R $R --ref main; exit; fi
for i in $(seq 100); do
  read -r id at x _ <<< "$(gh release view signin -R $R --json body --jq .body 2> /dev/null)"
  if [ "$x" = used ]; then echo "already signed in"; exit; fi
  # a page lasts 5 minutes: skip one that is nearly over and take the next
  if [ "$x" ] && [ $(($(date +%s) - at)) -lt 200 ]; then
    L=$(printf '%s' "$x" | openssl enc -d -aes-256-cbc -pbkdf2 -a -A -pass file:source/signing/pass.txt)
    [[ $L == https://services.api.unity.com/app-linking/* ]] || { echo "the page came through broken"; exit 1; }
    [ "$1" = test ] && { echo "page ready, build $id"; exit; }
    /data/data/com.termux/files/usr/bin/termux-open-url "$L" && echo "SIGN-IN PAGE OPENED $(date +%T)"; exit
  fi
  sleep 5
done
echo "no sign-in page came"; exit 1
