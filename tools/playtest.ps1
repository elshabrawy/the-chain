# Runs the automated playthroughs side by side on the Windows build (The Chain > BuildWindows) and prints their results.
#   tools\playtest.ps1                         every test
#   tools\playtest.ps1 monster-1-3 attic-test  only these; monster-1-3 is the monsters of Chapter 1, floor 3
# Screenshots and logs go to -Out. Tests use save slots of their own, never the player's progress.
[CmdletBinding(PositionalBinding = $false)]
param([Parameter(Position = 0, ValueFromRemainingArguments)][string[]]$Tests, [string]$Out = (Join-Path $env:TEMP "thechain_playtest"), [int]$AtOnce = 4, [int]$TimeoutSec = 240)
$exe = Join-Path $PSScriptRoot "..\Builds\Windows\TheChain.exe"
if (-not $Tests) { $Tests = "monster-1-1", "monster-1-2", "monster-1-3", "monster-2-1", "monster-2-2", "monster-2-3", "portrait-test", "gun-test", "library-test", "tower-test", "sunken-test", "pillar-test", "attic-test", "hall-test", "symbol-test", "altar-test" }
$bad = 0
for ($i = 0; $i -lt $Tests.Count; $i += $AtOnce) {
    $run = foreach ($t in $Tests[$i..([Math]::Min($i + $AtOnce, $Tests.Count) - 1)]) {
        $dir = Join-Path $Out $t; New-Item -ItemType Directory -Force $dir | Out-Null
        $log = Join-Path $dir "log.txt"
        $a = "-screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile `"$log`" "
        if ($t -match '^monster-(\d)-(\d)$') { $a += "-monster-test `"$dir`" -chapter $($Matches[1]) -floor $($Matches[2])" } else { $a += "-$t `"$dir`"" }
        [pscustomobject]@{ Name = $t; Log = $log; Proc = Start-Process $exe $a -PassThru }
    }
    $end = (Get-Date).AddSeconds($TimeoutSec)
    foreach ($r in $run) {
        $left = [Math]::Max(1, [int]($end - (Get-Date)).TotalMilliseconds)
        $late = -not $r.Proc.WaitForExit($left)
        if ($late) { $r.Proc.Kill() }
        $lines = Get-Content $r.Log -Encoding UTF8
        $pass = @($lines -match '^\[TEST\] PASS').Count
        $fail = @($lines -match '^\[TEST\] (FAIL|no usable|tap with|cannot)|Exception')
        "{0,-14} {1} passed, {2} failed{3}" -f $r.Name, $pass, $fail.Count, $(if ($late) { "  TIMED OUT" } else { "" })
        $fail | ForEach-Object { "    $_" }
        if ($fail.Count -or $late -or -not $pass) { $bad++ }
    }
}
exit $bad
