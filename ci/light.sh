#!/bin/bash
# On GitHub: the light of one part of the high street (.github/workflows/light.yml). Its source and what comes of it are locked with the keystore's word.
set -eo pipefail; L="openssl enc -aes-256-cbc -pbkdf2 -iter 300000 -pass env:KEYSTORE_PASS"
(sudo apt-get update -qq; sudo apt-get install -y -qq libxi6 libxxf86vm1 libxfixes3 libxrender1 libgl1 libegl1 libsm6 libxkbcommon0 libice6) > /dev/null 2>&1 &
gh release download signin -p street_src.bin -D "$RUNNER_TEMP"; $L -d -in "$RUNNER_TEMP/street_src.bin" | tar x; wait
chmod o+x "$HOME"; sudo mkdir -p /root/projects/melting-face-promo/promo /root/tools/oidn-phone /root/tools/tbb-dev; sudo ln -sfn "$PWD" /root/projects/axe-native
sudo ln -sfn "$PWD/source/street/font" /root/projects/melting-face-promo/promo/assets; D=$(ls -d "$HOME"/blender/blender-*); sudo ln -sfn "$D/lib" /root/tools/oidn-phone/lib; sudo ln -sfn "$D/lib" /root/tools/tbb-dev/lib
mkdir -p out source/mall/build/Models source/street/build/Models; cd /root/projects/axe-native 2> /dev/null || true
if [ "$PART" = street ]; then sudo env HOME=/root "$D/blender" -b --factory-startup --python blender/street_game.py -- ${SPP:-64} "$PWD/out/v_street" > out/street.log 2>&1 || true
else sudo env HOME=/root MALL="$PART" STREET=1 VIEWS=1 PIC_SIZE=2048 PIC_SPP=64 "$D/blender" -b --factory-startup --python blender/mall.py -- 64 "$PWD/out/v_$PART" > out/"$PART".log 2>&1 || true; fi
sudo chown -R "$(id -u)" out source; grep -E "^P (front|side|light|picture|denoise|done|walk|parts|solid)|^S |Error|line [0-9]" out/"$PART".log | cut -c1-240
if [ "$PART" = street ]; then cp -r source/street/build/. out/; else mkdir -p out/Models; cp source/mall/build/Models/ml_"$PART"*.fbx out/Models/; cp source/mall/build/ml_"$PART"_light.png out/; fi
tar c out | $L -salt -out "$RUNNER_TEMP/lit_$PART.bin"; for n in 1 2 3; do gh release upload signin "$RUNNER_TEMP/lit_$PART.bin" --clobber && break; sleep 4; done
grep -q "^P done" out/"$PART".log
