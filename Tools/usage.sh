#!/bin/zsh
# Weekly Claude usage, as last written by ~/.claude/statusline.mjs. Exit 0: go on, 1: wrap up (67 %), 2: stop (70 %), 3: unknown.
# Tools/usage.sh           prints it once
# Tools/usage.sh -wait 67  returns when it reaches 67 %, at 06:00, or when no new value came for an hour
exec python3 - "$@" <<'P'
import json, os, sys, time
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
    sys.exit(3 if age > 60 else 2 if used >= 70 else 1 if used >= 67 else 0)
if sys.argv[1:2] != ['-wait']: show()
limit, missed = float(sys.argv[2]), 0
end = time.mktime(time.localtime()[:3] + (6, 0, 0, 0, 0, -1))
if end <= time.time(): end += 86400
while True:
    now = read()
    missed = 0 if now else missed + 1
    if now and now[0] >= limit: show('LIMIT REACHED')
    if time.time() >= end: show('06:00')
    if missed > 5 or now and now[1] > 60: show('NO NEW VALUE')
    time.sleep(30)
P
