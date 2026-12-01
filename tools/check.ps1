# Compiles the game scripts against Unity's DLLs without opening Unity (works while the editor is open).
$e = "C:\Program Files\Unity\Hub\Editor\6000.6.5f1\Editor\Data"
$proj = Join-Path $PSScriptRoot "..\TheChain\Assets\Scripts"
$out = Join-Path $env:TEMP "thechain_check"
New-Item -ItemType Directory -Force $out | Out-Null
$refs = @("$e\NetStandard\ref\2.1.0\netstandard.dll", "$e\Managed\UnityEditor.dll") + (Get-ChildItem "$e\Managed\UnityEngine" -Filter *.dll | % FullName)
$args = @("$e\DotNetSdk\sdk\8.0.318\Roslyn\bincore\csc.dll", "-nologo", "-noconfig", "-nostdlib", "-target:library", "-langversion:9", "-nowarn:1701,1702", "-out:$out\check.dll")
$args += $refs | % { "-r:$_" }
$args += Get-ChildItem $proj -Recurse -Filter *.cs | % FullName
& "$e\NetCoreRuntime\dotnet.exe" @args
if ($LASTEXITCODE -eq 0) { "COMPILE OK" } else { "COMPILE FAILED" }
