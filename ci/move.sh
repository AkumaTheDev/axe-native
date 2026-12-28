#!/bin/bash
# Unpacks 00's movement (private, so it is kept locked here) for the phone and for the check pictures.
# "pack <phone.so> <pc.so>" locks new ones, on the owner's machine.
set -e; cd "$(dirname "$0")/.."; P=unity/Assets/Plugins
if [ "$1" = pack ]; then
  export KEYSTORE_PASS=${KEYSTORE_PASS:-$(cat source/signing/pass.txt)}
  mkdir -p $P/Android/arm64-v8a $P/x86_64; cp "$2" $P/Android/arm64-v8a/libaxemove.so; cp "$3" $P/x86_64/libaxemove.so
  tar c -C $P Android/arm64-v8a/libaxemove.so x86_64/libaxemove.so | xz -9e | openssl enc -aes-256-cbc -pbkdf2 -iter 300000 -salt -pass env:KEYSTORE_PASS -out ci/move.bin
else
  sudo chmod a+rwx $P $P/Android 2> /dev/null || true
  openssl enc -d -aes-256-cbc -pbkdf2 -iter 300000 -pass env:KEYSTORE_PASS -in ci/move.bin | xz -d | sudo tar x --no-same-owner -C $P
fi
ls -la $P/Android/arm64-v8a $P/x86_64
