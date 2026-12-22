#!/bin/zsh
# Builds a player and lets it photograph the lake and the pond and measure the mirror, hidden. Report and pictures: Logs/mirror. -s skips the build; further arguments go to the player, such as -memory, which only lists what the pictures take.
cd "${0:a:h}/.."; D=$PWD/Logs/mirror; rm -rf $D; source Tools/outside.sh
[[ $1 == -s ]] || Tools/unity.sh MirrorBuilder.BuildCheck 'MIRROR PLAYER BUILT' || exit 1
[[ $1 == -s ]] && shift
# Other checkouts rendering at the same time spoil the numbers, so hold both Unity turns while measuring.
for n in 1 2; do
  lock=/tmp/wildcamping-unity-$n
  until mkdir $lock 2>/dev/null; do kill -0 "$(cat $lock/pid 2>/dev/null || echo $$)" 2>/dev/null || rm -rf $lock; sleep 2; done
  echo $$ > $lock/pid
done
trap 'rm -rf /tmp/wildcamping-unity-1 /tmp/wildcamping-unity-2' EXIT INT TERM
open -g -j -n -a "$PWD/Builds/MirrorCheck.app" --args -ApplePersistenceIgnoreState YES -mirrorcheck $D -logFile $PWD/Logs/mirror-player.log -screen-fullscreen 0 -screen-width 320 -screen-height 180 "$@"
for i in {1..700}; do [[ -f $D/mirror.txt ]] && break; sleep 1; (( i > 20 )) && ! pgrep -f "$PWD/Builds/MirrorCheck.app" >/dev/null && break; done
cat $D/mirror.txt || { tail -30 Logs/mirror-player.log; pkill -f "$PWD/Builds/MirrorCheck.app"; exit 1 }
