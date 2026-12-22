New-Item -ItemType Directory -Force dist|Out-Null
Set-Location mobile
New-Item -ItemType Directory -Force classes,dex|Out-Null
$jdk=$env:JAVA_HOME; $env:Path="$jdk/bin;$env:Path"
$src=(Get-ChildItem src -Recurse -Filter *.java).FullName; javac -encoding UTF-8 --release 8 -classpath "android.jar;qr.jar" -d classes $src
if($LASTEXITCODE){exit 1}
jar cf code.jar -C classes .
java -cp r8.jar com.android.tools.r8.D8 --min-api 26 --lib android.jar --output dex code.jar qr.jar
if($LASTEXITCODE){exit 1}
./aapt2.exe compile --dir res -o resources.zip
./aapt2.exe link -I android.jar --manifest AndroidManifest.xml -A assets -o unsigned.apk resources.zip
if($LASTEXITCODE){exit 1}
jar uf unsigned.apk -C dex classes.dex lib
javac -cp apksig.jar Sign.java
if(!$env:BOXKEY){throw "Set BOXKEY for your own PKCS12 signing key"}
java -cp ".;apksig.jar" Sign
if($LASTEXITCODE){exit 1}
./aapt2.exe dump badging ../dist/A2Box-12-Android.apk |Select-String 'package:|native-code'|ForEach-Object {$_.Line}

