param([string]$Destination=".", [switch]$Check, [switch]$Art)
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try{
 $net=Join-Path $env:SystemRoot 'Microsoft.NET\Framework64\v4.0.30319'
 $cc=Join-Path $net 'csc.exe'
 $refs='System.dll','System.Core.dll','System.Security.dll','System.Net.Http.dll','System.Web.Extensions.dll','System.Xaml.dll','System.Drawing.dll','System.ServiceProcess.dll','System.Windows.Forms.dll','WPF\PresentationFramework.dll','WPF\PresentationCore.dll','WPF\WindowsBase.dll' | ForEach-Object {"/r:$net\$_"}
 $flags='/nologo','/platform:x64','/optimize+','/codepage:65001'
 if($Art){
  foreach($n in 'Symbol','Astronomy'){
   & $cc @flags /r:System.Drawing.dll "/out:$Destination\$n.exe" "$n.cs"
   if($LASTEXITCODE -ne 0){throw "Rendering tool build failed"}
   & "$Destination\$n.exe"
   if($LASTEXITCODE -ne 0){throw "Rendering failed"}
  }
 }
 $resources='dns.txt','locations.txt','mark.png','horizon.png' | ForEach-Object {"/resource:$_,$_"}
 $sources='Library.cs','Activity.cs','Connector.cs','Servers.cs','Policy.cs','ServiceSession.cs','Tunnel.cs','Orbit.cs','Controller.cs','Dashboard.cs','Pages.cs'
 if($Check){
  & $cc @flags @refs @resources /win32icon:Umbra.ico /define:CHECKS /main:Umbra.Checks "/out:$Destination\Checks.exe" @sources Checks.cs
 }else{
  & $cc @flags @refs @resources /win32icon:Umbra.ico /win32manifest:app.manifest /target:winexe "/out:$Destination\Umbra.exe" @sources
 }
 if($LASTEXITCODE -ne 0){throw 'Compilation failed'}
}finally{Pop-Location}
