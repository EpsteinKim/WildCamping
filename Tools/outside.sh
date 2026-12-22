# Sourced by the check scripts once D (this run's folder under Logs) is named: makes the real folder outside ~/Desktop, leaves a link to it in Logs, and points D at the real one.
# macOS asks "WildCamping would like to access files in your Desktop folder" when a built game opens a file there that it did not make itself, and asks anew for every build:
# the game then stands still in open() until the user answers (old-save, 2026-12-22). Nothing the game reads or writes may lie on the Desktop.
zmodload zsh/datetime
real=$HOME/Library/Caches/WildCampingRuns/${PWD:t}/${D#$PWD/Logs/}-$EPOCHSECONDS
mkdir -p $real ${D:h}
[[ -L $D || ! -e $D ]] && ln -sfn $real $D
D=$real
