const fs=require('fs'),z=require('zlib'),path=require('path')
const out=process.argv[2]||'../outputs',root=process.argv[3]||'unix12'
fs.mkdirSync(out,{recursive:true})
for(let os of ['macos','linux'])for(let arch of ['amd64','arm64']){
 let files=[],base=root+'/'+os+'-'+arch+'/',mac=os=='macos',dir=mac?'A2Box.app/Contents/MacOS/':'A2Box/'
 function add(name,b,exec=false){
 let h=Buffer.alloc(512);const num=(n,i,l)=>h.write(n.toString(8).padStart(l-1,'0')+'\0',i)
 h.write(name);num(exec?493:420,100,8);num(0,108,8);num(0,116,8);num(b.length,124,12);num(1767225600,136,12);h.fill(32,148,156);h.write('0',156);h.write('ustar\0',257);h.write('00',263);num(h.reduce((a,b)=>a+b),148,7);files.push(h,b,Buffer.alloc((512-b.length%512)%512))
 }
 for(let f of ['A2Box','xray','LICENSE','geoip.dat','geosite.dat'])add(dir+f,fs.readFileSync(base+f),['A2Box','xray'].includes(f))
 for(let f of ['OFL.txt','LICENSE-GRAPHICS','NOTICE.txt'])add('Licenses/'+f,fs.readFileSync('mobile/assets/'+f))
 if(mac){
 let png=fs.readFileSync('mobile/assets/logo.png'),head=Buffer.alloc(16);head.write('icns');head.writeUInt32BE(16+png.length,4);head.write('ic09',8);head.writeUInt32BE(8+png.length,12)
 add('A2Box.app/Contents/Resources/A2Box.icns',Buffer.concat([head,png]))
 add('A2Box.app/Contents/Info.plist',Buffer.from('<?xml version="1.0" encoding="UTF-8"?><plist version="1.0"><dict><key>CFBundleIdentifier</key><string>app.a2box.desktop</string><key>CFBundleName</key><string>A2Box</string><key>CFBundleExecutable</key><string>A2Box</string><key>CFBundlePackageType</key><string>APPL</string><key>CFBundleVersion</key><string>120</string><key>CFBundleShortVersionString</key><string>12.0</string><key>CFBundleIconFile</key><string>A2Box.icns</string></dict></plist>'))
 }
 add('START.txt',Buffer.from('A2Box 12 preview · Alireza\n'+(mac?'Open A2Box.app. Not notarized.':'Run ./A2Box/A2Box from this folder.')+'\nUses the default browser. Use Settings → Exit to quit. Closing the tab does not stop the proxy.\nHTTP 127.0.0.1:10808 · SOCKS 127.0.0.1:10809 · System proxy optional on GNOME and macOS. TUN is experimental and requires networking privileges. Do not run the UI as root. Check proxy and DNS after a crash.\nSaved configs are private files, not encrypted. Xray 26.11.9 · WireGuard via Xray, no AmneziaWG.\n'))
 files.push(Buffer.alloc(1024));fs.writeFileSync(out+'/A2Box-12-'+os+'-'+arch+'.tar.gz',z.gzipSync(Buffer.concat(files),{level:4}))
}
