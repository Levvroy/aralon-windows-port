# par.ps1 -N a,b,c : jalankan beberapa build diagnosa sekaligus tanpa input, tunggu semua keluar sendiri
param([string[]]$N,[int]$Max=60)
$N=$N -split ','; foreach($i in $N){ if(-not (Test-Path "$PSScriptRoot\run\$i\Aralon.ini")){ "$i belum siap (kompilasi gagal?)"; exit 1 } }; $j=@{}; foreach($i in $N){ $d="$PSScriptRoot\run\$i"; $s=@{}; Get-Content "$d\Aralon.ini" | ForEach-Object { if($_ -match '^(\w+)=(.*)$'){ $s[$matches[1]]=$matches[2] } }; $j[$i]=Start-Process "$d\Aralon.exe" -ArgumentList "-screen-width $($s.Width) -screen-height $($s.Height) -screen-fullscreen 0" -PassThru; Start-Sleep 1 }
$t=Get-Date; while(((Get-Date)-$t).TotalSeconds -lt $Max -and @($j.Values | Where-Object { -not $_.HasExited }).Count){ Start-Sleep -Milliseconds 500 }
foreach($i in $N){ if(-not $j[$i].HasExited){ "$i masih hidup, dihentikan"; Stop-Process -Id $j[$i].Id } }; "detik $([int]((Get-Date)-$t).TotalSeconds)"
