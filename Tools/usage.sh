#!/bin/zsh
# Weekly Claude usage, as last written by ~/.claude/statusline.mjs. Exit 0: go on, 1: wrap up (WRAP %), 2: stop (STOP %), 3: unknown. Limits set by the user for the week ending 2027-01-04.
# Tools/usage.sh           prints it once
# Tools/usage.sh -wait 82  returns when it reaches 82 %, at the weekly reset, or when no new value came for an hour
# Urgent words from the main session to agents in the middle of a long turn, who do not see SendMessage until it ends.
[[ $1 != -wait && -s /Users/epstein/Desktop/Games/WildCamping/Logs/notices.md ]] && cat /Users/epstein/Desktop/Games/WildCamping/Logs/notices.md
exec python3 - "$@" <<'P'
import json, os, sys, time
WRAP, STOP = 87, 90  # user, 2026-12-28: spread the week until 01-04 13:00; the last 10 % are kept for the user's feedback and other sessions
path = os.path.expanduser('~/.claude/statusline-ratelimits.json')
def read():
    try:
        week = json.load(open(path))['seven_day']
        age = (time.time() - os.path.getmtime(path)) / 60
        return float(week['used_percentage']), age, week['resets_at']
    except (OSError, ValueError, KeyError, TypeError): return None
def show(why=''):
    now = read()
    if not now: print('usage unknown', why); sys.exit(3)
    used, age, reset = now
    print(f"week {used:g} %, {age:.0f} min old, resets {time.strftime('%m-%d %H:%M', time.localtime(reset))} {why}")
    sys.exit(3 if age > 60 else 2 if used >= STOP else 1 if used >= WRAP else 0)
if sys.argv[1:2] != ['-wait']: show()
limit, missed = float(sys.argv[2]), 0
end = (read() or (0, 0, time.time() + 7 * 86400))[2]
while True:
    now = read()
    missed = 0 if now else missed + 1
    if now and now[0] >= limit: show('LIMIT REACHED')
    if time.time() >= end: show('WEEK RESET')
    if missed > 5 or now and now[1] > 60: show('NO NEW VALUE')
    time.sleep(30)
P
