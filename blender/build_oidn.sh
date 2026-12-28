#!/bin/bash
# Compiles Intel Open Image Denoise (CPU only) for this phone's chip, which has no SVE.
set -e
cd ~/tools
[ -d ispc/bin ] || curl -sL https://github.com/ispc/ispc/releases/download/v1.32.0/ispc-v1.32.0-linux.aarch64.tar.gz | tar xz -C ispc --strip-components=1
[ -f oidn-src/CMakeLists.txt ] || curl -sL https://github.com/RenderKit/oidn/releases/download/v2.5.1/oidn-2.5.1.src.tar.gz | tar xz -C oidn-src --strip-components=1
echo unpacked; grep -rnE "sve|--cpu|neon-|march|mcpu" oidn-src/CMakeLists.txt oidn-src/cmake oidn-src/devices/cpu/CMakeLists.txt | head -20
B=~/tools/blender/root/usr
cmake -S oidn-src -B oidn-build -G Ninja -DCMAKE_BUILD_TYPE=Release -DCMAKE_INSTALL_PREFIX=$HOME/tools/oidn-phone -DISPC_EXECUTABLE=$HOME/tools/ispc/bin/ispc -DOIDN_APPS=OFF -DOIDN_FILTER_RTLIGHTMAP=ON $OIDN_EXTRA
nice cmake --build oidn-build -j4 && cmake --install oidn-build && echo BUILT
