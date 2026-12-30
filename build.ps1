$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$fx = "$env:windir\Microsoft.NET\Framework64\v4.0.30319"
New-Item -ItemType Directory -Force bin | Out-Null
Add-Type -AssemblyName System.Drawing
$image = New-Object Drawing.Bitmap 128,128
$g = [Drawing.Graphics]::FromImage($image)
$g.SmoothingMode = 'AntiAlias'
$brush = [Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#B84720'))
foreach ($x in 2,82) {foreach ($y in 2,82) {$g.FillEllipse($brush,$x,$y,44,44)}}
$g.FillRectangle($brush,24,2,80,124)
$g.FillRectangle($brush,2,24,124,80)
$pen=[Drawing.Pen]::new([Drawing.Color]::White,8)
$pen.StartCap='Round';$pen.EndCap='Round'
$g.DrawLine($pen,29,48,99,48);$g.DrawLine($pen,99,48,81,30)
$g.DrawLine($pen,99,80,29,80);$g.DrawLine($pen,29,80,47,98)
$stream=[IO.MemoryStream]::new()
$image.Save($stream,[Drawing.Imaging.ImageFormat]::Png)
$ico=[IO.BinaryWriter]::new([IO.File]::Create("$PSScriptRoot\bin\Pair.ico"))
$ico.Write([byte[]](0,0,1,0,1,0,128,128,0,0,1,0,32,0))
$ico.Write([int]$stream.Length);$ico.Write([int]22);$ico.Write($stream.ToArray());$ico.Dispose()
$stream.Dispose();$g.Dispose();$pen.Dispose();$brush.Dispose();$image.Dispose()
& "$fx\csc.exe" /nologo /platform:x64 /target:winexe /optimize+ /codepage:65001 /win32icon:bin\Pair.ico /out:bin\GiveMe2Coms.exe /resource:Main.xaml,Main.xaml /r:System.Xaml.dll /r:"$fx\WPF\WindowsBase.dll" /r:"$fx\WPF\PresentationCore.dll" /r:"$fx\WPF\PresentationFramework.dll" App.cs Ports.cs
if($LASTEXITCODE -ne 0){throw 'Build failed'}
Get-FileHash bin\GiveMe2Coms.exe
