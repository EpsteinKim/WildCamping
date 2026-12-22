#!/bin/zsh
# Plays stages of SpringPlay.cs in the built game, hidden: spring (pictures; a further argument -only 30,31 limits them) springwalk springbath springsaved (takes up the journey of springbath, same call) springgpu.
# Tools/check_spring.sh <stage...> [-only numbers], after Tools/unity.sh SpringBuilder.Try or .Again 'PLAYER BUILT'. Pictures and reports: a new folder Logs/spring/run-NN each time, named at the end.
cd "${0:a:h}/.."
n=1; while [[ -e Logs/spring/run-${(l:2::0:)n} ]]; do (( n++ )); done
D=$PWD/Logs/spring/run-${(l:2::0:)n}; source Tools/outside.sh
more=(); stages=(); while (( $# )); do [[ $1 == -only ]] && { more=(-only $2); shift; } || stages+=$1; shift; done
for stage in $stages; do
  if [[ $stage == springgpu ]]; then
    # Other checkouts rendering at the same time spoil the numbers, so hold both Unity turns, as bench.sh does.
    for k in 1 2; do until mkdir /tmp/wildcamping-unity-$k 2>/dev/null; do sleep 2; done; echo $$ > /tmp/wildcamping-unity-$k/pid; done
    trap 'rm -rf /tmp/wildcamping-unity-1 /tmp/wildcamping-unity-2' EXIT INT TERM
    for i in {1..120}; do ps -axo command | grep -E '^/[^ ]*/Builds/[^ ]*app/Contents/MacOS/' >/dev/null || break; sleep 2; done
  fi
  # One run holding both turns is measuring.
  while [[ $stage != springgpu ]] && cmp -s /tmp/wildcamping-unity-1/pid /tmp/wildcamping-unity-2/pid; do sleep 2; done
  open -g -j -n -a "$PWD/Builds/WildCamping.app" --args -ApplePersistenceIgnoreState YES -campcheck $D $stage $more -logFile $D/player-$stage.log -screen-fullscreen 0 -screen-width 1280 -screen-height 720
  sleep 5
  for i in {1..175}; do pgrep -f "$PWD/Builds/WildCamping.app" >/dev/null || break; sleep 1; done
  pgrep -f "$PWD/Builds/WildCamping.app" >/dev/null && { echo "STOPPED after three minutes"; pkill -f "$PWD/Builds/WildCamping.app"; sleep 2; }
  echo "== $stage"; cat $D/report-$stage.txt
  grep -q '^done$' $D/report-$stage.txt || echo "WRONG $stage did not reach its end"
done
echo "PICTURES $D"
