#!/bin/bash
# Unpacks the car (somebody else's model, so it is kept locked here) for the editor to build in. "pack" locks a new one ("mall" the mall), on the owner's machine.
set -e; cd "$(dirname "$0")/.."; T=unity/Assets/Game/Car
if [ "$1" = pack ]; then
  export KEYSTORE_PASS=${KEYSTORE_PASS:-$(cat source/signing/pass.txt)}
  tar c -C source/car/out car.bytes car_wide.png car_fine.png car_bump.png carsound.bytes -C ../../van/out van.bytes van_wide.png van_fine.png van_top.json vansound.bytes -C ../../store2/out two_props.jpg two_goods.jpg two_floor.jpg two_floor_n.jpg two_wood.jpg two_ceil.jpg two_light.png two_halo.png -C Models two.fbx two_solid.fbx two_loose.fbx -C ../../../donut/out dn_props.jpg dn_goods.jpg dn_sign.png dn_wood.jpg dn_tile.jpg dn_kitchen.jpg dn_paver.jpg dn_panel.jpg dn_ceil.jpg dn_grass.jpg dn_light.png -C Models dn.fbx dn_solid.fbx dn_loose.fbx | xz -6 -T4 | openssl enc -aes-256-cbc -pbkdf2 -iter 300000 -salt -pass env:KEYSTORE_PASS -out ci/car.bin
  ls -la ci/car.bin
elif [ "$1" = mall ]; then
  # the mall (blender/mall.py), in a pack of its own: its models laid open first, or nothing can pack them
  export KEYSTORE_PASS=${KEYSTORE_PASS:-$(cat source/signing/pass.txt)}; B=source/mall/build; rm -rf $B/raw; ${PY:-$HOME/tools/py/bin/python} -I blender/fbx_raw.py $B/raw $B/Models/ml_*.fbx
  (cd $B; tar c ml_*_light.png -C Textures $(cd Textures; ls ml_* mlt_*) -C ../raw $(cd raw; ls)) | xz -6 -T4 | openssl enc -aes-256-cbc -pbkdf2 -iter 300000 -salt -pass env:KEYSTORE_PASS -out ci/mall.bin; rm -rf $B/raw
  ls -la ci/mall.bin
elif [ "$1" = king ]; then
  # the burger place (blender/king.py), the same way
  export KEYSTORE_PASS=${KEYSTORE_PASS:-$(cat source/signing/pass.txt)}; B=source/king/build; rm -rf $B/raw; ${PY:-$HOME/tools/py/bin/python} -I blender/fbx_raw.py $B/raw $B/Models/ml_king*.fbx
  (cd $B; tar c ml_king_light.png -C Textures $(cd Textures; ls ml_king_*) -C ../raw $(cd raw; ls)) | xz -6 -T4 | openssl enc -aes-256-cbc -pbkdf2 -iter 300000 -salt -pass env:KEYSTORE_PASS -out ci/king.bin; rm -rf $B/raw
  ls -la ci/king.bin
elif [ "$1" = street ]; then
  # the high street (blender/street_game.py) and its shops (blender/mall.py with STREET), the same way
  export KEYSTORE_PASS=${KEYSTORE_PASS:-$(cat source/signing/pass.txt)}; B=source/street/build; rm -rf $B/raw; ${PY:-$HOME/tools/py/bin/python} -I blender/fbx_raw.py $B/raw $B/Models/ml_*.fbx
  (cd $B; tar c ml_*_light.png -C Textures $(cd Textures; ls) -C ../raw $(cd raw; ls)) | xz -6 -T4 | openssl enc -aes-256-cbc -pbkdf2 -iter 300000 -salt -pass env:KEYSTORE_PASS -out ci/street.bin; rm -rf $B/raw
  ls -la ci/street.bin
else
  sudo mkdir -p $T; sudo chmod a+rwx $T
  for p in car king street; do openssl enc -d -aes-256-cbc -pbkdf2 -iter 300000 -pass env:KEYSTORE_PASS -in ci/$p.bin | xz -d | sudo tar x --no-same-owner -C $T; done
  ls -la $T
fi
