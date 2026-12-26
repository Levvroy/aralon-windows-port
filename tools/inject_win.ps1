param($Dll,$Win,$Out); $ErrorActionPreference='Stop'
$Dll,$Win,$Out=$Dll,$Win,$Out | % { [IO.Path]::GetFullPath((Join-Path $PWD $_)) }
[void][Reflection.Assembly]::LoadFrom($(if($env:CECIL){$env:CECIL}else{"${env:ProgramFiles(x86)}\Unity\Editor\Data\Managed\Mono.Cecil.dll"}))
$m=[Mono.Cecil.ModuleDefinition]::ReadModule($Dll); $d=[Mono.Cecil.ModuleDefinition]::ReadModule($Win); $O=[Mono.Cecil.Cil.OpCodes]
function Get-Hook($n){ $m.Import([Mono.Cecil.MethodReference](($d.Types|? Name -eq 'PortWin').Methods|? Name -eq $n)) }
function Get-Body($t,$n){ $x=@(($m.Types|? Name -eq $t).Methods|? Name -eq $n); if($x.Count -ne 1){throw "$t::$n = $($x.Count)"}; $x[0] }
function Add-Front($b,$list){ $p=$b.Body.GetILProcessor(); $f=$b.Body.Instructions[0]; foreach($i in $list){ $p.InsertBefore($f,$i) } }
$b=Get-Body GuiMgr Awake; $p=$b.Body.GetILProcessor(); Add-Front $b @($p.Create($O::Call,[Mono.Cecil.MethodReference](Get-Hook Early)))
$b=Get-Body GuiMgr Update; $p=$b.Body.GetILProcessor(); Add-Front $b @($p.Create($O::Call,[Mono.Cecil.MethodReference](Get-Hook Boot)))
foreach($q in @('GameInputTouch','Update'),@('InputHandler','onUpdate')){ $b=Get-Body $q[0] $q[1]; $p=$b.Body.GetILProcessor(); $f=$b.Body.Instructions[0]
 Add-Front $b @($p.Create($O::Call,[Mono.Cecil.MethodReference](Get-Hook Blocked)),$p.Create($O::Brfalse,[Mono.Cecil.Cil.Instruction]$f),$p.Create($O::Ret)) }
