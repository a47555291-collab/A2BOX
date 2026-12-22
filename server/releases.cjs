// Optional read-only local preview of release files. Node.js 20+.
const fs=require('node:fs'),path=require('node:path'),http=require('node:http')
const folder=path.resolve(process.argv[2]||path.join(__dirname,'../../Releases'))
const names=fs.readdirSync(folder,{withFileTypes:true}).filter(e=>e.isFile()&&/^(A2Box-12-[A-Za-z0-9-]+\.(exe|apk|tar\.gz)|SHA256SUMS.txt)$/.test(e.name)).map(e=>e.name)
http.createServer((req,res)=>{
if(req.headers.host!=='127.0.0.1:8173'||req.method!=='GET'){res.writeHead(403);return res.end()}
res.setHeader('X-Content-Type-Options','nosniff')
if(req.url==='/'){res.setHeader('Content-Type','text/html;charset=utf-8');return res.end('<title>A2Box 12</title><style>body{background:#090a0c;font:18px system-ui;color:white;padding:8%}a{color:#c1fa39;display:block;padding:10px}</style><h1>A2Box 12</h1>'+names.map(n=>'<a href="/'+n+'">'+n+'</a>').join(''))}
let n=req.url.slice(1);if(!names.includes(n)){res.writeHead(404);return res.end()}
res.setHeader('Content-Disposition','attachment; filename="'+n+'"');res.setHeader('Content-Type','application/octet-stream');fs.createReadStream(path.join(folder,n)).on('error',()=>res.destroy()).pipe(res)
}).listen(8173,'127.0.0.1',()=>console.log('http://127.0.0.1:8173/'))
