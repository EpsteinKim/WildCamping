#!/bin/zsh
# Whether what the game teaches can be done with the keys: a made-up keyboard and mouse does every step, hidden. Plays: ledger, ledger-pad (the same with a pad), lure, fly, net, net-pad, first, first-pad (the first ten minutes, every word with its time), chum, chum-pad (a handful of bait thrown from the pouch where one looks, and the float cast onto it), tarn (a journey taken up at a rainy dawn by the tarn: the water's colour as the dark lifts), first-30 and first-120 (first at that many frames a second), hatch, spate, shallow (words at the lake), mend (a fly line laid over), unplug (the pad gone while playing with it), aboard (a night in the bag with the rod laid, then the boat, its oars and the pouch), saving (three launches), old-save (a journey of 297302d goes on); without names, all.
# APP=<full path of a built game> plays that one. Reports <play>.txt and pictures: a new folder Logs/input/play-NN each time.
cd "${0:a:h}/.."
APP=${APP:-$PWD/Builds/WildCamping.app}
n=1; while [[ -e Logs/input/play-${(l:2::0:)n} ]]; do (( n++ )); done
D=$PWD/Logs/input/play-${(l:2::0:)n}; source Tools/outside.sh
plays=(${@:-ledger ledger-pad lure fly net net-pad saving old-save first first-pad chum chum-pad tarn first-30 first-120 hatch spate shallow mend grease grease-pad unplug aboard})
for play in ${(z)${plays[*]}/saving/tying threading kept}; do
  echo "=== $play"
  while cmp -s /tmp/wildcamping-unity-1/pid /tmp/wildcamping-unity-2/pid; do sleep 2; done
  [[ $play == old-save ]] && mkdir -p $D/save-old-save && cp Tools/old-save/save.json $D/save-old-save/
  open -g -j -n -a "$APP" --args -ApplePersistenceIgnoreState YES -inputcheck $D $play -logFile $D/$play.log -screen-fullscreen 0 -screen-width 1280 -screen-height 720
  for i in {1..255}; do sleep 1; (( i > 20 )) && ! pgrep -f "inputcheck $D $play" >/dev/null && break; done # it saves as it quits, and the next launch may read that
  pkill -f "inputcheck $D $play" && echo "WRONG it had to be ended"
  cat $D/$play.txt 2>/dev/null || grep -A6 Exception $D/$play.log | head -20
  [[ $play == old-save ]] && { python3 Tools/old-save/compare.py $D/save-old-save/save.json || echo "WRONG the saves could not be compared"; grep -n -A4 'Exception' $D/$play.log | head -20 | sed 's/^/WRONG /'; }
  grep -q '  done$' $D/$play.txt 2>/dev/null || echo "WRONG $play did not reach its end"
done
echo "PICTURES $D"
