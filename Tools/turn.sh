# Sourced by unity.sh and bench.sh. Turns go first come, first served: `queue` returns when nobody who came earlier still waits, `served` lets the next one through.
zmodload zsh/datetime
queue() {
  mkdir -p /tmp/wildcamping-queue
  ticket=/tmp/wildcamping-queue/$EPOCHREALTIME-$$; : > $ticket
  local t
  while :; do
    for t in /tmp/wildcamping-queue/*(N); do
      [[ $t == $ticket ]] && return
      kill -0 ${t##*-} 2>/dev/null && break
      mv -f $t /tmp/wildcamping-served 2>/dev/null # left by a run that died
    done
    sleep 1
  done
}
served() { mv -f $ticket /tmp/wildcamping-served }
