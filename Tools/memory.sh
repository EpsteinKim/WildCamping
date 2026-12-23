#!/bin/zsh
# Keeps the Mac from running out of memory: stops this project's newest background Blender when little is left, when there are more than three, or when one alone passes 9 GB.
# The main session leaves it running, like hide.sh. The user's own Blender (no -b) and other projects are never touched. Tools/memory.sh once: one look, for trying it out.
LOW=${LOW:-15} MOST=${MOST:-3} LARGE=${LARGE:-9}
while :; do
  mine=()
  for p in $(pgrep -f 'MacOS/Blender .*(-b|--background) ' | sort -n); do
    [[ "$(ps -o args= -p $p) $(lsof -a -p $p -d cwd -Fn 2>/dev/null)" == *(WildCamping|/claude-501/)* ]] && mine+=$p
  done
  free=$(sysctl -n kern.memorystatus_level); why=; stop=
  for p in $mine; do gb=$(( $(ps -o rss= -p $p || echo 0) / 1048576 )); (( gb >= LARGE )) && { stop=$p; why="alone $gb GB"; }; done
  (( $#mine > MOST )) && { stop=$mine[-1]; why="$#mine Blenders at once, use Tools/blender.sh"; }
  (( free < LOW && $#mine )) && { stop=$mine[-1]; why="$free % memory free"; }
  if [[ -n $stop ]]; then echo "$(date +%m-%d\ %H:%M:%S) stopped Blender $stop: $why: $(ps -o args= -p $stop | cut -c1-200)" | tee -a /tmp/wildcamping-memory.log; kill $stop; fi
  [[ $1 == once ]] && break
  sleep 2
done
