#!/bin/zsh
# Keeps the windows of test runs out of sight, for every checkout at once: a built game shows itself as it starts, even after `open -g -j`.
# Only games started by a check or the bench (they carry -ApplePersistenceIgnoreState); one the user started is left alone. Leave it running in the background.
while :; do
  for p in $(pgrep -f 'Contents/MacOS/.* -ApplePersistenceIgnoreState YES'); do
    osascript -e "tell application \"System Events\" to repeat with p in (every process whose unix id is $p and visible is true)
set visible of p to false
log \"hid $p\"
end repeat" 2>&1
  done
  sleep 0.3
done
