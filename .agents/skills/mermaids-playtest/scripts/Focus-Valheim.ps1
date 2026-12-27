param([Parameter(Mandatory)][System.Diagnostics.Process]$GameProcess, [Parameter(Mandatory)][string]$GameExecutable)
$proc = $GameProcess
if ($proc.HasExited) { return }
if($proc.ProcessName -ne "valheim" -or $proc.Path -ne (Resolve-Path -LiteralPath $GameExecutable).Path){throw 'Unexpected window'}
if(!('FocusValheim' -as [type])){
Add-Type -TypeDefinition 'using System; using System.Runtime.InteropServices;public class FocusValheim{
[DllImport("user32.dll")]public static extern bool SetForegroundWindow(IntPtr h);
[DllImport("user32.dll")]public static extern IntPtr GetForegroundWindow();
[DllImport("user32.dll")]public static extern uint GetWindowThreadProcessId(IntPtr h,out uint id);
[DllImport("kernel32.dll")]public static extern uint GetCurrentThreadId();
[DllImport("user32.dll")]public static extern bool AttachThreadInput(uint a,uint b,bool enable);
[DllImport("user32.dll")]public static extern bool BringWindowToTop(IntPtr h);
[DllImport("user32.dll")]public static extern bool ShowWindow(IntPtr h,int mode);
[DllImport("user32.dll")]public static extern IntPtr SetFocus(IntPtr h);
public static void Activate(IntPtr h){
uint id,a=GetCurrentThreadId(),b=GetWindowThreadProcessId(GetForegroundWindow(),out id),c=GetWindowThreadProcessId(h,out id);
bool first=AttachThreadInput(a,b,true),second=AttachThreadInput(a,c,true);
try{ShowWindow(h,9);BringWindowToTop(h);SetForegroundWindow(h);SetFocus(h);}
finally{if(second)AttachThreadInput(a,c,false);if(first)AttachThreadInput(a,b,false);}}
}'
}
for($i=0;$i -lt 240 -and !$proc.HasExited;$i++){
 $proc.Refresh();$h=$proc.MainWindowHandle
 if($h -ne 0 -and $proc.MainWindowTitle -eq 'Valheim'){
  if([FocusValheim]::GetForegroundWindow() -ne $h){[FocusValheim]::Activate($h)}
  Start-Sleep -Milliseconds 400
  "Valheim foreground: $([FocusValheim]::GetForegroundWindow() -eq $h)"
  return
 }
 Start-Sleep -Milliseconds 125
}
