param([ValidateSet("Windows","Development")][string]$Build="Windows",[switch]$ArtPreview,[switch]$FromZip,[switch]$FromDistribution)
$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
. "$PSScriptRoot/../WindowsProduct.ps1"
$exe=Join-Path $root "Builds/$Build/$gameExe"
$label=$Build
if($FromZip -or $FromDistribution){
    $label+=if($FromDistribution){'-Distribution'}else{'-Zip'}
    $dir=Join-Path $root ("Builds/Verification/V05C/Extracted-"+[guid]::NewGuid().ToString('N'))
    $folder=if($FromDistribution){"Distribution/$($gameInfo.version)"}else{'Builds'}
    $parts=if($FromDistribution -and (Test-Path -LiteralPath (Join-Path $root "$folder/$gameArchive-$Build-Engine.zip"))){
        "$Build-Engine","$Build-Data"
    }else{$Build}
    foreach($part in $parts){
        [IO.Compression.ZipFile]::ExtractToDirectory((Join-Path $root "$folder/$gameArchive-$part.zip"),$dir)
    }
    $copy=Join-Path $dir $gameExe
    if((Get-FileHash -LiteralPath $copy).Hash -ne (Get-FileHash -LiteralPath $exe).Hash){throw 'Launcher ZIP mismatch'}
    $exe=$copy
}
$mode=''
if($ArtPreview){$label+='-Art'; $mode='-art-preview'}
$log=Join-Path $root "Builds/Verification/V05C/Launch-$label.log"
$report=Join-Path $root "Builds/Verification/V05C/Launch-$label.txt"
if(-not ('CampaignLaunch' -as [type])){
 Add-Type @'
using System;
using System.Text;
using System.Runtime.InteropServices;
public static class CampaignLaunch {
 [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr p,IntPtr last,string cls,string title);
 [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr h,StringBuilder dst,int size);
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
 [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h,uint msg,IntPtr w,IntPtr l);
 public static string CheckAndClose(int processId,bool close) {
   IntPtr h=IntPtr.Zero;
   while((h=FindWindowEx(IntPtr.Zero,h,"UnityWndClass",null))!=IntPtr.Zero){
      uint id;GetWindowThreadProcessId(h,out id);
      if(id!=processId)continue;
      var title=new StringBuilder(512);GetWindowText(h,title,title.Capacity);
      if(close)PostMessage(h,0x10,IntPtr.Zero,IntPtr.Zero);
      return title.ToString();
   }
   return "";
 }
}
'@
}
$proc=Start-Process -FilePath $exe -WorkingDirectory (Split-Path -Parent $exe) -ArgumentList "-screen-fullscreen 0 -screen-width 1280 -screen-height 720 $mode -logFile `"$log`"" -WindowStyle Hidden -PassThru
$game=$gameTitle
for($i=0;$i -lt 100 -and !$proc.HasExited;$i++){
    Start-Sleep -Milliseconds 350
    if([CampaignLaunch]::CheckAndClose($proc.Id,$false) -eq $game){ break }
}
Start-Sleep -Seconds 5
$caption=[CampaignLaunch]::CheckAndClose($proc.Id,$true)
if(!$proc.WaitForExit(30000)){throw "No close acknowledgement from $Build, process $($proc.Id)"}
if($caption -cne $game -or $proc.ExitCode -ne 0){throw "Window failed: $caption ($($proc.ExitCode))"}
if(Select-String -LiteralPath $log -Pattern 'Exception:|NullReference|Failed to load|was not found in the|Error loading|DllNotFound' -Quiet){throw "Error in $log"}
$info=[Diagnostics.FileVersionInfo]::GetVersionInfo($exe)
if($info.ProductVersion -cne $gameInfo.version -or $info.ProductName -cne $game -or
   $info.FileDescription -cne $game -or $info.InternalName -cne $game -or $info.OriginalFilename -cne $gameExe){
    throw 'Launcher identity mismatch'
}
"PASS $label startup $caption Exit=$($proc.ExitCode) SHA256=$((Get-FileHash -LiteralPath $exe).Hash)" | Tee-Object -FilePath $report