$b=Get-Body GameInputTouch doKeyInput; $p=$b.Body.GetILProcessor(); Add-Front $b @($p.Create($O::Ldarg_0),$p.Create($O::Call,[Mono.Cecil.MethodReference](Get-Hook Keys)),$p.Create($O::Ret))
$h=Get-Hook MenuKeyDown; $n=0
foreach($x in ($m.Types|? { $_.Name -in 'ActorPlayer','GUIMainMenu' } | % { $_.Methods })){ if($x.HasBody){ foreach($i in @($x.Body.Instructions)){ if($i.OpCode.Name -eq 'call' -and $i.Operand.Name -eq 'GetKeyDown' -and $i.Previous.Operand -eq 27){ $i.Operand=$h; $n++; "Esc di $($x.Name)" } } } }
if($n -ne 2){ throw "Escape: $n" }
# teks tutorial PC
$h=Get-Hook GetTip; $n=0; foreach($t in $m.Types){ foreach($x in $t.Methods){ if($x.HasBody){ foreach($i in $x.Body.Instructions){ if($i.Operand -is [Mono.Cecil.MethodReference] -and $i.Operand.Name -eq 'getTip'){ $i.OpCode=$O::Call; $i.Operand=$h; $n++ } } } } }; "getTip $n"; if($n -lt 4){ throw 'getTip' }
# tombol "More Games" di menu utama menjadi kredit port (PortInfo.cs)
$pi=$d.Types|? Name -eq 'PortInfo'; function Get-Info($n){ $v=($pi.Fields|? Name -eq $n).Constant; if(-not $v){ throw "PortInfo $n" }; $v }
$n=0; foreach($x in ($m.Types|? Name -eq 'MainMenuHandler').Methods){ if($x.HasBody){ foreach($i in $x.Body.Instructions){ if($i.OpCode.Name -eq 'ldstr'){ if($i.Operand -ceq 'More Games'){ $i.Operand=Get-Info Button; $n++ } elseif($i.Operand -ceq 'http://crescentmoongames.com/wordpress/other-games'){ $i.Operand=Get-Info Url; $n++ } } } } }; "tombol kredit $n"; if($n -ne 2){ throw 'tombol kredit' }
# teksnya lebih panjang: pakai bingkai tombol besar milik game (sama dengan New Game), dilebarkan 1,12x, bukan bingkai sedang yang dibesarkan 1,4x
$b=Get-Body MainMenuHandler .ctor; $i=@($b.Body.Instructions|? { $_.Operand -ceq (Get-Info Button) })[0]
$q=$i; while($q.Operand.Name -ne 'BUTTON_MEDIUM'){ $q=$q.Previous }; $q.Operand=(($m.Types|? Name -eq 'GuiMgr').Fields|? Name -eq 'BUTTON_LARGE')
foreach($v in 1.12,1.0){ while(-not ($i.OpCode.Name -eq 'ldc.r4' -and [Math]::Abs($i.Operand-1.4) -lt 0.001)){ $i=$i.Next }; $i.Operand=[single]$v }
# telemetri asli (toko Karma mengirim ID barang ke gamemetrics.appspot.com lewat HTTP) dimatikan; pembelian dan save tidak berubah
$b=@((($m.Types|? Name -eq 'StateMgr').NestedTypes|? Name -like '*CoLogEvent*').Methods|? Name -eq 'MoveNext'); if($b.Count -ne 1){ throw 'CoLogEvent' }; $b=$b[0]; $p=$b.Body.GetILProcessor(); Add-Front $b @($p.Create($O::Ldc_I4_0),$p.Create($O::Ret)); 'telemetri mati'
# input nama + kata 'Tap'
$b=Get-Body InputHandler showKeyboard; $p=$b.Body.GetILProcessor(); Add-Front $b @($p.Create($O::Ldarg_1),$p.Create($O::Ldarg_2),$p.Create($O::Call,[Mono.Cecil.MethodReference](Get-Hook AskText)),$p.Create($O::Ret))
$n=0; foreach($t in $m.Types){ foreach($x in $t.Methods){ if($x.HasBody){ foreach($i in $x.Body.Instructions){ if($i.OpCode.Name -eq 'ldstr'){ if($i.Operand -ceq 'Tap To Continue'){ $i.Operand='Click To Continue'; $n++ } elseif($i.Operand.StartsWith('Tap the attribute')){ $i.Operand=$i.Operand.Replace('Tap the','Click the').Replace('then tap','then click'); $n++ } } } } } }; "teks $n"; if($n -ne 3){ throw 'teks' }
# save aman: isi saveMemoryStream diganti, pemulihan dijalankan sebelum save dibaca
$sv=$d.Types|? Name -eq 'PortSave'; $w=$m.Import([Mono.Cecil.MethodReference]($sv.Methods|? Name -eq 'Write')); $rc=$m.Import([Mono.Cecil.MethodReference]($sv.Methods|? Name -eq 'Recover'))
$b=Get-Body FileMgr saveMemoryStream; $p=$b.Body.GetILProcessor(); Add-Front $b @($p.Create($O::Ldarg_1),$p.Create($O::Ldarg_2),$p.Create($O::Call,[Mono.Cecil.MethodReference]$w),$p.Create($O::Ret))
foreach($n in 'getLoadGameStream','getMostRecentGameIndex'){ $b=Get-Body FileMgr $n; $p=$b.Body.GetILProcessor(); Add-Front $b @($p.Create($O::Call,[Mono.Cecil.MethodReference]$rc)) }
# loot, bahasa: PortLoot dan PortLang
function Get-Port($t,$n){ $m.Import([Mono.Cecil.MethodReference](($d.Types|? Name -eq $t).Methods|? Name -eq $n)) }
function Add-Ret($b,$count,$list){ $r=@($b.Body.Instructions|? { $_.OpCode.Name -eq 'ret' }); if($r.Count -ne $count){ throw "$($b.Name): ret=$($r.Count)" }; foreach($q in $r){ foreach($i in $b.Body.Instructions){ if($i.Operand -eq $q){ throw "$($b.Name): cabang ke ret" } }; $p=$b.Body.GetILProcessor(); foreach($i in $list){ $p.InsertBefore($q,$i) } } }
foreach($q in @('getItem','GetItem'),@('getEffect','GetEffect')){ $b=Get-Body GameDataLoader $q[0]; $p=$b.Body.GetILProcessor(); $f=$b.Body.Instructions[0]
 Add-Front $b @($p.Create($O::Ldarg_1),$p.Create($O::Call,[Mono.Cecil.MethodReference](Get-Port PortLoot IsVirtual)),$p.Create($O::Brfalse,[Mono.Cecil.Cil.Instruction]$f),$p.Create($O::Ldarg_0),$p.Create($O::Ldarg_1),$p.Create($O::Call,[Mono.Cecil.MethodReference](Get-Port PortLoot $q[1])),$p.Create($O::Ret)) }
