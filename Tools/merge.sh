#!/bin/zsh
# Tools/merge.sh <sha>: merges an agent's commit here, and pushes integrate only if the merge went through and compiles. Main session only.
cd "${0:a:h}/.."
[[ $(git branch --show-current) == integrate ]] || { echo "NOT ON integrate"; exit 1; }
git merge --no-edit $1 2>&1 | tail -3
git merge-base --is-ancestor $1 HEAD || { echo "NOT MERGED $1"; exit 1; }
python3 Tools/compile.py | tee /tmp/wildcamping-merge.txt | tail -5
grep -q '^COMPILES' /tmp/wildcamping-merge.txt || { echo "NOT PUSHED: does not compile"; exit 1; }
git push -q origin integrate && echo "PUSHED $(git log -1 --format=%h)"
