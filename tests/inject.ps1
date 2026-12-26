param($Dll,$Diag,$Out); $ErrorActionPreference='Stop'
[void][Reflection.Assembly]::LoadFrom($(if($env:CECIL){$env:CECIL}else{"${env:ProgramFiles(x86)}\Unity\Editor\Data\Managed\Mono.Cecil.dll"}))
$m=[Mono.Cecil.ModuleDefinition]::ReadModule($Dll); $d=[Mono.Cecil.ModuleDefinition]::ReadModule($Diag)
$k=($d.Types | Where-Object Name -eq 'PortDiag').Methods | Where-Object Name -eq 'Tick'
$r=$m.Import([Mono.Cecil.MethodReference]$k)
$u=($m.Types | Where-Object Name -eq 'GameInputTouch').Methods | Where-Object Name -eq 'Update'
$p=$u.Body.GetILProcessor(); $f=$u.Body.Instructions[0]
$p.InsertBefore($f,$p.Create([Mono.Cecil.Cil.OpCodes]::Ldarg_0)); $p.InsertBefore($f,$p.Create([Mono.Cecil.Cil.OpCodes]::Call,[Mono.Cecil.MethodReference]$r))
$k=($d.Types | Where-Object Name -eq 'PortDiag').Methods | Where-Object Name -eq 'Menu'; $r=$m.Import([Mono.Cecil.MethodReference]$k); $u=($m.Types | Where-Object Name -eq 'GuiMgr').Methods | Where-Object Name -eq 'Update'; $p=$u.Body.GetILProcessor(); $p.InsertBefore($u.Body.Instructions[0],$p.Create([Mono.Cecil.Cil.OpCodes]::Call,[Mono.Cecil.MethodReference]$r))
$m.Write($Out); 'injected'