$b=Get-Body Loot generateLootItems; $p=$b.Body.GetILProcessor(); Add-Ret $b 1 @($p.Create($O::Call,[Mono.Cecil.MethodReference](Get-Port PortLoot Roll)))
$b=Get-Body ActorNPC spawnLootContents; $p=$b.Body.GetILProcessor(); Add-Front $b @($p.Create($O::Ldarg_0),$p.Create($O::Call,[Mono.Cecil.MethodReference](Get-Port PortLoot Begin)))
$b=Get-Body ActorNPC getMaxHealth; $p=$b.Body.GetILProcessor(); Add-Ret $b 1 @($p.Create($O::Ldarg_0),$p.Create($O::Call,[Mono.Cecil.MethodReference](Get-Port PortLoot Boost)))
$b=Get-Body StateMgr onNpcDeath; $p=$b.Body.GetILProcessor(); Add-Front $b @($p.Create($O::Ldarg_1),$p.Create($O::Call,[Mono.Cecil.MethodReference](Get-Port PortLoot OnDeath)))
$b=Get-Body GuiOverlayGameHandler onLoot; $p=$b.Body.GetILProcessor(); $f=$b.Body.Instructions[0]
Add-Front $b @($p.Create($O::Ldarg_0),$p.Create($O::Ldarg_1),$p.Create($O::Ldarg_2),$p.Create($O::Call,[Mono.Cecil.MethodReference](Get-Port PortLoot TryQuick)),$p.Create($O::Brfalse,[Mono.Cecil.Cil.Instruction]$f),$p.Create($O::Ret))
$b=@(($m.Types|? Name -eq 'GameDataLoader').Methods|? { $_.Name -eq 'readGameData' -and $_.Parameters[0].ParameterType.Name -eq 'MemoryStream' })[0]; $p=$b.Body.GetILProcessor()
$rr=@($b.Body.Instructions|? { $_.OpCode.Name -eq 'ret' }); if($rr.Count -ne 1){ throw 'readGameData ret' }; $q=$rr[0]; $q.OpCode=$O::Ldarg_0; $p.InsertAfter($q,$p.Create($O::Ret)); $p.InsertAfter($q,$p.Create($O::Call,[Mono.Cecil.MethodReference](Get-Port PortLang Apply)))
$h=Get-Port PortLang SetText; $n=0; foreach($t in $m.Types){ foreach($x in $t.Methods){ if($x.HasBody){ foreach($i in $x.Body.Instructions){ if($i.Operand -is [Mono.Cecil.MethodReference] -and $i.Operand.Name -eq 'set_text' -and $i.Operand.DeclaringType.Name -eq 'GUIText'){ $i.OpCode=$O::Call; $i.Operand=$h; $n++ } } } } }
"set_text $n"; if($n -lt 20){ throw 'set_text' }
# bahasa: kalimat utuh sebelum dipotong, benda yang dikenali dari namanya, gambar yang memuat tulisan
$b=Get-Body GameDataLoader splitText; $p=$b.Body.GetILProcessor(); Add-Front $b @($p.Create($O::Ldarg_1),$p.Create($O::Call,[Mono.Cecil.MethodReference](Get-Port PortLang Split)),$p.Create($O::Starg_S,[Mono.Cecil.ParameterDefinition]$b.Parameters[1]))
foreach($q in @('isTorch','IsTorch'),@('isFishingPole','IsFishingPole')){ $b=Get-Body Item $q[0]; $p=$b.Body.GetILProcessor(); Add-Front $b @($p.Create($O::Ldarg_0),$p.Create($O::Call,[Mono.Cecil.MethodReference](Get-Port PortLang $q[1])),$p.Create($O::Ret)) }
$h=Get-Port PortLang Tex; $n=0; foreach($t in ($m.Types|? { $_.Name -in 'GameDataMgr','GuiOverlayMap' })){ foreach($x in $t.Methods){ if($x.HasBody){ foreach($i in $x.Body.Instructions){ if($i.Operand -is [Mono.Cecil.MethodReference] -and $i.Operand.DeclaringType.Name -eq 'Resources' -and $i.Operand.Name -eq 'Load' -and $i.Operand.Parameters.Count -eq 1){ $s=$i.Previous.Operand; if(($s -is [string] -and $s -like 'gui/gui*') -or $t.Name -eq 'GuiOverlayMap'){ $i.Operand=$h; $n++ } } } } } }; "gambar bahasa $n"; if($n -ne 3){ throw 'gambar bahasa' }
$b=Get-Body Ability isFriendly; $h=$m.Import([Mono.Cecil.MethodReference](($d.Types|? Name -eq 'PortLang').Methods|? { $_.Name -eq 'En' -and $_.Parameters[0].ParameterType.Name -eq 'Ability' })); $n=0; foreach($i in $b.Body.Instructions){ if($i.OpCode.Name -eq 'ldstr' -and $i.Operand -ceq 'Summon' -and $i.Previous.Operand.Name -eq 'name'){ $i.Previous.OpCode=$O::Call; $i.Previous.Operand=$h; $n++ } }; if($n -ne 1){ throw 'Summon' }
# kotak yang lebarnya dihitung dari panjang teks: diterjemahkan sebelum diukur
$b=Get-Body GuiOverlayMap createMapLabel; $p=$b.Body.GetILProcessor(); Add-Front $b @($p.Create($O::Ldarg_1),$p.Create($O::Call,[Mono.Cecil.MethodReference](Get-Port PortLang T)),$p.Create($O::Starg_S,[Mono.Cecil.ParameterDefinition]$b.Parameters[0]))
$b=@(($m.Types|? Name -eq 'GuiOverlayMessage').Methods|? { $_.Name -eq 'ShowMessage' -and $_.Parameters.Count -eq 3 })[0]; $p=$b.Body.GetILProcessor(); Add-Front $b @($p.Create($O::Ldarg_1),$p.Create($O::Call,[Mono.Cecil.MethodReference](Get-Port PortLang T)),$p.Create($O::Starg_S,[Mono.Cecil.ParameterDefinition]$b.Parameters[0]))
# Tahap 4: pembentukan karakter (PortBuild). Nilai dihitung saat dibaca, tidak ditulis ke save.
foreach($q in @('getCurrentAtt','AttF'),@('getCurrentAttInt','AttI')){ $b=Get-Body ActorBase $q[0]; $p=$b.Body.GetILProcessor(); Add-Ret $b 1 @($p.Create($O::Ldarg_0),$p.Create($O::Ldarg_1),$p.Create($O::Call,[Mono.Cecil.MethodReference](Get-Port PortBuild $q[1]))) }
foreach($q in @('getMaxHealth','MaxHp'),@('getMaxMana','MaxMana')){ $b=Get-Body ActorBase $q[0]; $p=$b.Body.GetILProcessor(); Add-Ret $b 1 @($p.Create($O::Ldarg_0),$p.Create($O::Call,[Mono.Cecil.MethodReference](Get-Port PortBuild $q[1]))) }
$b=Get-Body AbilityInstance getManaCost; $p=$b.Body.GetILProcessor(); Add-Ret $b 1 @($p.Create($O::Ldarg_0),$p.Create($O::Call,[Mono.Cecil.MethodReference](Get-Port PortBuild ManaCost)))
$b=@(($m.Types|? Name -eq 'ActorBase').Methods|? { $_.Name -eq 'processHealthChange' -and $_.Parameters.Count -eq 3 }); if($b.Count -ne 1){ throw 'processHealthChange' }; $b=$b[0]; $p=$b.Body.GetILProcessor(); Add-Front $b @($p.Create($O::Ldarg_1),$p.Create($O::Ldarg_2),$p.Create($O::Ldarg_0),$p.Create($O::Call,[Mono.Cecil.MethodReference](Get-Port PortBuild Health)),$p.Create($O::Starg_S,[Mono.Cecil.ParameterDefinition]$b.Parameters[0]))
foreach($n in 'onHitBlocked','onHitParried'){ $b=Get-Body ActorBase $n; $p=$b.Body.GetILProcessor(); Add-Front $b @($p.Create($O::Ldarg_0),$p.Create($O::Call,[Mono.Cecil.MethodReference](Get-Port PortBuild OnGuard))) }
$b=Get-Body GameEventMgr onBasicAttack; $n=0; foreach($i in $b.Body.Instructions){ if($i.Operand -is [Mono.Cecil.MethodReference] -and $i.Operand.Name -eq 'processHealthChange'){ $i.OpCode=$O::Call; $i.Operand=(Get-Port PortBuild BasicHit); $n++ } }; if($n -ne 1){ throw "BasicHit $n" }
$b=Get-Body ZoneEntrance onZone; $p=$b.Body.GetILProcessor(); $f=$b.Body.Instructions[0]; Add-Front $b @($p.Create($O::Ldarg_0),$p.Create($O::Call,[Mono.Cecil.MethodReference](Get-Port PortDoor Block)),$p.Create($O::Brfalse,[Mono.Cecil.Cil.Instruction]$f),$p.Create($O::Ret))
# judul area
$b=Get-Body OverlayAreaTitle Start; $p=$b.Body.GetILProcessor(); Add-Front $b @($p.Create($O::Ldarg_0),$p.Create($O::Call,[Mono.Cecil.MethodReference]($m.Import([Mono.Cecil.MethodReference](($d.Types|? Name -eq 'PortView').Methods|? Name -eq 'FitTitle')))))
# Resolusi virtual: alihkan panggilan layar/mouse/kamera. Loader dan splash tetap memakai piksel asli.
$pv=($d.Types|? Name -eq 'PortView'); function Get-View($n){ $m.Import([Mono.Cecil.MethodReference]($pv.Methods|? Name -eq $n)) }
$map=@{'Screen.get_width'='VW';'Screen.get_height'='VH';'Input.get_mousePosition'='Mouse';'Camera.ScreenPointToRay'='ScreenPointToRay';'Camera.WorldToScreenPoint'='WorldToScreenPoint';'Camera.ScreenToWorldPoint'='ScreenToWorldPoint';'GUIElement.GetScreenRect0'='GetScreenRect';'GUIElement.GetScreenRect1'='GetScreenRectCam'}
$ref=@{}; foreach($k in $map.Keys){ $ref[$k]=Get-View $map[$k] }; $lt=Get-View LoadText; $cnt=@{}
$raw='GameLoader','IntroLoader','SplashScreen','DynamicGuiTexture','PlayerOptions','OldCreateCharacter','AnimationTool'
foreach($t in $m.Types){ foreach($x in $t.Methods){ if(-not $x.HasBody){continue}
 $txt=($t.Name -in 'GameLoader','IntroLoader' -and $x.Name -eq 'Start') -or ($t.Name -eq 'GuiMgr' -and $x.Name -eq 'initGuiTextPrefabs')
 foreach($i in $x.Body.Instructions){ $tgt=$i.Operand; if($tgt -isnot [Mono.Cecil.MethodReference]){continue}
  $k="$($tgt.DeclaringType.Name).$($tgt.Name)"; if($k -eq 'GUIElement.GetScreenRect'){ $k+=$tgt.Parameters.Count }
  if($txt -and $k -eq 'Resources.Load'){ $i.Operand=$lt; $cnt['LoadText']++ }
  elseif($ref.ContainsKey($k) -and $raw -notcontains $t.Name){ $i.OpCode=$O::Call; $i.Operand=$ref[$k]; $cnt[$k]++ } } } }
$cnt.GetEnumerator() | sort Name | % { "view $($_.Name) $($_.Value)" }
if($cnt['LoadText'] -ne 9 -or $cnt.Count -ne 9){ throw 'jumlah alihan tidak sesuai' }
$m.Write($Out); 'hook PortWin terpasang'
