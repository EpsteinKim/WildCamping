#!/bin/zsh
# Tools/blender.sh <blender's arguments>: Blender in the background, for every checkout at once two at a time and only while memory is free; four cores, low rank.
# On 2026-12-23 fourteen Blenders held 46 GB on a Mac with 24, and it went down with a kernel panic. Tools/memory.sh stops what goes round this.
zmodload zsh/datetime
began=0
while (( ! began )); do
  # kern.memorystatus_level: the share of memory that is free, as the system sees it. One Blender takes up to 7 GB, 30 %.
  if (( $(sysctl -n kern.memorystatus_level) >= ${BLENDER_FREE:-45} )); then
    for n in 1 2; do
      lock=/tmp/wildcamping-blender-$n
      if [[ -d $lock ]] && ! kill -0 "$(cat $lock/pid 2>/dev/null)" 2>/dev/null; then
        sleep 1; kill -0 "$(cat $lock/pid 2>/dev/null)" 2>/dev/null || mv $lock /tmp/wildcamping-blender-left-$EPOCHREALTIME 2>/dev/null # its run died
      fi
      if mkdir $lock 2>/dev/null; then echo $$ > $lock/pid; began=1; break; fi
    done
  fi
  (( began )) || sleep 2
done
trap 'kill $child 2>/dev/null; mv $lock /tmp/wildcamping-blender-done-$EPOCHREALTIME' EXIT
trap 'exit 143' INT TERM HUP
nice -n 10 blender -t 4 "$@" & child=$!
sleep 4 # the next one sees this one's memory before it starts
wait $child; code=$?
(( code == 137 || code == 143 )) && echo "STOPPED: see /tmp/wildcamping-memory.log. If memory ran out, make smaller pictures or fewer polygons per run."
exit $code
