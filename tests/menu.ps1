# menu.ps1 -N a,b,c : buka beberapa salinan sekaligus di menu utama, foto jendelanya (PrintWindow, tanpa merebut mouse), lalu tutup
param([string]$N,[int]$Boot=12)
[void](New-Item -ItemType Directory -Force "$PSScriptRoot\shots"); $j=@{}; foreach($i in $N -split ','){ $s=@{}; Get-Content "$PSScriptRoot\run\$i\Aralon.ini" | % { if($_ -match '^(\w+)=(.*)$'){ $s[$matches[1]]=$matches[2] } }; $j[$i]=Start-Process "$PSScriptRoot\run\$i\Aralon.exe" -ArgumentList "-screen-width $($s.Width) -screen-height $($s.Height) -screen-fullscreen 0" -PassThru }
Start-Sleep $Boot; foreach($i in $j.Keys){ & "$PSScriptRoot\act.ps1" -ProcId $j[$i].Id -Do "shot menu_$i;close" }
Start-Sleep 3; foreach($i in $j.Keys){ $j[$i].Refresh(); if(-not $j[$i].HasExited){ "$i dihentikan paksa"; Stop-Process -Id $j[$i].Id } }
