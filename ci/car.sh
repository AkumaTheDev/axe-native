#!/bin/bash
# Unpacks the car (somebody else's model, so it is kept locked here) for the editor to build in. "pack" locks a new one, on the owner's machine.
set -e; cd "$(dirname "$0")/.."; T=unity/Assets/Game/Car
if [ "$1" = pack ]; then
  export KEYSTORE_PASS=${KEYSTORE_PASS:-$(cat source/signing/pass.txt)}
  tar c -C source/car/out car.bytes car_wide.png car_fine.png car_bump.png carsound.bytes -C ../../van/out van.bytes van_wide.png van_fine.png van_top.json vansound.bytes -C ../../store2/out two_props.jpg two_goods.jpg two_floor.jpg two_floor_n.jpg two_wood.jpg two_ceil.jpg two_light.png two_halo.png -C Models two.fbx two_solid.fbx two_loose.fbx -C ../../../donut/out dn_props.jpg dn_goods.jpg dn_sign.png dn_wood.jpg dn_tile.jpg dn_kitchen.jpg dn_paver.jpg dn_panel.jpg dn_ceil.jpg dn_grass.jpg dn_light.png -C Models dn.fbx dn_solid.fbx dn_loose.fbx $(for d in . Textures Models; do echo -C $PWD/source/mall/build/$d; (cd source/mall/build/$d; ls ml_* mlt_* 2>/dev/null); done) | xz -6 -T4 | openssl enc -aes-256-cbc -pbkdf2 -iter 300000 -salt -pass env:KEYSTORE_PASS -out ci/car.bin
  ls -la ci/car.bin
else
  sudo mkdir -p $T; sudo chmod a+rwx $T
  openssl enc -d -aes-256-cbc -pbkdf2 -iter 300000 -pass env:KEYSTORE_PASS -in ci/car.bin | xz -d | sudo tar x --no-same-owner -C $T
  ls -la $T
fi
