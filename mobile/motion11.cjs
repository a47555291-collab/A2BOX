const requestAnimationFrame=()=>0,cancelAnimationFrame=()=>{},matchMedia=()=>({matches:false}),atlas=JSON.parse(require("fs").readFileSync("assets/atlas.js","utf8").split("window.atlas=")[1]),ctx=new Proxy({},{get:(_,k)=> (...a)=>{if(k==="arc"&&!a.every(Number.isFinite))throw Error("nonfinite")}});let fs=require('fs');const document={documentElement:{style:{setProperty(){}}},getElementById(id){return id=="map"?null:els[id]||(els[id]={getContext:()=>ctx,children:[{}],firstChild:{style:{}}})}},els={},A={land:()=>fs.readFileSync("assets/land.json","utf8"),load:()=>"{}",save:()=>{},state:()=>'{}',logs:()=>'[]',apps:()=>'{"com.android.chrome":"Chrome"}',copy:()=>{},code:()=>''},scrollTo=()=>{},setInterval=()=>{},setTimeout=()=>{},window={};eval(fs.readFileSync('assets/app.js','utf8')+`
for(let f of [true,false]){D.fa=f;go(1);add();ingest('vless://00000000-0000-4000-8000-000000000001@example.org:443?security=tls&type=ws#Berlin');feed('https://example.org','trojan://test@example.org:443?security=tls#example','upload=100;download=400;total=1000');share(0,false);
if(!D.items.length)throw Error('empty');
for(let i=0;i<9;i++){go(i);if(!els.screen1.innerHTML.length)throw Error('view');for(let x of els.screen1.innerHTML.matchAll(/on(?:change|click)="([^"]*)"/g))new Function(x[1])}}
D.ads=true;D.google=true;D.geo=true;go(0);
A.land=()=>fs.readFileSync("assets/land.json","utf8");
located('original',JSON.stringify({success:true,ip:"192.0.2.1",country:"Iran",country_code:"IR",latitude:35,longitude:51}));
S.id='demo';located('exit',JSON.stringify({success:true,ip:"203.0.113.8",country:"Germany",country_code:"DE",estimated:true}));
flight=Date.now()-1200;animateSky();flight=Date.now()-3700;animateSky();if(!els.screen1.innerHTML.includes("203.0.113.8")||!els.screen1.innerHTML.includes(tiles('Germany'))||!Number.isFinite(endIP.latitude)||!Number.isFinite(startIP.latitude))throw Error("location");
if(!atlas.flags.DE||atlas.dots.length<1000)throw Error('atlas');S.id='';render();if(els.screen1.innerHTML.includes('203.0.113.8'))throw Error('stale');console.log('location test passed',endIP.country,endIP.latitude);
fs.writeFileSync('mobile.json',JSON.stringify(config(D.items[0]).config));go(8);runSpeed=true;session=S.since;sample11('ping','3.2');sample11('down','15.6');if(!els.screen1.innerHTML.includes('15.6'))throw Error('sample');console.log('views ok', D.items.length)`)








