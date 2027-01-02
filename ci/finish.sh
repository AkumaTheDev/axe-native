#!/bin/bash
# On GitHub: puts the shares of a build together. An app is released only if every machine did its share, nothing was wrong, and no check was left out.
mkdir -p all out/shots; cd all; how=ok; app=$([ "$(cut -d' ' -f1 ../ci/stage)" = app ] && echo yes)
for n in 1 2 3; do gh release download signin -p "$GITHUB_RUN_ID*" --clobber && break; sleep 5; done
for s in 1 2 3 4 5 6 7 8 ${app:+app}; do
  mkdir $s; tar xzf "$GITHUB_RUN_ID-$s.tgz" -C $s || { echo "share $s is missing" | tee -a ../out/unity.log; how=bad; continue; }
  cat $s/out/unity.log >> ../out/unity.log; cp $s/out/shots/* ../out/shots/ 2> /dev/null; cp $s/out/sign.log ../out/ 2> /dev/null
  want=look; [ $s = app ] && want=ok; [ "$(cat $s/out/how)" = $want ] || { echo "share $s: $(cat $s/out/how)"; how=bad; }
done
cd ..; L=out/unity.log
did=$(grep -aoE '^AXE part [a-z]+ took' $L | sort -u | wc -l); all=$(grep -aoE '^AXE parts: [0-9]+' $L | head -1 | tr -dc 0-9)
echo "parts checked: $did of $all"
grep -aqE '^AXE WRONG|Shader error|error CS' $L && how=bad
if [ "$app" ]; then [ "$all" ] && [ "$did" = "$all" ] || { echo "AXE WRONG only $did of $all parts were checked" | tee -a $L; how=bad; }; [ -s "all/$GITHUB_RUN_ID.apk" ] || how=bad
elif [ $how = ok ]; then how=look; fi
if [ "$GITHUB_REF" = refs/heads/main ]; then
  if [ $how = ok ]; then
    mv "all/$GITHUB_RUN_ID.apk" schizo-axe.apk
    gh release create "build-$NUMBER" schizo-axe.apk --target "$GITHUB_SHA" --title "Schizo Axe build $NUMBER" --notes "Download schizo-axe.apk and open it to install." && echo "RELEASED build-$NUMBER" || how=bad
  fi
  tar czf round.tgz out && gh release upload signin round.tgz --clobber > /dev/null
  gh release edit signin --draft --notes "$GITHUB_RUN_ID $(date +%s) $how $GITHUB_SHA" > /dev/null
else tar czf try.tgz out && gh release upload signin try.tgz --clobber > /dev/null; fi
# (this run's own pieces only)
for f in all/$GITHUB_RUN_ID*; do gh release delete-asset signin "$(basename "$f")" -y 2> /dev/null; done
gh release delete-asset signin "$GITHUB_RUN_ID.apk" -y 2> /dev/null
echo "round over: $how"; [ $how != bad ]
