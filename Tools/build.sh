#!/bin/bash
# Run from Git Bash on the PC with the Unity editor closed.
#   build.sh setup     create settings, config assets and the scene
#   build.sh edit      engine tests inside Unity
#   build.sh play      play the real scene, pictures go to Captures
#   build.sh windows   build Builds/Windows/PIVOT.exe
#   build.sh web       build Builds/Web for phone browsers, then: node Tools/serve-web.js <this PC's address> 8090
cd "$(dirname "$0")/.."; P="$(pwd -W)"; mkdir -p Logs
V=$(sed -n 's/^m_EditorVersion: //p' ProjectSettings/ProjectVersion.txt | tr -d '\r'); U="/c/Program Files/Unity/Hub/Editor/$V/Editor/Unity.exe"
case "$1" in
 setup) A="-quit -executeMethod Pivot.EditorTools.ProjectBuilder.BuildAll";;
 windows) A="-quit -executeMethod Pivot.EditorTools.ProjectBuilder.BuildWindows";;
 web) A="-quit -executeMethod Pivot.EditorTools.ProjectBuilder.BuildWeb";;
 edit) A="-runTests -testPlatform EditMode -testResults $P/Logs/edit.xml";;
 play) A="-runTests -testPlatform PlayMode -testResults $P/Logs/play.xml";;
 *) sed -n 2,7p "$0"; exit 1;;
esac
"$U" -batchmode -projectPath "$P" $A -logFile "Logs/$1.log"; R=$?
grep -E "error CS|Exception:|Build failed" "Logs/$1.log" | sort -u | head -20
[ -f "Logs/$1.xml" ] && grep -oE '<test-run [^>]*' "Logs/$1.xml" | grep -oE '(total|passed|failed)="[0-9]+"' | tr '\n' ' '
echo "$1 exit $R"; exit $R
