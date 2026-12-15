#!/bin/zsh
# Rebuild the world and render the check views into Logs/shots. ./shoot.sh -s skips the rebuild, -b only rebuilds.
# Unity starts through `open -g -j` so it stays hidden and never takes focus. `open` hides the exit code, so the log decides.
cd "${0:a:h}"; mkdir -p Logs
U=/Applications/Unity/Hub/Editor/6000.6.11f1/Unity.app
run() {
  local log=$PWD/Logs/$1.log; rm -f $log
  open -g -j -n -W -a $U --args -batchmode -quit -projectPath "$PWD" -executeMethod $1 -logFile $log
  grep -E 'error CS|Exception:|WORLD BUILT|SHOTS DONE' $log | sort -u
  grep -q "$2" $log
}
[[ $1 == -s ]] || run WorldBuilder.Build 'WORLD BUILT' || exit 1
[[ $1 == -b ]] || run WorldBuilder.Shoot 'SHOTS DONE'
