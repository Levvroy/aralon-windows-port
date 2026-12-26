# Kendalikan jendela game milik uji ini. Koordinat = area client. Input dibatalkan bila game bukan foreground.
param([string]$Exe='',[int]$ProcId=0,[string]$Do='')
Add-Type -AssemblyName System.Drawing
Add-Type @"
using System; using System.Text; using System.Runtime.InteropServices; using System.Collections.Generic;
public static class A {
 public delegate bool P(IntPtr h, IntPtr l); public struct R{public int L,T,Rt,B;} public struct Pt{public int X,Y;}
 [DllImport("user32")] public static extern bool EnumWindows(P p, IntPtr l);
 [DllImport("user32")] public static extern bool EnumChildWindows(IntPtr h,P p, IntPtr l);
 [DllImport("user32")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
 [DllImport("user32",CharSet=CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
 [DllImport("user32",CharSet=CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
 [DllImport("user32")] public static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32")] public static extern bool PostMessage(IntPtr h,uint m,IntPtr w,IntPtr l);
 [DllImport("user32")] public static extern bool GetClientRect(IntPtr h,out R r);
 [DllImport("user32")] public static extern bool ClientToScreen(IntPtr h,ref Pt p);
 [DllImport("user32")] public static extern bool PrintWindow(IntPtr h,IntPtr dc,uint f);
 [DllImport("user32")] public static extern bool SetForegroundWindow(IntPtr h);
 [DllImport("user32")] public static extern IntPtr GetForegroundWindow();
 [DllImport("user32")] public static extern bool SetCursorPos(int x,int y);
 [DllImport("user32")] public static extern void mouse_event(uint f,int x,int y,int d,UIntPtr e);
 [DllImport("user32")] public static extern void keybd_event(byte v,byte s,uint f,UIntPtr e);
 [DllImport("user32")] public static extern uint MapVirtualKey(uint c,uint t);
 [DllImport("user32")] public static extern IntPtr SetThreadDpiAwarenessContext(IntPtr c);
 public static string T(IntPtr h){var s=new StringBuilder(256);GetWindowText(h,s,256);return s.ToString();}
 public static string K(IntPtr h){var s=new StringBuilder(256);GetClassName(h,s,256);return s.ToString();}
 public static List<IntPtr> Top(uint pid){var l=new List<IntPtr>();EnumWindows((h,x)=>{uint p;GetWindowThreadProcessId(h,out p);if(p==pid&&IsWindowVisible(h))l.Add(h);return true;},IntPtr.Zero);return l;}
 public static List<IntPtr> Kids(IntPtr w){var l=new List<IntPtr>();EnumChildWindows(w,(h,x)=>{l.Add(h);return true;},IntPtr.Zero);return l;}
}
"@
[void][A]::SetThreadDpiAwarenessContext([IntPtr](-4))
if($Exe){ $p=Start-Process $Exe -ArgumentList '-screen-width','1280','-screen-height','720','-screen-fullscreen','0' -PassThru
 for($i=0;$i -lt 20;$i++){ Start-Sleep -Milliseconds 400; $hit=$false
  foreach($h in [A]::Top($p.Id)){ foreach($c in [A]::Kids($h)){ if([A]::T($c) -like 'Play*'){ [void][A]::PostMessage($c,0xF5,[IntPtr]::Zero,[IntPtr]::Zero); $hit=$true } } }; if($hit){break} }
 $ProcId=$p.Id } 
"pid=$ProcId"
function Win { foreach($h in [A]::Top($ProcId)){ if([A]::K($h) -eq 'UnityWndClass'){ return $h } }; return [IntPtr]::Zero }
function Focus($h){ if([A]::GetForegroundWindow() -ne $h){ [A]::keybd_event(0x12,0,0,[UIntPtr]::Zero); [void][A]::SetForegroundWindow($h); [A]::keybd_event(0x12,0,2,[UIntPtr]::Zero); Start-Sleep -Milliseconds 400 }
 if([A]::GetForegroundWindow() -ne $h){ throw 'game bukan foreground, input dibatalkan' } }
function Pos($h,$x,$y){ $q=New-Object A+Pt; $q.X=$x; $q.Y=$y; [void][A]::ClientToScreen($h,[ref]$q); [void][A]::SetCursorPos($q.X,$q.Y); Start-Sleep -Milliseconds 120 }
foreach($s in ($Do -split ';' | Where-Object { $_.Trim() })){ $a=$s.Trim() -split '\s+'
 if(-not (Get-Process -Id $ProcId -ErrorAction SilentlyContinue)){ 'GAME SUDAH TERTUTUP'; break }
 if($a[0] -eq 'wait'){ Start-Sleep -Milliseconds ([int](1000*[double]$a[1])); continue }
 $h=Win; if($h -eq [IntPtr]::Zero){ 'jendela belum ada'; continue }
 switch($a[0]){
  'click' { Focus $h; Pos $h ([int]$a[1]) ([int]$a[2]); [A]::mouse_event(2,0,0,0,[UIntPtr]::Zero); Start-Sleep -Milliseconds 150; [A]::mouse_event(4,0,0,0,[UIntPtr]::Zero) }
  'hover' { Focus $h; Pos $h ([int]$a[1]) ([int]$a[2]); [A]::mouse_event(1,1,0,0,[UIntPtr]::Zero) }
  'rclick'{ Focus $h; Pos $h ([int]$a[1]) ([int]$a[2]); [A]::mouse_event(8,0,0,0,[UIntPtr]::Zero); Start-Sleep -Milliseconds 150; [A]::mouse_event(16,0,0,0,[UIntPtr]::Zero) }
  'key'   { Focus $h; $v=[byte][int]$a[1]; $sc=[byte][A]::MapVirtualKey($v,0); [A]::keybd_event($v,$sc,0,[UIntPtr]::Zero); Start-Sleep -Milliseconds ([int](1000*[double]$a[2])); [A]::keybd_event($v,$sc,2,[UIntPtr]::Zero) }
  'move'  { Focus $h; $n=[int]$a[3]; for($q=0;$q -lt $n;$q++){ [A]::mouse_event(1,[int]$a[1],[int]$a[2],0,[UIntPtr]::Zero); Start-Sleep -Milliseconds 15 } }
  'wheel' { Focus $h; [A]::mouse_event(0x800,0,0,[int]$a[1],[UIntPtr]::Zero) }
  'lclick'{ Focus $h; [A]::mouse_event(2,0,0,0,[UIntPtr]::Zero); Start-Sleep -Milliseconds 100; [A]::mouse_event(4,0,0,0,[UIntPtr]::Zero) }
  'shot'  { $r=New-Object A+R; [void][A]::GetClientRect($h,[ref]$r); $b=New-Object Drawing.Bitmap $r.Rt,$r.B; $g=[Drawing.Graphics]::FromImage($b); $dc=$g.GetHdc(); [void][A]::PrintWindow($h,$dc,3); $g.ReleaseHdc($dc); $b.Save("$PSScriptRoot\shots\$($a[1]).png"); $z=Get-Process -Id $ProcId; "shot $($a[1]) $($r.Rt)x$($r.B) RAM=$([int]($z.PrivateMemorySize64/1MB))MB" }
  'close' { [void][A]::PostMessage($h,0x10,[IntPtr]::Zero,[IntPtr]::Zero) }
 } }
