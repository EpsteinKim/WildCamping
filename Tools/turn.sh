# Sourced by unity.sh and bench.sh. Turns go first come, first served: `queue` returns when nobody who came earlier still waits, `served` lets the next one through. TURN_AHEAD=<seconds> counts as having come that much earlier: unity.sh gives it to quick work, or pictures of 20 s wait a quarter of an hour behind builds of the world (2026-12-23). UNITY_FIRST=1 goes before all who wait: only for the main session's merged build.
zmodload zsh/datetime
queue() {
  mkdir -p /tmp/wildcamping-queue
  local at; printf -v at %.6f $(( EPOCHREALTIME - ${TURN_AHEAD:-0} ))
  ticket=/tmp/wildcamping-queue/${UNITY_FIRST:+0}$at-$$; : > $ticket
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
