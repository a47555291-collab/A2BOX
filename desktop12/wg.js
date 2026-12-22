function wire12(raw){
let scope='',local={},peers=[]
for(let line of raw.split(/\r?\n/)){
line=line.split('#')[0].trim();if(!line)continue
if(line==='[Interface]'){scope='local';continue}
if(line==='[Peer]'){scope='peer';peers.push({});continue}
let m=line.match(/^([a-z]+)\s*=\s*(.+)$/i);if(!m||!scope)throw Error('WireGuard')
let k=m[1].toLowerCase(),v=m[2].trim()
if(!['privatekey','publickey','presharedkey','address','dns','mtu','allowedips','endpoint','persistentkeepalive','listenport'].includes(k))throw Error('Unsupported directive')
let dst=scope==='local'?local:peers[peers.length-1];dst[k]=dst[k]?dst[k]+','+v:v
}
if(!local.privatekey||!local.address||!peers.length)throw Error()
const split=x=>x.split(',').map(t=>t.trim())
let settings={secretKey:local.privatekey,address:split(local.address),mtu:Number(local.mtu||1420),noKernelTun:true,peers:peers.map(p=>{
if(!p.endpoint||!p.publickey||!p.allowedips)throw Error()
return {endpoint:p.endpoint,publicKey:p.publickey,preSharedKey:p.presharedkey,allowedIPs:split(p.allowedips),keepAlive:Number(p.persistentkeepalive||0)}
})}
return {config:{outbounds:[{protocol:'wireguard',tag:'proxy',settings}],routing:{rules:[]}}}
}
