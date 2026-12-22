$ErrorActionPreference='Stop'
$env:GOCACHE="$pwd/gocache12";$env:CGO_ENABLED="0";$env:GOTOOLCHAIN="local";$env:GOTELEMETRY="off"
node desktop12/prepare.cjs
foreach($asset in (Get-Content assets12.json -Raw|ConvertFrom-Json)){if(!(Test-Path ("verified-"+$asset.name))){Invoke-WebRequest $asset.browser_download_url -OutFile ("verified-"+$asset.name)}}
foreach($os in "linux","darwin"){foreach($arch in "amd64","arm64"){
$env:GOOS=$os;$env:GOARCH=$arch
$label=if($os -eq "linux"){"linux"}else{"macos"}
$suffix=if($arch -eq "amd64"){"64"}else{"arm64-v8a"}
$folder="unix12/$label-$arch";New-Item -ItemType Directory -Force $folder|Out-Null
$archive="Xray-$label-$suffix.zip"
$expected=(Get-Content assets12.json -Raw|ConvertFrom-Json|Where-Object name -eq $archive).digest
if(("sha256:"+(Get-FileHash "verified-$archive").Hash) -ne $expected){throw "Hash"}
tar.exe -xf "verified-$archive" -C $folder xray LICENSE geosite.dat geoip.dat
if($LASTEXITCODE){throw "extract"}
go build -p 4 -trimpath -ldflags="-s -w" -o "$folder/A2Box" desktop12/main.go desktop12/proxy.go
if($LASTEXITCODE){throw "Go build"}
Write-Output $folder
}}

node desktop12/package.cjs dist
