#!/bin/zsh
# Tools/unity.sh <Class.Method> <success text>: runs an editor method hidden in this checkout. At most two at a time across all worktrees.
cd "${0:a:h}/.."; mkdir -p Logs
main=$(git worktree list --porcelain | head -1 | cut -d' ' -f2-)
# A fresh worktree clones the imported library instead of importing for minutes.
[[ -d Library || $main == $PWD ]] || cp -Rc "$main/Library" Library
while :; do
  for n in 1 2; do
    lock=/tmp/wildcamping-unity-$n
    if mkdir $lock 2>/dev/null; then echo $$ > $lock/pid; break 2; fi
    kill -0 "$(cat $lock/pid 2>/dev/null || echo 0)" 2>/dev/null || { sleep 1; kill -0 "$(cat $lock/pid 2>/dev/null || echo 99999999)" 2>/dev/null || rm -rf $lock; }
  done
  sleep 3
done
trap "rm -rf $lock" EXIT INT TERM
log=$PWD/Logs/$1.log; rm -f $log
open -g -j -n -W -a /Applications/Unity/Hub/Editor/6000.6.11f1/Unity.app --args -batchmode -quit -projectPath "$PWD" -executeMethod $1 -logFile $log
grep -E "error CS|Exception:|$2" $log | sort -u | head -30
grep -q "$2" $log
