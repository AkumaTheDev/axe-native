#!/bin/bash
# Compiles all the game code against Unity itself. Needs no licence.
set -e; cd /work/unity; D=/opt/unity/Editor/Data; O=$(mktemp -d)
CSC=$(find $D -name csc.dll -path '*Roslyn*' | head -1); DN=$(find $D -name dotnet -type f | head -1); echo "csc $CSC / $DN"
NS=$(find $D -path '*NetStandard/ref/2.1.0/netstandard.dll' | head -1)
refs(){ for f in "$@"; do echo "-r:$f"; done; }
mapfile -t R < <(refs "$NS" $(find $D/NetStandard/compat -path '*2.1.0*' -name '*.dll' 2>/dev/null) $D/Managed/UnityEngine/UnityEngine*.dll)
"$DN" "$CSC" -nologo -nostdlib -noconfig -langversion:9 -target:library -define:UNITY_6000_3_OR_NEWER -out:$O/Game.dll "${R[@]}" $(find Assets/Game/Scripts -name "*.cs")
mapfile -t E < <(refs $D/Managed/UnityEngine/UnityEditor*.dll $(find $D/PlaybackEngines/AndroidPlayer -maxdepth 1 -name 'UnityEditor.Android*.dll'))
"$DN" "$CSC" -nologo -nostdlib -noconfig -langversion:9 -target:library -out:$O/Editor.dll "${R[@]}" "${E[@]}" -r:$O/Game.dll Assets/Editor/*.cs
echo "CODE OK"; C=$(find $D -name Unity.Licensing.Client -type f | head -1); echo "licence tool: $C"; "$C" --help 2>&1 | grep -iE 'personal|activate-all|return' | head || true
