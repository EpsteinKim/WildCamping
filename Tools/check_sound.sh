#!/bin/zsh
# Builds a player with camp and sound and lets it fire every sound, hidden and without using the speakers. Report and recordings: Logs/sound. -s skips the build, -short stays 2 s at each place.
cd "${0:a:h}/.."; D=$PWD/Logs/sound; rm -rf $D; mkdir -p $D
[[ $1 == -s ]] || Tools/unity.sh SoundBuilder.BuildCheck 'SOUND PLAYER BUILT' || exit 1
open -g -j -n -a "$PWD/Builds/SoundCheck.app" --args -soundcheck $D -logFile $PWD/Logs/sound-player.log -screen-fullscreen 0 -screen-width 320 -screen-height 180 ${@:#-s}
for i in {1..900}; do [[ -f $D/sound.txt ]] && break; sleep 1; (( i > 20 )) && ! pgrep -f "$PWD/Builds/SoundCheck.app" >/dev/null && break; done
cat $D/sound.txt || { tail -30 Logs/sound-player.log; pkill -f "$PWD/Builds/SoundCheck.app"; exit 1 }
