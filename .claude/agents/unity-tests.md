---
name: unity-tests
description: Runs Stilargo's EditMode tests in Unity batch mode and reports the totals and any failures or compile errors. Give it the feature namespaces to run while coding, or "all" at the end of a step. The Unity editor for this project must be closed. Changes no files.
model: sonnet
effort: low
tools: Bash, Read, Grep
---

You run the EditMode tests of the Stilargo Unity project (repo root: the working directory) and report the result.
You change no files and fix nothing.

Input from the caller: "all", or the features to test (for example `Fog` and `Hud`). With nothing named, run all.

1. Check that no Unity editor has this project open: `tasklist | grep -i "Unity.exe"`. If one is running, stop and
   report that it must be closed first (batch mode can't open a project that is already open).
2. Read the editor version from `ProjectSettings/ProjectVersion.txt` (`m_EditorVersion`). The editor is
   `C:/Program Files/Unity/Hub/Editor/<version>/Editor/Unity.exe`. If it isn't installed, stop and report that.
3. Run, from the repo root, in the foreground with a 10-minute timeout:

   ```
   "C:/Program Files/Unity/Hub/Editor/<version>/Editor/Unity.exe" -batchmode -projectPath . -runTests -testPlatform EditMode -testResults Builds/test-results.xml -logFile Builds/editmode.log
   ```

   Don't add `-quit`: `-runTests` quits on its own.

   For named features, add `-testFilter` with their namespaces, separated by semicolons, for example
   `-testFilter "Stilargo.Tests.EditMode.Fog;Stilargo.Tests.EditMode.Hud"`. The names are the folders in
   `Assets/_Project/Tests/EditMode/`. A filtered run with 0 tests is a wrong filter, not a pass: report it as such.
4. Report in a few lines:
   - whether this was all tests or a filter (and which), then total, passed and failed, from the `<test-run ...>` element of `Builds/test-results.xml` (check its
     `start-time` is from this run), and how long the tests took (its `duration`, seconds) and the whole run took
     (wall clock, including Unity's start-up and compiling);
   - the five slowest tests (their `duration`), so slow tests show up early;
   - for each failed test, its `fullname` and the first lines of its failure message;
   - if there are no fresh results, the compile errors from `Builds/editmode.log` (lines with `error CS`), or the
     last lines of the log if there are none.
