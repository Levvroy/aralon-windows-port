param([string]$In,[string]$Out)
$ErrorActionPreference='Stop'
$In,$Out=$In,$Out | % { [IO.Path]::GetFullPath((Join-Path $PWD $_)) }
[void][Reflection.Assembly]::LoadFrom($(if($env:CECIL){$env:CECIL}else{"${env:ProgramFiles(x86)}\Unity\Editor\Data\Managed\Mono.Cecil.dll"}))
$n='AndroidJavaClass','AndroidJavaObject','iPhoneGeneration','iPhoneKeyboard','iPhoneKeyboardType','iPhoneScreenOrientation','iPhoneSettings'
$m=[Mono.Cecil.ModuleDefinition]::ReadModule($In)
$r=New-Object Mono.Cecil.AssemblyNameReference 'PortShim',([Version]'1.0.0.0'); $m.AssemblyReferences.Add($r)
$f=[Mono.Cecil.TypeReference].GetField('scope','NonPublic,Instance')
if($null -eq $f){ throw 'field scope tidak ada' }
$c=0
foreach($t in $m.GetTypeReferences()){ if($t.Namespace -eq 'UnityEngine' -and $n -contains $t.Name){
  $f.SetValue($t.PSObject.BaseObject,$r.PSObject.BaseObject); if($t.Scope.Name -ne 'PortShim'){ throw "gagal $($t.FullName)" }; $c++; "retarget $($t.FullName)" } }
if($c -ne $n.Count){ throw "hanya $c dari $($n.Count) tipe" }
$m.Write($Out)
