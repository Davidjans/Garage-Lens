param([switch]$Test)
$ErrorActionPreference='Stop'
Push-Location -LiteralPath (Split-Path -Parent $PSScriptRoot)
try {
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.IO.Compression.FileSystem
New-Item -ItemType Directory -Force build | Out-Null
$zip=Join-Path $pwd 'build/GarageLens.zip'
$files=@('plugins/GarageLens.asi','scripts/GarageLens.luau','plugins/GarageLens/studio.png','plugins/GarageLens/badges.png','plugins/GarageLens/Standouts.html','plugins/GarageLens/NOTICE.txt','plugins/GarageLens/GarageLens.ini')
$tiles=Get-ChildItem -File plugins/GarageLens/portraits/*.png
if($tiles.Count -ne 194){ throw 'Expected 194 portraits' }
$files+=@($tiles | ForEach-Object { 'plugins/GarageLens/portraits/'+$_.Name })
$gallery=Get-Content -LiteralPath plugins/GarageLens/Standouts.html -Raw
foreach($index in 0..14){
 $atlas="standouts/atlas{0:00}.png" -f $index
 if(!$gallery.Contains('url("'+$atlas+'")')){throw "Gallery reference missing for $atlas"}
 $files+="plugins/GarageLens/"+$atlas
}
if(!(Select-String -LiteralPath scripts/GarageLens.luau -SimpleMatch "GLNative:begin" -Quiet)){throw "Expected the native companion script"}
$stream=[IO.File]::Open($zip,[IO.FileMode]::Create)
$package=[IO.Compression.ZipArchive]::new($stream,[IO.Compression.ZipArchiveMode]::Create)
try {
 foreach($f in $files){
  [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($package,(Join-Path $pwd $f),$f) | Out-Null
 }
} finally {$package.Dispose();$stream.Dispose()}
$im=[Drawing.Bitmap]::new(64,64)
$g=[Drawing.Graphics]::FromImage($im);$g.SmoothingMode='AntiAlias';$g.Clear([Drawing.ColorTranslator]::FromHtml('#17181A'))
$i=0
foreach($color in '#F6E6C9','#E4CCA4','#B69D76'){
 $x=4+$i*15;$i++
 $brush=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml($color))
 $poly=[Drawing.Point[]]@([Drawing.Point]::new($x,47),[Drawing.Point]::new(($x+14),17),[Drawing.Point]::new(($x+26),17),[Drawing.Point]::new(($x+12),47))
 $g.FillPolygon($brush,$poly);$brush.Dispose()
}
$ico=[Drawing.Icon]::FromHandle($im.GetHicon())
$out=[IO.File]::Create("$pwd/build/logo.ico");$ico.Save($out);$out.Dispose();$ico.Dispose();$g.Dispose();$im.Dispose()
$cs="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$options = '/nologo /codepage:65001 /optimize+ /platform:x64 /win32icon:build\logo.ico /r:System.Web.Extensions.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /resource:source\vise.h,vise.h /resource:build\GarageLens.zip,GarageLens.zip /resource:plugins\GarageLens\portraits\vitello.png,car installer\Release.cs installer\Vise.cs installer\Runners.cs installer\Engine.cs installer\Window.cs' -split ' '
& $cs /target:winexe /out:build\Garage-Lens-Setup.exe @options
if ($LASTEXITCODE){throw 'Launcher build failed'}
if ($Test) {
    & $cs /target:exe /main:Tests /out:build\Tests.exe @options installer\Tests.cs
    if ($LASTEXITCODE){throw 'Test build failed'}
    & .\build\Tests.exe
    if ($LASTEXITCODE){throw 'Setup tests failed'}
}
} finally {Pop-Location}
