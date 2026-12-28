#!/bin/zsh
# The player's hands and sleeves, from Blender in background mode. Tools/make_hands.sh <stage>...  Stages, in order:
#   shape weights scan fit close sleeve bend cloth bakes skin grips code press shade held export      (held writes the holds on a fish, which trace.py took from photographs; look draws the hand on the rods; grips takes GRIPS=spin,fly and STEPS=9000)
# HANDS_WORK keeps what lies between the stages. HANDS_BODY: human_base_meshes_bundle.blend of the Blender Foundation (CC0),
# HANDS_SCAN: Male Hand by Lassi Kaukonen as .glb (CC BY 4.0). HANDS_GRIPPED: scan.npz, which `scan` makes from the hand.glb beside it,
# Hand Scan 5.1 of jmulibraries (CC BY 4.0), a real hand round a handle. All are named with their addresses in CREDITS.md.
cd ${0:A:h}/..
export HANDS_CODE=$PWD/Tools/hands HANDS_WORK=${HANDS_WORK:-$HOME/Library/Caches/WildCampingWork/hands}; export PYTHONPATH= PYTHONDONTWRITEBYTECODE=1
mkdir -p $HANDS_WORK/out $HANDS_WORK/tex
for s in "$@"; do
    a=(); [ $s = grips ] && a=(-- ${GRIPS:-all} ${STEPS:-9000}); [ $s = code -o $s = held -o $s = press -o $s = shade ] && a=(-- $PWD/Assets/Scripts/Body/Grips.cs); [ $s = export -o $s = cloth ] && a=(-- $PWD/Assets/Art/Hands)
    SIZE=${SIZE:-2048} Tools/blender.sh --factory-startup -b -P Tools/hands/$s.py $a 2>&1 | grep -vE "^(Info|Saved|Time|Fra|Blender|$)|Deprecation|render  |use_nodes|^ *$" | cut -c1-400
done
