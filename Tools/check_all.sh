#!/bin/zsh
# The one full check after merging two or three features: builds world and player, measures, fishes, rows, climbs to the fall. About 25 minutes.
# Tools/check_all.sh > Logs/check_all.txt in the background; then look at the pictures it names. -s takes the world and player as they are.
cd "${0:a:h}/.."
err() { grep -hE 'Exception' -A4 Logs/player.log | head -8; }
keep() { mkdir -p Logs/keep/all; for v in "$@"; do cp Logs/bench/$v.jpg Logs/keep/all/$v$tag.jpg; done; }
[[ $1 == -s ]] || ./shoot.sh -b || { echo 'WORLD FAILED'; grep -E 'Exception|error CS' -A6 Logs/WorldBuilder.Build.log | head -12; exit 1; }
echo '### evening'; tag=-evening; ./bench.sh ${1:--build} || exit 1; err; keep shore-0 wood-0 overlook-0 camp-0 meadow-0
echo '### night'; tag=-night; ./bench.sh -s -hour 23; err; keep shore-0 camp-0
echo '### north wall'; tag=; ./bench.sh -s -wall -hour 13; err; keep foot-0 face-0 summit-0
echo '### fishing'; ./bench.sh -s -fish | tail -1; err; keep fish-3-waiting fish-6-landed
echo '### boat'; cp -Rc Builds/WildCamping.app Builds/Boat-$$.app && mkdir -p Builds/old && { [[ -e Builds/Boat.app ]] && mv Builds/Boat.app Builds/old/Boat-$$.app; mv Builds/Boat-$$.app Builds/Boat.app; }
Tools/check_boat.sh -s | grep -E '^---|ok|WRONG'
echo '### stream'; Tools/check_stream.sh 05,07,11,16 | tail -1; Tools/check_stream.sh -s walk | grep -E 'bank|ledge|pool|cup|WRONG'
echo "PICTURES $PWD/Logs/keep/all"
