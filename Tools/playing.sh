#!/bin/zsh
# Tools/playing.sh: succeeds while the user's own game is open. Looks at the programs running, not at command lines:
# `pgrep -f "Builds/Play/..."` also finds every shell whose command names that path, so agents waited for one another (2026-12-23).
ps -axo comm= | grep -q 'Builds/Play/WildCamping\.app/Contents/MacOS/'
