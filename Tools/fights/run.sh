#!/bin/zsh
# Compiles FishingSim and FishingLine without Unity and fights some hundred fish in half a minute, or with "tests" runs FishingTests (TheFloatPathIsUnchanged fails here: other rounding than Unity's).
cd "${0:a:h}/../.."; U=/Applications/Unity/Hub/Editor/6000.6.11f1/Unity.app/Contents/Resources/Scripting/DotNetSdk; O=Logs/fights; mkdir -p $O
N=(Library/PackageCache/com.unity.ext.nunit*/net472/unity-custom/nunit.framework.dll); cp $N $O/; N=$N[1]
shared=($U/shared/Microsoft.NETCore.App/*(N)); refs=(); for d in $shared[-1]/*.dll; do [[ $d == */(System*|mscorlib|netstandard).dll ]] && refs+=(-r:$d); done
sed s/TestContext.WriteLine/Console.WriteLine/ Assets/Tests/FishingTests.cs > $O/FishingTests.cs
$U/dotnet $U/sdk/*/Roslyn/bincore/csc.dll -nologo -nowarn:0660,0661,CS8632 -langversion:latest -optimize+ -out:$O/fights.dll $refs -r:$N Tools/fights/*.cs $O/FishingTests.cs ${SIM:-Assets/Scripts/Fishing/FishingSim.cs} Assets/Scripts/Fishing/{FishingLine,NetReach}.cs Assets/Scripts/Guide/Goals/Bout.cs || exit 1
print -r -- '{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"'${shared[-1]:t}'"}}}' > $O/fights.runtimeconfig.json
DOTNET_CLI_TELEMETRY_OPTOUT=1 $U/dotnet $O/fights.dll "$@"
