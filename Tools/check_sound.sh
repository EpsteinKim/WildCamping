#!/bin/zsh
# Builds a player with camp and sound and lets it fire every sound, hidden and without using the speakers. Report and recordings: a new folder Logs/sound/run-NN. -s skips the build, -w builds the world first, -short stays 2 s at each place, -new plays only rods, fish, waterside and hot stone.
cd "${0:a:h}/.."; mkdir -p Logs/sound; n=1; while [[ -e Logs/sound/run-${(l:2::0:)n} ]]; do ((n++)); done; D=$PWD/Logs/sound/run-${(l:2::0:)n}; source Tools/outside.sh; echo $D
[[ $1 == -s ]] || Tools/unity.sh SoundBuilder.$([[ $1 == -w ]] && echo BuildWorld || echo BuildCheck) 'SOUND PLAYER BUILT' || exit 1
open -g -j -n -a "$PWD/Builds/SoundCheck.app" --args -ApplePersistenceIgnoreState YES -soundcheck $D -logFile $PWD/Logs/sound-player.log -screen-fullscreen 0 -screen-width 320 -screen-height 180 ${@:#-[sw]}
for i in {1..${LIMIT:-170}}; do [[ -f $D/sound.txt ]] && break; sleep 1; (( i > 20 )) && ! pgrep -f "$PWD/Builds/SoundCheck.app" >/dev/null && break; done
cat $D/sound.txt || { tail -30 Logs/sound-player.log; pkill -f "$PWD/Builds/SoundCheck.app"; exit 1 }
