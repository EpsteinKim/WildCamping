#!/bin/zsh
# Rebuild the world and render the check views into Logs/shots. ./shoot.sh -s skips the rebuild, -b only rebuilds.
cd "${0:a:h}"
run() { Tools/unity.sh $1 "$2" }
[[ $1 == -s ]] || run WorldBuilder.Build 'WORLD BUILT' || exit 1
[[ $1 == -b ]] || run WorldBuilder.Shoot 'SHOTS DONE'
