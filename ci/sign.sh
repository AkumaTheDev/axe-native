#!/bin/bash
# Puts the permanent signature on the app, so updates install over each other. "test" tries it on an empty file.
set -e; P=/opt/unity/Editor/Data/PlaybackEngines/AndroidPlayer; export JAVA_HOME=$P/OpenJDK; export PATH=$JAVA_HOME/bin:$PATH
S=$(find $P/SDK/build-tools -name apksigner | sort -V | tail -1); A=$1; M=
if [ "$1" = test ]; then A=/tmp/t.apk; echo x > /tmp/AndroidManifest.xml; jar cfM $A -C /tmp AndroidManifest.xml; M="--min-sdk-version 25"; fi
"$S" sign --ks /axe.p12 --ks-type PKCS12 --ks-key-alias axe --ks-pass env:KEYSTORE_PASS $M "$A"
"$S" verify --print-certs $M "$A" | grep -E 'DN|SHA-256' ; echo "SIGNED OK"
