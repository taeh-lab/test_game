param([switch]$LogicOnly,[switch]$NoPurchase,[string]$UnityManaged='C:/Program Files/Unity/Hub/Editor/6000.6.12f1/Editor/Data/Managed/UnityEngine',[string]$UnityAssemblies='Library/ScriptAssemblies')
$ErrorActionPreference='Stop'
$work=Join-Path ([IO.Path]::GetTempPath()) ("StarterBuild-"+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $work | Out-Null
$dotnet=Split-Path (Get-Command dotnet).Source
$sdk=dotnet --version
$csc="$dotnet/sdk/$sdk/Roslyn/bincore/csc.dll"
$std="$dotnet/packs/NETStandard.Library.Ref/2.1.0/ref/netstandard2.1/netstandard.dll"
if(!$LogicOnly){$engine=Get-ChildItem $UnityManaged -Filter UnityEngine*.dll | ForEach-Object {"-reference:$($_.FullName)"}}
$defs=@{}; $done=@{}
foreach($f in (Get-ChildItem Assets -Filter 'StarterKit.*.asmdef' -File -Recurse)){
  $a=Get-Content $f.FullName -Raw | ConvertFrom-Json
  if($NoPurchase -and $a.name -match 'Purchas'){continue}
  if($LogicOnly -and !$a.noEngineReferences){continue}
  $defs[$a.name]=@{spec=$a;src=@(Get-ChildItem $f.DirectoryName -Filter '*.cs' -File | ForEach-Object FullName)}
}
function Compile-StarterAssembly($n){
 if($done[$n]){return}
 if(!$defs.ContainsKey($n)){throw "Missing $n"}
 $spec=$defs[$n].spec
 $refs=@()
 foreach($r in $spec.references){
   if($r.StartsWith("StarterKit.")){Compile-StarterAssembly $r; $refs+="-reference:$work/$r.dll"}
   else{$refs+="-reference:$UnityAssemblies/$r.dll"}
 }
 if(!$spec.noEngineReferences){$refs+=$engine}
 $framework=@("-reference:$std")
 if($spec.optionalUnityReferences -contains 'TestAssemblies'){
   $api="$UnityManaged/../../UnityReferenceAssemblies/unity-4.8-api"
   $framework=@("mscorlib","System","System.Core","Facades/netstandard","Facades/System.Runtime") | ForEach-Object {"-reference:$api/$_.dll"}
   $refs+=Get-ChildItem $UnityManaged -Filter UnityEditor*.dll | ForEach-Object {"-reference:$($_.FullName)"}
   $nunit=Get-ChildItem (Join-Path (Split-Path $UnityAssemblies) 'PackageCache') -Recurse -Filter nunit.framework.dll | Select-Object -First 1
   $refs+="-reference:$($nunit.FullName)"
 }
 $sources=$defs[$n].src
 dotnet $csc -nologo -noconfig -nostdlib -langversion:9 -target:library @framework @refs "-out:$work/$n.dll" @sources
 if($LASTEXITCODE){throw $n}
 $done[$n]=$true
}
foreach($name in ($defs.Keys | Sort-Object)){Compile-StarterAssembly $name}
"Compiled $($done.Count) assemblies"
$refs=Get-ChildItem $work -Filter 'StarterKit.*.dll' | ForEach-Object {"-reference:$($_.FullName)"}
$runner=@'
using System;
using System.IO;
using StarterKit.Features;
class TestRunner {
 static void Main(){
 var dir="Assets/Samples/Resources/Starter/";
 Console.WriteLine("Starter checks "+StarterKit.Sample.StarterChecks.Run(File.ReadAllText(dir+"items.csv"),File.ReadAllText(dir+"labels.csv")));
 Console.WriteLine("Common "+StarterKit.Features.CommonTools.Checks.CommonChecks.Run());
 Console.WriteLine("Effects "+StarterKit.Features.Effects.Checks.EffectChecks.Run());
 Console.WriteLine("Saving "+StarterKit.Features.Saving.Checks.SaveChecks.Run());
 //PURCHASE
 }
}
'@
if(!$NoPurchase){$runner=$runner.Replace('//PURCHASE','Console.WriteLine("Purchasing "+StarterKit.Features.Purchasing.Checks.PurchaseChecks.Run());')}
$runner | Set-Content "$work/Runner.cs" -Encoding ASCII
dotnet $csc -nologo -noconfig -nostdlib -langversion:9 "-reference:$std" @refs "-out:$work/Runner.dll" "$work/Runner.cs"
if($LASTEXITCODE){throw 'runner'}
$major=$sdk.Split('.')[0]
@{runtimeOptions=@{tfm="net$major.0";framework=@{name="Microsoft.NETCore.App";version="$major.0.0"}}} | ConvertTo-Json -Depth 4 | Set-Content "$work/Runner.runtimeconfig.json" -Encoding ASCII
dotnet "$work/Runner.dll"
if($LASTEXITCODE){throw 'checks'}
