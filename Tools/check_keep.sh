#!/bin/zsh
# Builds the world and a player, and lets it show the credits, the notebook and letting fish go, hidden. Report and pictures: Logs/keep. -s skips the build, -p builds only the player, -5k takes only the pages on a large screen.
cd "${0:a:h}/.."; D=$PWD/Logs/keep W=1920 H=1080
[[ " $* " == *" -5k "* ]] && { D+=-5k; W=5120; H=2880 }
rm -rf $D; source Tools/outside.sh
[[ " $* " == *" -p "* ]] && what=Player || what=Build
[[ " $* " == *" -s "* ]] || Tools/unity.sh KeepCheck.$what 'KEEP PLAYER BUILT' || exit 1
open -g -j -n -a "$PWD/Builds/Keep.app" --args -ApplePersistenceIgnoreState YES -framecheck $D 4 -logFile $PWD/Logs/keep-player.log -screen-fullscreen 0 -screen-width $W -screen-height $H
sleep 5; for i in {1..400}; do sleep 1; pgrep -f "$PWD/Builds/Keep.app" >/dev/null || break; done
pkill -f "$PWD/Builds/Keep.app"; cat $D/report-4.txt
