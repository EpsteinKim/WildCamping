#!/bin/zsh
# Rebuild the world and render the check views into Logs/shots. ./shoot.sh -s skips the rebuild.
cd "${0:a:h}"; mkdir -p Logs
U=/Applications/Unity/Hub/Editor/6000.6.11f1/Unity.app/Contents/MacOS/Unity
run() { $U -batchmode -quit -projectPath "$PWD" -executeMethod $1 -logFile Logs/$1.log; local r=$?; grep -E 'error CS|Exception:|WORLD BUILT|SHOTS DONE' Logs/$1.log | sort -u; return $r }
[[ $1 == -s ]] || run WorldBuilder.Build || exit 1
run WorldBuilder.Shoot
