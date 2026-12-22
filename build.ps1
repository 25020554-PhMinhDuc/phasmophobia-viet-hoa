# Build VietHoa-Phasmophobia.exe bang trinh bien dich co san cua Windows
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
New-Item -ItemType Directory -Force dist | Out-Null
& $csc /nologo /codepage:65001 /target:winexe /optimize+ /out:dist\VietHoa-Phasmophobia.exe "/resource:src\patch.bin.gz,patch" /r:System.Windows.Forms.dll /r:System.Drawing.dll src\VietHoa.cs src\Info.cs
if ($LASTEXITCODE) { throw 'Build loi' }
Get-FileHash dist\VietHoa-Phasmophobia.exe -Algorithm SHA256
