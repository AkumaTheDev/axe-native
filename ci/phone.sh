#!/bin/bash
# Run on the phone: starts a build on GitHub and opens its Unity sign-in page here. "test" only checks that the page arrives.
R=AkumaTheDev/axe-native; cd ~/projects/axe-native || exit 1; T=$(mktemp -d)
old=$(gh run list -R $R -e workflow_dispatch -L 1 --json databaseId --jq '.[0].databaseId'); gh workflow run game.yml -R $R --ref main > /dev/null || exit 1
for i in $(seq 20); do ID=$(gh run list -R $R -e workflow_dispatch -L 1 --json databaseId --jq '.[0].databaseId'); [ -n "$ID" ] && [ "$ID" != "$old" ] && break; ID=; sleep 3; done
[ -n "$ID" ] || { echo "GitHub did not start the build"; exit 1; }; echo "build $ID started, the sign-in page comes in about 5 minutes"
until gh run download $ID -R $R -n signin -D $T 2>/dev/null; do [ "$(gh run view $ID -R $R --json status --jq .status)" = completed ] && { echo "build stopped early"; exit 1; }; sleep 6; done
L=$(openssl enc -d -aes-256-cbc -pbkdf2 -a -pass file:source/signing/pass.txt -in $T/link); rm -r "$T"
[[ $L == https://services.api.unity.com/app-linking/* ]] || { echo "the sign-in page came through broken"; exit 1; }
[ "$1" = test ] && { echo "page arrived, ${#L} characters"; exit; }
/data/data/com.termux/files/usr/bin/termux-open-url "$L" && echo "SIGN-IN PAGE OPENED"
