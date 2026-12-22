'use strict';
function rpc(action,opts={},sync=false){
 let body=JSON.stringify({...opts,action}),headers={'Content-Type':'application/json','X-A2':'1'}
 if(sync){let x=new XMLHttpRequest();x.open('POST','api',false);for(let k in headers)x.setRequestHeader(k,headers[k]);x.send(body);if(x.status!==200)throw Error('API');return JSON.parse(x.responseText)}
 return fetch('api',{method:'POST',headers,body}).then(r=>r.json())
}
let localState=rpc('state',{},true),entries=[],polling=false
const log12=v=>{entries.unshift(new Date().toLocaleTimeString()+' · '+v);entries.length=Math.min(entries.length,100)}
async function bench12(raw){
 try{let v=await rpc(raw?'test':'speed',raw?JSON.parse(raw):{});if(!v)throw Error()
 let [d,u]=[v.rates.slice(0,3),v.rates.slice(3)].map(a=>a.sort((x,y)=>x-y)[1])
 progress10(d,v.ping);sample11('ping',v.jitter);v.rates.forEach((n,i)=>sample11(i<3?'down':'up',n))
 speedDone('↓ '+d.toFixed(2)+'   ↑ '+u.toFixed(2)+' Mbps')
 }catch{speedDone('Test incomplete')}
}
let globeData;const A={
 load:()=>rpc('load',{},true),save:s=>{if(!rpc('save',{data:s},true))alert('Save failed')},
 state:()=>JSON.stringify(localState),
 logs:()=>JSON.stringify(entries),clear:()=>entries=[],
 land:()=>{if(!globeData){let x=new XMLHttpRequest();x.open('GET','land.json',false);x.send();globeData=x.responseText}return globeData},
 github:()=>window.open('https://github.com/a47555291-collab','_blank','noopener,noreferrer'),
 code:()=>'',share:s=>navigator.share?navigator.share({text:s}):A.copy(s),copy:s=>navigator.clipboard.writeText(s).catch(()=>prompt('Copy',s)),
 clipboard:async()=>{let s;try{s=await navigator.clipboard.readText()}catch{s=prompt('Xray / HTTPS')}if(s)ingest(s)},
 pick:()=>{let el=document.createElement('input');el.type='file';el.onchange=async()=>{if(el.files[0])ingest(await el.files[0].text())};el.click()},
 fetch:async url=>{try{let v=await rpc('feed',{data:url});feed(url,v.body,v.meta)}catch{msg('Subscription unavailable')}},
 locate:async exit=>{let key=exit?'exit':'original';let v=await rpc('ip',{data:key});if(v&&exit===!!localState.id)located(key,v);else msg('IP unavailable')},
 ping:async(id,raw)=>{let r;try{r=await rpc('ping',JSON.parse(raw))}finally{log12(r||'Probe failed');pong(id,r||'No response')}},
 connect:async raw=>{try{if(!raw){await rpc('stop');log12('Stopped');return}
 let q=JSON.parse(raw);q.system=!!D.systemProxy;if(q.geo)await A.locate(false)
 if(!await rpc('connect',q))throw Error();log12('HTTP 10808 · SOCKS 10809');msg('127.0.0.1 · HTTP 10808 / SOCKS 10809')}catch{msg('Check Xray, port, proxy settings or TUN permissions')}},
 isolated:bench12,speed:()=>bench12(),close:async()=>{save();await rpc('quit');document.body.textContent='A2Box · Closed'}
}
setInterval(async()=>{if(polling)return;polling=true;try{localState=await rpc('state')}catch{localState={id:'',msg:'A2Box offline'}}finally{polling=false}},800)
