#!/bin/zsh
# Plays single stages of PolishPlay.cs in the built game, hidden: hoop hoop2 hoop3 hitches trade print day day2 day3 old rings rings2 flybook flybook2 floatbook floatbook2 afloat aboard aboardfloat catch slack signs signs2 signs3 signs4 splash splash2 splash3 splash4 landsmall rises rises2 rises3 waters waters2 tabs bag bag2 bagaway made sticks favour favour2 glasses peer peer2 plumb plumb2 disgorge disgorge2 log weather weather2 weather3 steam stones lie eat pick fire fire2 minutes move catfish map map2 stone stone2 stoneeat. Pictures and report-<stage>.txt: Logs/polish/<name>.
# Tools/check_polish.sh <name> <stage...>, after Tools/unity.sh Builder.Mac 'PLAYER BUILT'. APP=Trial plays Builds/Trial.app instead. EXTRA="-linelook 1" adds arguments to the game.
cd "${0:a:h}/.."; D=$PWD/Logs/polish/$1; source Tools/outside.sh; shift
[[ -n $SAVE ]] && cp -R "$SAVE" $D/save # SAVE=<folder of an older save>: for a stage ending in 2 or 3
for stage in "$@"; do
  [[ $stage == *[23] ]] || rm -rf $D/save
  while cmp -s /tmp/wildcamping-unity-1/pid /tmp/wildcamping-unity-2/pid; do sleep 3; done # one run holds both: it is measuring
  # The game ends by itself after three minutes or at an exception; should it hang, this ends it.
  ( sleep 200; pkill -f -- "-campcheck $D $stage" ) & watch=$!
  caffeinate -s open -g -j -n -W -a "$PWD/Builds/${APP:-WildCamping}.app" --args -ApplePersistenceIgnoreState YES -campcheck $D $stage -logFile $PWD/Logs/polish-$stage.log -screen-fullscreen 0 -screen-width 1280 -screen-height 720 ${=EXTRA}
  pkill -P $watch; kill $watch 2>/dev/null
  cat $D/report-$stage.txt
  grep -q '^done$' $D/report-$stage.txt || echo "WRONG $stage did not reach its end"
done
