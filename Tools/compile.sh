#!/bin/zsh
# Compiles the project's scripts with Unity's own compiler and settings in seconds, without a Unity turn. Needs one Unity run in this checkout before it. Writes only to Logs/compile.
cd "${0:a:h}/.."; mkdir -p Logs/compile
sdk=(/Applications/Unity/Hub/Editor/*/Unity.app/Contents/Resources/Scripting/DotNetSdk(N)); sdk=$sdk[-1]
dag=Library/Bee/artifacts/200b0aE.dag bad=0
for name in WildCamping.{Weather,Save,Hull,Cooking,Chart,Fishing,Tests} Assembly-CSharp Assembly-CSharp-Editor; do
  [[ -f $dag/$name.rsp ]] || continue
  # Outputs and the project's own assemblies move to Logs/compile; the sources are listed anew, for the files that Unity has not seen yet.
  if [[ $name == WildCamping.* ]]; then
    dir=$(dirname "$(find Assets -name "$name.asmdef")"); files=$(find $dir -name '*.cs')
  elif [[ $name == Assembly-CSharp ]]; then
    files=$(find Assets/Scripts -name '*.cs' | while read f; do d=${f:h}; while [[ $d != Assets && -z $(print $d/*.asmdef(N)) ]]; do d=${d:h}; done; [[ $d == Assets ]] && echo $f; done)
  else files=$(find Assets/Editor -name '*.cs'); fi
  { grep -v '^"\?Assets/.*\.cs"\?$' $dag/$name.rsp | sed -E "s#$dag/(WildCamping|Assembly-CSharp)#Logs/compile/\1#g"; print -r -- $files | sed 's/.*/"&"/'; } > Logs/compile/$name.rsp
  cp $dag/$name.UnityAdditionalFile.txt Logs/compile/
  $sdk/dotnet $sdk/sdk/*/Roslyn/bincore/csc.dll /noconfig /nostdlib @Logs/compile/$name.rsp 2>&1 | sort -u | grep "error CS" && bad=1
done
(( bad )) && { echo "DOES NOT COMPILE"; exit 1; }; echo COMPILES
