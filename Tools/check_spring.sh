#!/bin/zsh
# Plays stages of SpringPlay.cs in the built game, hidden: spring (pictures; a further argument -only 30,31 limits them) springwalk springbath springsaved (takes up the journey of springbath, same call) springgpu.
# Tools/check_spring.sh <stage...> [-only numbers], after Tools/unity.sh SpringBuilder.Try or .Again 'PLAYER BUILT'. Pictures and reports: a new folder Logs/spring/run-NN each time, named at the end.
cd "${0:a:h}/.."
n=1; while [[ -e Logs/spring/run-${(l:2::0:)n} ]]; do (( n++ )); done
D=$PWD/Logs/spring/run-${(l:2::0:)n}; mkdir -p $D
more=(); stages=(); while (( $# )); do [[ $1 == -only ]] && { more=(-only $2); shift; } || stages+=$1; shift; done
for stage in $stages; do
  # Both turns taken means that somebody is measuring.
  while [[ -e /tmp/wildcamping-unity-1 && -e /tmp/wildcamping-unity-2 ]]; do sleep 2; done
  open -g -j -n -a "$PWD/Builds/WildCamping.app" --args -campcheck $D $stage $more -logFile $D/player-$stage.log -screen-fullscreen 0 -screen-width 1280 -screen-height 720
  sleep 5
  for i in {1..175}; do pgrep -f "$PWD/Builds/WildCamping.app" >/dev/null || break; sleep 1; done
  pgrep -f "$PWD/Builds/WildCamping.app" >/dev/null && { echo "STOPPED after three minutes"; pkill -f "$PWD/Builds/WildCamping.app"; sleep 2; }
  echo "== $stage"; cat $D/report-$stage.txt
done
echo "PICTURES $D"
