#!/bin/bash
# clip.sh <frames dir>: draws all missing frames (one Blender only, two crashed the phone), then makes the mp4 and gif
D=$1; cd ~/projects/axe-native
nice -n 15 ~/tools/blender/blender.sh -b -t 4 --python blender/forest.py -- $D 854 8 anim:1:104:1 > $D/log1 2>&1
grep -hE "Traceback|OIDN" $D/log*; N=$(ls $D/0*.png | wc -l); echo "frames $N"; [ $N = 104 ] || exit 1
ffmpeg -v error -y -framerate 30 -i $D/%04d.png -vf tpad=stop_mode=clone:stop_duration=0.6 -c:v libx264 -crf 17 -pix_fmt yuv420p -movflags +faststart renders/schizoaxe-walk-swing.mp4
ffmpeg -v error -y -framerate 30 -i $D/%04d.png -vf "fps=15,scale=600:-1:flags=lanczos,split[a][b];[a]palettegen[p];[b][p]paletteuse=dither=sierra2_4a" renders/schizoaxe-walk-swing.gif
ffmpeg -v error -y -framerate 30 -i $D/%04d.png -vf "select='not(mod(n-3\,12))',scale=427:-1,tile=3x3" -frames:v 1 renders/check.png; ls -la renders/*swing*; echo CLIPDONE
