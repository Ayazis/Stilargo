#!/usr/bin/env bash
# One round of look-contest shots in Unity. Usage: take_round.sh <round name> [views, comma-separated]
repo="$(cygpath -m "$(dirname "$0")/../..")"
version=$(sed -n 's/^m_EditorVersion: //p' "$repo/ProjectSettings/ProjectVersion.txt")
out="Builds/LookContest/$1"
log="$repo/Builds/LookContest/$1.log"
"/c/Program Files/Unity/Hub/Editor/$version/Editor/Unity.exe" -batchmode -quit -projectPath "$repo" \
  -executeMethod Stilargo.Editor.LookContest.ContestShots.Take -contestOut "$out" ${2:+-contestViews "$2"} -logFile "$log"
code=$?
echo "exit $code"
grep -aE 'error CS|\[LookContest\]|Shader error|Exception' "$log" | sort -u | head -${LINES_SHOWN:-25}
exit $code
