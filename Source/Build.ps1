param([string]$Game='C:\SteamLibrary\steamapps\common\Nuclear Option',[switch]$Probe)
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
$m="$Game\NuclearOption_Data\Managed"
$core="$Game\BepInEx\core"
$csc=Get-ChildItem "$env:ProgramFiles\dotnet\sdk\*\Roslyn\bincore\csc.dll" |Sort-Object FullName -Descending|Select-Object -First 1
$refs=Get-ChildItem "$m\*.dll" |Where-Object Name -Match '^(mscorlib|netstandard|System|System.Core|Assembly-CSharp|UnityEngine(\..*)?|Unity.InputSystem|Unity.TextMeshPro|Mirage|UniTask|Unity.Collections|Unity.Mathematics)\.dll$' |ForEach-Object {"/r:$($_.FullName)"}
$buildArgs=@('/nologo','/nostdlib','/target:library','/optimize+',"/r:$core\BepInEx.dll","/r:$core\0Harmony.dll")+$refs
dotnet $csc.FullName @buildArgs /out:../Veil.dll Plugin.cs Effect.cs
if($LASTEXITCODE){throw 'Compilation failed'}
if($Probe){
 dotnet $csc.FullName @buildArgs /define:PROBE /out:VeilLab.dll Probe.cs
 if($LASTEXITCODE){throw 'Test harness compilation failed'}
}
} finally {Pop-Location}

