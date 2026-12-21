#!/bin/zsh
# One run over every feature merged since 2026-12-16, on one build: world, player, unit tests, then each feature's own play test. Roughly an hour.
# Tools/check_new.sh > Logs/check_new.txt in the background (-s: no build and no species, from the tackle on); every test names its pictures. Afterwards Tools/check_all.sh -s for frame times and the older features.
cd "${0:a:h}/.."
if [[ $1 != -s ]]; then
Tools/unity.sh TestRun.All 'TESTS PASSED' || exit 1
./shoot.sh -b || { echo 'WORLD FAILED'; grep -E 'Exception|error CS' -A6 Logs/WorldBuilder.Build.log | head -12; exit 1; }
Tools/unity.sh Builder.Mac 'PLAYER BUILT' || exit 1
echo '### species'; Tools/check_species.sh crucian carp smelt mandarin masu lenok taimen notebook signs
fi
echo '### tackle'; APP=$PWD/Builds/WildCamping.app Tools/check_tackle.sh fly pool lure minnow bait rods rises snag boat release reading
echo '### stream'; mkdir -p Builds/old; [[ -d Builds/StreamCheck.app ]] && mv Builds/StreamCheck.app Builds/old/StreamCheck-$(date +%m%d-%H%M%S).app; ditto Builds/WildCamping.app Builds/StreamCheck.app && Tools/check_stream.sh -s walk
echo '### sound'; LIMIT=400 Tools/check_sound.sh -new
echo '### tarn'; for part in walk fish signs 01,02,03,04,05,06 07,08,09,10,11,12,13; do Tools/check_tarn.sh $part; done
echo '### shallows'; Tools/check_shallows.sh shallows holding
echo '### spring'; Tools/check_spring.sh springbath springsaved spring -only 31,50,51
echo '### map and stone'; Tools/check_polish.sh merged-$(date +%m%d-%H%M) stone stone2 map map2 stoneeat
echo '### END'
