New-Item -ItemType Directory -Force dist|Out-Null
if(!(Test-Path app/Emoji)){tar.exe -xf app/Emoji.zip -C app}
dotnet publish app/A2Box.csproj -c Release -r win-x64 --self-contained true -o win12
if($LASTEXITCODE){exit 1}
$csc="$env:windir/Microsoft.NET/Framework64/v4.0.30319/csc.exe"
$opts=@("/nologo","/target:winexe","/platform:x64","/win32icon:app/A.ico","/r:System.IO.Compression.dll","/r:System.IO.Compression.FileSystem.dll","/r:Microsoft.CSharp.dll","/resource:app/Mark.png,mark")
& $csc @opts /define:REMOVE /out:win12/Uninstall.exe Setup.cs
if($LASTEXITCODE){exit 1}
$base=(Resolve-Path win12).Path
(Get-Content Windows.txt -Raw).Replace('A2Box 8','A2Box 12')|Set-Content win12/README.txt -Encoding UTF8
Get-ChildItem win12 -Recurse -File |ForEach-Object {$_.FullName.Substring($base.Length+1)}|Set-Content win12/files.txt -Encoding UTF8
if(Test-Path win12.zip){throw "Use a clean build folder"}
[IO.Compression.ZipFile]::CreateFromDirectory($base,"$pwd/win12.zip",[IO.Compression.CompressionLevel]::Fastest,$false)
& $csc @opts /resource:win12.zip,payload /out:dist/A2Box-12-Setup.exe Setup.cs
if($LASTEXITCODE){exit 1}
$p=Start-Process dist/A2Box-12-Setup.exe -ArgumentList '--verify' -PassThru -Wait -WindowStyle Hidden;Write-Output $p.ExitCode

