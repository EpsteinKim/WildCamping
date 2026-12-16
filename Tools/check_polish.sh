#!/bin/zsh
# Plays single stages of PolishPlay.cs in the built game, hidden: steam stones lie eat pick fire fire2 minutes move catfish. Pictures and report-<stage>.txt: Logs/polish/<name>.
# Tools/check_polish.sh <name> <stage...>, after Tools/unity.sh Builder.Mac 'PLAYER BUILT'.
cd "${0:a:h}/.."; D=$PWD/Logs/polish/$1; mkdir -p $D; shift
for stage in "$@"; do
  [[ $stage == fire2 ]] || rm -rf $D/save
  open -g -j -n -W -a "$PWD/Builds/WildCamping.app" --args -campcheck $D $stage -logFile $PWD/Logs/polish-$stage.log -screen-fullscreen 0 -screen-width 1280 -screen-height 720
  cat $D/report-$stage.txt
done
