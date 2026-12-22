'use strict';
const $=s=>document.getElementById(s),esc=s=>String(s??'').replace(/[<>&"']/g,x=>'&#'+x.charCodeAt(0)+';'),D=Object.assign({fa:true,tun:true,items:[],feeds:[],apps:[],usage:{},selected:'',dns:'1.1.1.1'},JSON.parse(A.load())),save=()=>A.save(JSON.stringify(D)),t=(en,fa)=>D.fa?fa:en;
if(!D.geoV7){D.geo=false;D.geoV7=true;save()}D.check=D.check||'Auto';let tab=0,kind='WireGuard',S=JSON.parse(A.state()),ms={},filter='',last='',startIP,endIP,timer,pinging={},smart=false,globe=false;
const icons={home:'M3 11L12 3 21 11V21H15V14H9V21H3Z',list:'M3 6H5M9 6H21M3 12H5M9 12H21M3 18H5M9 18H21',shield:'M12 2L21 6V12Q21 18 12 22Q3 18 3 12V6Z',chart:'M4 20V12M12 20V4M20 20V8',gear:'M12 2V5M12 19V22M2 12H5M19 12H22M5 5L7 7M17 17L19 19M5 19L7 17M17 7L19 5M19 12A7 7 0 1 1 5 12A7 7 0 1 1 19 12M14 12A2 2 0 1 1 10 12A2 2 0 1 1 14 12',power:'M12 2V11M6 5A9 9 0 1 0 18 5',copy:'M8 8H20V21H8ZM4 16H3V3H15V4',share:'M6 12L18 5M6 12L18 19M8 12A2 2 0 1 1 4 12A2 2 0 1 1 8 12M20 5A2 2 0 1 1 16 5A2 2 0 1 1 20 5M20 19A2 2 0 1 1 16 19A2 2 0 1 1 20 19',plus:'M12 3V21M3 12H21',route:'M3 7H21L17 3M21 17H3L7 21',qr:'M3 3H9V9H3ZM15 3H21V9H15ZM3 15H9V21H3ZM15 15H18V18H21V21M15 20V21',refresh:'M20 10A8 8 0 1 0 19 17M20 4V10H14'};
const ico=i=>'<svg viewBox="0 0 24 24"><path d="'+icons[i]+'"/></svg>',btn=(label,action,c='')=>'<button class="'+c+'" onclick="'+action+'">'+label+'</button>',pair=(a,b)=>'<div class=bt><div class=grow>'+a+'</div>'+b+'</div>',card=s=>'<section>'+s+'</section>',hdr=(a,b='')=>'<header><h2>'+a+'</h2>'+b+'</header>',bar=n=>'<div class=meter><i style="width:'+Math.min(100,Math.max(0,n||0))+'%"></i></div>',size=v=>v==null?'—':v>=1073741824?(v/1073741824).toFixed(2)+' GB':(v/1048576).toFixed(2)+' MB',toggle=(name,label)=>pair(label,'<input type=checkbox '+(D[name]?'checked':'')+' onchange="set(\''+name+'\',this.checked)">');
function set(k,v){if(k=='geo'&&!v){startIP=endIP=null}if(S.id&&!['fa','geo','hideIP','calm'].includes(k)){msg(t('Disconnect first','ابتدا اتصال را قطع کنید'));return render()}D[k]=v;save();render()}
function msg(x){$('note').textContent=x;$('note').hidden=false;clearTimeout(timer);timer=setTimeout(()=>$('note').hidden=true,3200)}
function show(s){$('pop').innerHTML=s;$('pop').hidden=$('shade').hidden=false}
function hide(){$('pop').hidden=$('shade').hidden=true}
function go(n){hide();if(!D.calm&&tab!==n&&$("screen1").animate&&!matchMedia("(prefers-reduced-motion: reduce)").matches)$("screen1").animate([{opacity:.35,transform:"translateY(19px) scale(.98)"},{opacity:1,transform:"translateY(0)"}],{duration:335});tab=n;filter='';render();scrollTo(0,0)}
function back(){if(!$('pop').hidden)hide();else if(tab)go(0);else history.back()}
function current(){return D.items.find(a=>a.id==(S.id||D.selected))}
function b64(s){return decodeURIComponent(Array.from(atob(s.replace(/-/g,'+').replace(/_/g,'/').replace(/\s/g,'')),x=>'%'+x.charCodeAt(0).toString(16).padStart(2,'0')).join(''))}
function parse(raw,k='Xray',source=''){
 raw=raw.trim();let a={raw,kind:k,id:Date.now().toString(36)+Math.random().toString(36).slice(2),source};
 if(k!='Xray'){let m=raw.match(/Endpoint\s*=\s*(.+):(\d+)/i);if(!m||!/\[Interface\]/i.test(raw)||!/\[Peer\]/i.test(raw))throw Error();a.name=a.host=m[1].replace(/[\[\]]/g,'');return a}
 if(raw.startsWith('vmess://')){let j=JSON.parse(b64(raw.slice(8)));a.name=j.ps||j.add;a.host=j.add}
 else{let u=new URL(raw);if(!['vless:','ss:','trojan:'].includes(u.protocol)||!u.port||!u.username)throw Error();a.host=u.hostname;a.name=decodeURIComponent(u.hash.slice(1))||a.host}
 config(a);return a}
function config(a){
 if(a.kind!='Xray')return {raw:a.raw,kind:a.kind};
 let vm=a.raw.startsWith('vmess://'),u=vm?null:new URL(a.raw),q=vm?JSON.parse(b64(a.raw.slice(8))):Object.fromEntries(new URLSearchParams(u.search.replace(/\+/g,'%2B'))),protocol=vm?'vmess':u.protocol.slice(0,-1),address=a.host.replace(/[\[\]]/g,''),port=Number(vm?q.port:u.port),id=vm?q.id:decodeURIComponent(u.username+(u.password?':'+u.password:'')),settings;
 if(!port||!id)throw Error();
 if(protocol=='trojan')settings={servers:[{address,port,password:id}]};
 else if(protocol=='ss'){protocol='shadowsocks';let [method,...pw]=(id.includes(':')?id:b64(id)).split(':');settings={servers:[{address,port,method,password:pw.join(':')}]}}
 else settings={vnext:[{address,port,users:[vm?{id,alterId:+q.aid||0,security:q.scy||'auto'}:{id,encryption:q.encryption||'none',flow:q.flow||''}]}]};
 let network=((vm?q.net:q.type)||'tcp').replace('splithttp','xhttp'),security=(vm?q.tls:q.security)||(protocol=='trojan'?'tls':'none'),streamSettings={network,security},serverName=q.sni||q.serverName||q.host||address,fingerprint=q.fp||'chrome';
 network=streamSettings.network=network.toLowerCase().replace('websocket','ws');security=streamSettings.security=security.toLowerCase();if(!['tcp','ws','raw','grpc','xhttp','httpupgrade'].includes(network)||!['none','tls','reality'].includes(security))throw Error();
 if(security=='tls')streamSettings.tlsSettings={serverName,fingerprint,alpn:q.alpn?q.alpn.split(','):undefined};
 if(security=='reality')streamSettings.realitySettings={serverName,fingerprint,publicKey:q.pbk||q.publicKey,shortId:q.sid||q.shortId||'',spiderX:q.spx||''};
 if(['tcp','raw'].includes(network)&&(vm?q.type:q.headerType)=='http')streamSettings.tcpSettings={header:{type:'http',request:{path:(q.path||'/').split(','),headers:{Host:(q.host||'').split(',')}}}};
 if(network=='grpc')streamSettings.grpcSettings={serviceName:q.serviceName||(q.path||'').replace(/^\//,''),authority:q.authority||q.host||'',multiMode:q.mode=='multi'};
 if(['ws','xhttp','httpupgrade'].includes(network))streamSettings[network+'Settings']={path:q.path||'/',host:q.host||'',mode:q.mode||'auto',extra:network=='xhttp'&&q.extra?JSON.parse(q.extra):undefined};
 let rules=[],domains=(D.direct||'').split(/[,\n]/).map(s=>s.trim()).filter(Boolean).map(s=>'domain:'+s),match=(domain,outboundTag)=>{if(domain.length)rules.push({type:'field',domain,outboundTag})};
 if(D.quic)rules.push({type:'field',network:'udp',port:'443',outboundTag:'deny'});
 if(D.ads)match(['geosite:category-ads-all','domain:doubleclick.net','domain:googleadservices.com','domain:googlesyndication.com','domain:adservice.google.com','domain:ads.youtube.com','domain:adsafeprotected.com','domain:adnxs.com','domain:app-measurement.com','domain:unityads.unity3d.com','domain:applovin.com','domain:ads.mopub.com','domain:amazon-adsystem.com'],'deny');if(D.adult)match(['geosite:category-porn'],'deny');
 for(let [key,tag] of [['deny','deny'],['via','proxy']])match((D[key]||'').split(/[,\n]/).map(v=>v.trim()).filter(Boolean).map(v=>'domain:'+v),tag);
 if(D.google)rules.push({type:'field',network:'udp',port:'443',domain:['domain:google.com','domain:google','domain:googleapis.com','domain:gstatic.com'],outboundTag:'deny'});if(D.google)match(['google.com','google','googleapis.com','gstatic.com','googleusercontent.com','googlevideo.com','youtube.com'].map(v=>'domain:'+v),'proxy');
 if(D.iran)domains.push('domain:ir');match(domains,'direct');
 if(D.lan)rules.push({type:'field',ip:['10.0.0.0/8','192.168.0.0/16','172.16.0.0/12','fc00::/7'],outboundTag:'direct'});
 if(D.ips)rules.push({type:'field',ip:D.ips.split(',').map(s=>s.trim()).filter(Boolean),outboundTag:'direct'});
 return {config:{log:{loglevel:'warning'},inbounds:['http','socks'].map((protocol,i)=>({listen:'127.0.0.1',port:10808+i,protocol,settings:i?{udp:true}:{},sniffing:{enabled:true,destOverride:['http','tls','quic'],routeOnly:true}})),outbounds:[{tag:'proxy',protocol,settings,streamSettings},{tag:'direct',protocol:'freedom'},{tag:'deny',protocol:'blackhole'}],routing:{rules}}}}
function ingest(raw){hide();raw=raw.trim();if(/^https:\/\//i.test(raw)){if(confirm(t('Fetch subscription from ','دریافت اشتراک از ')+new URL(raw).host+'?')){A.fetch(raw,'feed');msg(t('Updating…','دریافت اشتراک…'))}return}
 try{let list=tab==2?[parse(raw,kind)]:raw.split(/\r?\n/).filter(Boolean).map(x=>parse(x));for(let a of list){let existing=D.items.find(v=>v.raw==a.raw);if(!existing)D.items.push(a);D.selected=(existing||a).id}save();render()}catch(e){msg(t('Check the configuration','کانفیگ را بررسی کنید'))}}
function feed(url,body,meta){try{if(!body.includes('://'))body=b64(body);let list=[];for(let s of new Set(body.split(/\r?\n/)))try{let a=parse(s,'Xray',url),old=D.items.find(v=>v.source==url&&v.raw==a.raw);list.push(old||a)}catch(e){}
 if(!list.length||list.length>2000)throw Error();let f={url,title:new URL(url).hostname,meta:meta||'',date:Date.now()};D.feeds=D.feeds.filter(v=>v.url!=url).concat(f);D.items=D.items.filter(v=>v.source!=url).concat(list);if(!D.items.some(v=>v.id==D.selected))D.selected=list[0].id;save();render();msg(list.length+' '+t('servers','سرور'))}catch(e){msg(t('Invalid subscription','اشتراک نامعتبر است'))}}
function add(){show(btn(ico('copy')+' '+t('Clipboard','از کلیپ‌بورد'),'hide();A.clipboard()')+btn(ico('qr')+' '+t('Scan QR','اسکن با دوربین'),'hide();A.scan()')+btn(ico('qr')+' '+t('QR image','تصویر QR'),'hide();A.pick(true)')+btn(ico('list')+' '+t('Open file','فایل کانفیگ'),'hide();A.pick(false)')+(tab==1?btn(ico('route')+' '+t('Subscription URL','لینک ساب'),"ingest(prompt('HTTPS')||'')"):'').replace(/'HTTPS'/g,"'HTTPS'"))}
function edit(i){let a=D.items[i];if(S.id==a.id)return msg('Disconnect first');let s=prompt(t('Edit profile','ویرایش کانفیگ'),a.raw);if(!s)return;try{let fresh=parse(s,a.kind);if(D.selected==a.id)D.selected=fresh.id;D.items[i]=fresh;save();render()}catch{msg('Invalid')}}
function share(i,f){let s=f?D.feeds[i].url:D.items[i].raw;window.shared=s;let qr=A.code(s);show((qr?'<img style="width:100%" src="data:image/png;base64,'+qr+'">':'')+btn(t('Copy','کپی'),'A.copy(shared);hide()')+btn(t('Share','اشتراک‌گذاری'),'A.share(shared);hide()'))}
function del(i,f){if(!confirm(t('Remove?','حذف شود؟')))return;if(f){let url=D.feeds[i].url;D.items=D.items.filter(a=>a.source!=url);D.feeds.splice(i,1);filter=''}else D.items.splice(i,1);save();render()}
function choose(i){if(S.id)return msg(t('Disconnect first','ابتدا اتصال را قطع کنید'));D.selected=D.items[i].id;save();go(0)}
function visible(){return D.items.filter(a=>tab==2?a.kind==kind:a.kind=='Xray'&&(!filter||a.source==filter))}
function test(a){if(!a||pinging[a.id])return;pinging[a.id]=true;ms[a.id]='…';try{A.ping(a.id,JSON.stringify(a.kind=='Xray'?{...config(a),check:D.check,host:a.host,port:config(a).config.outbounds[0].settings.vnext?.[0]?.port||config(a).config.outbounds[0].settings.servers?.[0]?.port}:{host:a.host}))}catch(e){pong(a.id,'Invalid')}}
function pong(id,r){ms[id]=r;delete pinging[id];if(smart&&!Object.keys(pinging).length){smart=false;let a=D.items.filter(a=>a.kind=='Xray'&&/ ms$/.test(ms[a.id])).sort((a,b)=>parseInt(ms[a.id].replace('HTTP ',''))-parseInt(ms[b.id].replace('HTTP ','')))[0];if(a){D.selected=a.id;save();connect(true)}else msg('Timeout')}render()}
function pingAll(){visible().forEach(test);render()}
function connect(force){if(S.id)return A.connect('');let a=current();if(!a)return go(1);if(D.smart&&!force&&a.kind=='Xray'){smart=true;D.items.filter(a=>a.kind=='Xray').forEach(test);return msg(t('Testing…','در حال تست…'))}if(D.only&&!D.apps.length)return msg(t('Select apps first','برنامه انتخاب کنید'));
 try{startIP=endIP=null;msg(t("Starting…","در حال اتصال…"));A.connect(JSON.stringify({geo:!!D.geo,...config(a),id:a.id,tun:D.tun,apps:D.apps,only:!!D.only,dns:D.ads?"94.140.14.14":D.dns}))}catch(e){msg('Config error')}}
function quota(f,i){let m={},reg=/(\w+)\s*=\s*(\d+)/g,r;while((r=reg.exec(f.meta)))m[r[1].toLowerCase()]=Number(r[2]);let used=m.upload==null&&m.download==null?null:(m.upload||0)+(m.download||0),left=m.total&&used!=null?Math.max(0,m.total-used):null,days=m.expire?Math.max(0,Math.ceil((m.expire*1000-Date.now())/86400000)):'—';
return card(pair('<b onclick="pickFeed('+i+')">'+esc(f.title)+'</b><br><small>'+new Date(f.date).toLocaleDateString()+'</small>',btn(ico('refresh'),"A.fetch(D.feeds["+i+"].url,'feed')")+btn(ico('share'),'share('+i+',true)')+btn('×','del('+i+',true)'))+pair(size(used)+' / '+size(m.total||null),'<span class=expiry>'+ico('cal')+' '+days+'</span>')+bar(m.total?100*used/m.total:0)+'<small>'+ico('chart')+' '+size(left)+' · '+(m.total&&used!=null?Math.round(100*used/m.total)+'%':'—')+'</small>')}
function pickFeed(i){filter=filter==D.feeds[i].url?'':D.feeds[i].url;render()}
function profiles(){let a=visible();return hdr(tab==2?t('Tunnels','تونل‌ها'):t('Configs','کانفیگ‌ها'),btn(ico('plus'),'add()','on'))+engineTabs()+(tab==2?''/*'<div class=ct>'+['WireGuard','AmneziaWG'].map(k=>btn(ico('shield')+' '+k,"kind='"+k+"';render()",kind==k?'on':'')).join('')+'</div>'*/:D.feeds.map(quota).join(''))+pair(a.length+' '+t('profiles','کانفیگ'),btn(ico('pulse')+ico('list'),'pingAll()'))+a.map(p=>{let i=D.items.indexOf(p);return '<section class="'+(p.id==D.selected?'selected':'')+'">'+pair('<div onclick="choose('+i+')">'+esc(p.name)+'<br><small>'+esc(p.kind=='Xray'?p.raw.split(':')[0].toUpperCase():p.kind)+'</small></div>',btn(ico('copy'),'A.copy(D.items['+i+'].raw)','pill')+btn(ico('share'),'share('+i+')','pill')+btn('×','del('+i+')','pill'))+pair('<small>'+esc(p.host)+'</small>',btn('✎','edit('+i+')','pill')+btn(ico('pulse')+esc(ms[p.id]||''),'test(D.items['+i+']);render()','pill'))+'</section>'}).join('')+(!a.length?card(btn(ico('plus')+' '+t('Add','افزودن'),'add()')):'')}
function trace(){if(!D.geo){if(!confirm(t('Use ipwho.is, ipapi.co and Cloudflare for IP location?','برای موقعیت تقریبی، آی‌پی به ipwho.is و در صورت خطا به ipapi.co و Cloudflare ارسال شود؟')))return;D.geo=true;save();render()}msg(t("Locating…","دریافت موقعیت…"));A.locate(!!S.id)}
function located(which,s){if(!D.geo)return;try{let p=JSON.parse(s);if(!p.success)throw Error();if(p.estimated){let rings=JSON.parse(A.land()).find(c=>c[0]==p.country_code)?.[1];if(rings?.length){let poly=rings.sort((a,b)=>b.length-a.length)[0];p.longitude=poly.reduce((sum,c)=>sum+c[0],0)/poly.length;p.latitude=poly.reduce((sum,c)=>sum+c[1],0)/poly.length}}if(which=='exit')endIP=p;else startIP=p;render();msg(D.hideIP?p.country:p.country+' · '+p.ip)}catch(e){msg('IP unavailable')}}
function world(){let cv=$('map');if(!cv)return;let ctx=cv.getContext('2d');let land=window.land||(window.land=JSON.parse(A.land()));let proj=(x,y)=>{if(!globe)return [10+(x+180)*780/360,10+(86-y)*305/162];let a=(x-(endIP||startIP||{longitude:35}).longitude)*Math.PI/180,b=y*Math.PI/180;return Math.cos(a)<0?null:[400+155*Math.cos(b)*Math.sin(a),165-155*Math.sin(b)]};
 if(globe){ctx.beginPath();ctx.arc(400,165,155,0,7);ctx.fillStyle='#102f32';ctx.fill()}
 for(let [country,rings] of land){ctx.fillStyle=country==endIP?.country_code?'#75fcd7':country==startIP?.country_code?'#ffbf6a':'#31464d';ctx.strokeStyle='#5e7779';for(let ring of rings){ctx.beginPath();let prev=false;for(let xy of ring){let q=proj(...xy);if(!q){prev=false;continue}prev?ctx.lineTo(...q):ctx.moveTo(...q);prev=true}ctx.fill();ctx.stroke()}}
 let pts=[startIP,endIP].map(p=>p&&Number.isFinite(p.longitude)&&proj(p.longitude,p.latitude));if(pts.every(Boolean)){let [a,b]=pts;ctx.beginPath();ctx.moveTo(...a);ctx.quadraticCurveTo((a[0]+b[0])/2,Math.max(0,Math.min(a[1],b[1])-80),...b);ctx.strokeStyle='#acfbd9';ctx.lineWidth=4;ctx.stroke()}pts.forEach((p,i)=>{if(p){ctx.beginPath();ctx.arc(...p,8,0,7);ctx.fillStyle=i?'#76ffdb':'#ffc37a';ctx.fill()}})}
function spot(p){return p?String.fromCodePoint(...p.country_code.toUpperCase().split('').map(v=>127397+v.charCodeAt(0)))+' '+esc(p.country)+'<br><small>'+esc(p.ip)+'</small>':'—'}
Object.assign(icons,{"home":"M3 10L10 4Q12 2 14 4L21 10V18Q21 21 18 21H6Q3 21 3 18ZM9 16H15","list":"M3 7L12 3 21 7 12 11ZM3 12L12 16 21 12M3 17L12 21 21 17","shield":"M12 2L21 6V11Q21 18 12 22Q3 18 3 11V6ZM8 12L11 15 16 9","chart":"M3 18V14M9 20V7M15 17V3M21 18V10","gear":"M3 7H7M13 7H21M3 17H11M17 17H21M13 7A3 3 0 1 1 7 7A3 3 0 1 1 13 7M17 17A3 3 0 1 1 11 17A3 3 0 1 1 17 17","speed":"M3 18A10 10 0 1 1 21 18M10 16L17 9M5 13H6M12 6V7","pulse":"M2 13H6L10 4 14 20 18 11H22","power":"M12 2V12M6 5A9 9 0 1 0 18 5","route":"M3 7H21L17 3M21 17H3L7 21"})
let speedText='',runSpeed=false,flight=0,arrival,session
const hues=['#c1fa39','#70e5ff','#c3a0ff','#ff9769'],accent=()=>hues[D.hue]||hues[0]
function themes(){return '<div class=ct>'+hues.map((h,i)=>'<button aria-label="'+h+'" class=paint style="background:'+h+';border-color:'+(accent()==h?'white':'transparent')+'" onclick="D.hue='+i+';save();render()"></button>').join('')+'</div>'}
function rate10(v){return (v<1048576?(v/1024).toFixed(1)+' KB':(v/1048576).toFixed(2)+' MB')+'/s'}
function tiles(v){return [...v.toUpperCase()].map(x=>'<b>'+esc(x)+'</b>').join('')}
function address(p){if(D.hideIP)return "••••";if(!p)return '—';return (/^[A-Z]{2}$/.test(p.country_code)?String.fromCodePoint(...p.country_code.split('').map(x=>127397+x.charCodeAt(0))):'')+' '+esc(p.ip)}
function engineTabs(){return '<div class="ct engines" dir=ltr>'+['Xray','WireGuard','AmneziaWG'].map((n,i)=>btn(n,'engine10('+i+')',(i?tab==2&&kind==n:tab==1)?'on':'')).join('')+'</div>'}
function engine10(i){if(i)kind=i==1?'WireGuard':'AmneziaWG';go(i?2:1)}
function nav10(){
let ids=[4,1,0,3,8],idx=ids.indexOf(tab===2?1:tab),dock=$('dock');if(idx<0)idx=0
if(!dock.children.length)dock.innerHTML='<i></i>'+ids.map((id,i)=>'<button aria-label="'+['Settings','Configs','Home','Usage','Speed'][i]+'" onclick="go('+id+')">'+ico(['gear','list','home','chart','speed'][i])+'</button>').join('')
dock.firstChild.style.transform='translateX('+(idx*100)+'%)'
Array.from(dock.children).forEach((b,i)=>b.className=i==idx+1?'chosen':'')}
function breakdown(rows,total){let d=rows.reduce((n,v)=>n+v.d,0),p=total?100*d/total:0;return card('<div class=ct dir=ltr><div class=donut style="--ratio:'+p+'%"><strong>'+Math.round(p)+'% ↓</strong></div><div>↓ '+size(d)+'<br>↑ '+size(total-d)+'</div></div>')}
Object.assign(icons,{cal:'M4 6H20V21H4ZM4 11H20M8 3V8M16 3V8M9 16H14',down:'M12 3V19M6 13L12 19L18 13',up:'M12 21V5M6 11L12 5L18 11'})
let dl10=0,ping10=0,jitter11=0,values11=[]
function sample11(type,v){if(session!==S.since||!runSpeed)return;if(type==='ping')jitter11=Number(v);else values11.push(Number(v));if(tab===8)render()}
function reset11(){values11=[];jitter11=dl10=ping10=0}
function chart11(){let high=Math.max(1,...values11);return card(pair(ico('pulse')+' ± '+(ping10?jitter11.toFixed(1):'—')+' ms',ico('down')+' ×3 '+ico('up')+' ×3')+'<div dir=ltr class=samples>'+Array.from({length:6},(_,i)=>'<div><i style="height:'+Math.max(3,65*(values11[i]||0)/high)+'px"></i>'+(values11[i]?values11[i].toFixed(1):'·')+'</div>').join('')+'</div>')}
function extra11(rows,total){let byDay=new Map();for(let x of rows)byDay.set(x.day,(byDay.get(x.day)||0)+x.u+x.d);return card(pair(ico('cal')+' '+byDay.size+' d',ico('list')+' '+new Set(rows.map(x=>x.id)).size)+pair('Ø '+size(total/Math.max(1,byDay.size))+' / d','▲ '+size(Math.max(0,...byDay.values()))+' / d'))}
function live10(v){if(session!==S.since||!runSpeed)return;dl10=Number(v);if(tab===8){let gauge=document.querySelector(".gauge");if(gauge){gauge.style.setProperty("--angle",Math.min(1,Math.log10(1+dl10)/3)*270+"deg");gauge.querySelector("strong").textContent=dl10.toFixed(1)}}}function progress10(d,p){if(session!==S.since)return;dl10=Number(d);ping10=Math.round(Number(p));if(tab==8)render()}
function speedDone(v){runSpeed=false;if(v==='Test incomplete'||session!==S.since)reset11();speedText=session===S.since?v:'';if(tab==8)render()}
let benchLabel=''
function testLink(){if(runSpeed)return;if(S.id)return msg(t('Disconnect first','ابتدا اتصال را قطع کنید'));let raw=prompt('Xray URI');if(!raw)return;try{let item=parse(raw);let payload=JSON.stringify(config(item));benchLabel=item.name;reset11();session=S.since;runSpeed=true;speedText='…';render();A.isolated(payload)}catch{runSpeed=false;msg('Invalid Xray')}}
function measure(){if(runSpeed)return;benchLabel='';reset11();session=S.since;runSpeed=true;speedText='…';render();A.speed()}
function speedView(){
let ip=S.id?endIP:startIP
if(session!==S.since){reset11();speedText=''}
let val=Math.min(1,Math.log10(1+dl10)/3)
return hdr('Speed Test',btn(ico('refresh'),'trace()'))+card('<div class=ct dir=ltr>'+(benchLabel?esc(benchLabel):address(ip)+' '+esc(ip?.country||''))+'</div><div dir=ltr class="gauge '+(runSpeed?'testing':'')+'" style="--angle:'+val*270+'deg"><div><strong>'+(dl10?dl10.toFixed(1):'—')+'</strong><br>↓ Mbps</div></div><div class=ct dir=ltr>'+ico('pulse')+' '+(ping10||'—')+' ms</div><h3 class=ct dir=ltr>'+esc(speedText)+'</h3>')+chart11()+btn(ico('list')+' Xray','testLink()','solo')+btn(ico(runSpeed?(values11.length>=3?'up':'down'):'speed'),'measure()','ignite testSpeed')+'<small>Cloudflare · HTTPS · 12 MB</small>'}

function orbitHome(){
let a=current(),p=S.id?endIP:null
if(p!==arrival){arrival=p;flight=Date.now()}
if(session!==S.since&&!runSpeed)speedText=''
return hdr('<img width=41 style="vertical-align:middle" src=logo.png> A2Box', '<div>'+btn(ico('route'),'go(5)')+btn(ico('refresh'),'trace()')+'</div>')+
'<section class=night><canvas width=720 height=450 id=sky></canvas><div class=signal>'+btn(ico('pulse')+' '+esc(ms[a?.id]||''),'test(current());render()',pinging[a?.id]?'scan':'')+'</div><h2 dir=ltr>'+tiles(p?.country||startIP?.country||'A2BOX')+'</h2><div class=bt dir=ltr><small>'+address(startIP)+'</small> ➝ <small>'+address(p)+'</small></div></section>'+
'<button class=server onclick="go('+(a&&a.kind!='Xray'?2:1)+')">'+ico('shield')+' '+esc(a?.name||t('Choose server','انتخاب سرور'))+' ‹</button>'+
'<button class="ignite '+(S.id?'online':'')+'" onclick="connect()">'+ico('power')+' '+'<span dir=ltr id=clock></span></button>'+
'<div class=twins dir=ltr>'+card(ico('down')+'<h2 id=rd></h2><canvas width=280 height=52 id=dr></canvas><small id=rx></small>')+card(ico('up')+'<h2 id=ru></h2><canvas width=280 height=52 id=ur></canvas><small id=tx></small>')+'</div>'+

(a&&a.kind!='Xray'?esc(a.kind):toggle('tun',D.tun?'VPN · TUN':t('Local HTTP','پراکسی محلی')))}
let history9=[[],[]],stamp9,frame9
function meters(){
if(tab||!$('clock'))return
$('clock').textContent=new Date(S.id?Math.max(0,Date.now()-S.since):0).toISOString().slice(11,19)
let prev9=stamp9,now=Date.now()
if(prev9?.id!==S.since){history9=[[],[]];prev9=null}
let tick=!prev9||now-prev9.time>=800
;['down','up'].forEach((name,i)=>{
let v=S.id?S[name]:0;$(i?'tx':'rx').textContent=size(v)
let c=$(i?'ur':'dr').getContext('2d'),arr=history9[i]
if(tick){arr.push(Math.max(0,v-(prev9?prev9[name]:v))||0);if(arr.length>32)arr.shift()}
$ (i?'ru':'rd').textContent=rate10(arr[arr.length-1]||0);c.clearRect(0,0,280,52);c.strokeStyle=i?'#efefef':accent();c.shadowColor=c.strokeStyle;c.shadowBlur=6;c.lineJoin="round";c.lineWidth=4;c.beginPath();c.moveTo(0,48);arr.forEach((n,j)=>c.lineTo(279-(arr.length-1-j)*9,48-n/Math.max(1,...arr)*44));c.stroke()})
if(tick)stamp9={id:S.since,time:now,down:S.down,up:S.up}}
function animateSky(){
cancelAnimationFrame(frame9);if(tab)return
const cv=$('sky'),c=cv.getContext('2d'),reduced=D.calm||matchMedia('(prefers-reduced-motion: reduce)').matches
let prev=-100
function draw(now){
if(!reduced)frame9=requestAnimationFrame(draw)
if(now-prev<38)return;prev=now
let t=reduced?5:arrival?(Date.now()-flight)/1000:now/1000,F=atlas.flags[arrival?.country_code],pi=Math.PI,k=pi/180
c.clearRect(0,0,720,450)
function dot(x,y,r,col){c.fillStyle=col;c.beginPath();c.arc(x,y,r,0,2*pi);c.fill()}
if(F&&t>=3.2){for(let j=0;j<375;j++){let i=j%25,l=Math.floor(j/25),wave=Math.sin(i*.34-t*2.6+l*.07),v=Math.min(1,Math.max(0,(t-3.2)*3.4-i*.071-l*.04));c.globalAlpha=v*(.86+.14*wave);dot(360+(i-12)*24,225+(l-7+ .73*wave)*24,8.8*v,'#'+F.slice(j*6,j*6+6))}return}
let p=arrival?Math.min(1,t/2):0;p*=p*(3-2*p)
let a=startIP||arrival,x=+(a?.longitude??25),y=+(a?.latitude??18),dx=((arrival?.longitude??x)-x+540)%360-180,dy=(arrival?.latitude??y)-y,lon=x+p*dx+(arrival?0:8*Math.sin(t*.3)),lat=(y+p*dy)*k,r=198+(F?430*Math.pow(Math.min(1,Math.max(0,t-2)),2):0)
if(F)c.globalAlpha=Math.min(1,(3.2-t)*3)
dot(360,225,r+2,accent());dot(360,225,r,'#111511')
const sin=Math.sin,cos=Math.cos,sl=sin(lat),cl=cos(lat)
function xy(X,Y){let u=(X-lon)*k,b=Y*k,m=cos(b),n=sin(b);if(n*sl+m*cos(u)*cl<=0)return null;return [360+r*m*sin(u),225-r*(n*cl-m*cos(u)*sl)]}
for(let q of atlas.dots){let v=xy(q[0],q[1]);if(v)dot(...v,r*.009,accent())}
let world11=window.land||(window.land=JSON.parse(A.land()))
for(let [cc,rings] of world11){let hot=cc===arrival?.country_code||cc===startIP?.country_code;c.beginPath();for(let ring of rings){let on=false;for(let ll of ring){let v=xy(ll[0],ll[1]);if(v){if(on)c.lineTo(...v);else c.moveTo(...v)}on=!!v}}c.lineWidth=hot?2.3:1;c.strokeStyle=hot?'#fff':'#ffffff9e';c.stroke()}
if(arrival&&t<3.2){c.beginPath();c.arc(360,225,200*(t%1),0,2*pi);c.strokeStyle=accent();c.stroke()}if(startIP&&arrival){
let last;c.beginPath()
for(let i=0;i<=80;i++){let f=p*i/80,v=xy(x+dx*f,y+dy*f);if(!v)continue;v[1]-=sin(f*pi)*r*.24
if(last)c.lineTo(...v);else c.moveTo(...v)
if(i===80&&last){c.save();c.strokeStyle=accent();c.lineWidth=4;c.shadowColor=accent();c.shadowBlur=16;c.stroke();c.translate(...v);c.rotate(pi/2+Math.atan2(v[1]-last[1],v[0]-last[0]));c.beginPath();for(let pt of [[0,-26],[4,-20],[4,-8],[23,6],[23,10],[4,4],[4,16],[10,22],[10,25],[0,21],[-10,25],[-10,22],[-4,16],[-4,4],[-23,10],[-23,6],[-4,-8],[-4,-20]])c.lineTo(...pt);c.closePath();c.lineWidth=2;c.strokeStyle='#0c1113';c.stroke();c.fillStyle='white';c.fill();c.restore()}last=v}}}

draw(performance.now())}

function worldReset(){$('map').width=800;world()}
function usage(){let values=Object.values(D.usage),tot=values.reduce((n,x)=>n+x.u+x.d,0),days=[];for(let i=6;i>=0;i--)days.push(values.filter(x=>x.day==new Date(Date.now()-86400000*i).toISOString().slice(0,10)).reduce((n,x)=>n+x.u+x.d,0));let groups={};for(let v of values){let g=groups[v.id]||(groups[v.id]={name:v.name,u:0,d:0});g.u+=v.u;g.d+=v.d}
return hdr(t('Usage','آمار'),size(tot))+breakdown(values,tot)+extra11(values,tot)+card(t('Last 7 days','هفت روز گذشته')+'<div class=bars>'+days.map(v=>'<i style="height:'+Math.max(3,105*v/Math.max(1,...days))+'px"></i>').join('')+'</div>')+Object.values(groups).sort((a,b)=>b.u+b.d-a.u-a.d).map(g=>card(pair(esc(g.name),size(g.u+g.d))+bar(100*(g.u+g.d)/tot)+'<small>↑ '+size(g.u)+'  ↓ '+size(g.d)+'</small>')).join('')}
function changeHost(i){D.check=['Auto','Google','Gstatic','Cloudflare','Microsoft'][i];ms={};save();render()}
icons.github="M9 22V18Q4 20 3 16L1 15M15 22V18Q15 16 14 15Q21 15 21 9Q21 7 19 5V2L15 4Q12 3 9 4L5 2V5Q3 7 3 9Q3 15 10 15Q9 16 9 18"
function sms12(){if(!A.smsEnabled)return '';let on=A.smsEnabled();return pair(t('Dismiss promotional SMS alerts','حذف اعلان پیامک تبلیغاتی'),btn(on?(A.smsGranted()?'✓':'!'):'○','smsToggle()'))}
function smsToggle(){let on=!A.smsEnabled();if(on&&!confirm(t('Notification access can expose all alerts. Only matching default SMS alerts are dismissed locally. Messages stay in your inbox.','دسترسی اعلان می‌تواند همه اعلان‌ها را نمایان کند. فقط اعلان‌های منطبق از پیام‌رسان پیش‌فرض به‌صورت محلی حذف می‌شوند. پیامک‌ها باقی می‌مانند.')))return;A.sms(on);render()}
function settings(){let choices=['Auto','Google','Gstatic','Cloudflare','Microsoft'].map((h,i)=>btn(h,'changeHost('+i+')',D.check==h?'on pill':'pill')).join('');return hdr(t('Settings','تنظیمات'),btn(t('فارسی','English'),"set('fa',!D.fa)"))+card(themes())+card(pair(t('Developer','سازنده'),btn(ico('github')+' Alireza','A.github()'))+toggle('hideIP',t('Mask IP','مخفی کردن IP'))+toggle('calm',t('Reduce motion','حرکت کمتر'))+sms12())+card(toggle('smart',t('Smart Connect','اتصال هوشمند')))+card(t('Latency · Best of two','تست تأخیر · بهترین زمان دو درخواست')+'<div class="row wrap">'+choices+'</div><small>'+t('HTTP + HTTPS fallback','تست مسیر با جایگزین‌های HTTP و HTTPS')+'</small>')+card(pair(t('Routing','مسیریابی'),btn(ico('route'),'go(5)'))+pair(t('Logs','گزارش‌ها'),btn(ico('list'),'go(6)'))+pair('IP · ipwho.is / ipapi.co / Cloudflare',btn(ico(D.geo?'shield':'refresh'),"D.geo?set('geo',false):trace()"))+pair(t('Exit completely','خروج کامل'),btn(ico('power'),'A.close()')))+card('Xray 26.11.9 · WireGuard · AmneziaWG<br><small>A2Box 12 · Android preview</small>')}
function gcheck(){if(!S.id||current()?.kind!='Xray')return msg(t('Connect Xray first','ابتدا ایکس‌ری را وصل کنید'));msg('HTTPS…');A.google()}
function report(s){show('<div dir=ltr>'+esc(s).replaceAll('\n','<br>')+'</div><small>'+t('Network only','فقط تست شبکه')+'</small>')}
function route(){let list=[['google','Google · Gemini · Flow'],['quic','Block QUIC'],['ads',t('Block ads','مسدود کردن تبلیغات')],['adult',t('Block adult sites','مسدود کردن محتوای بزرگسال')],['iran',t('Direct .ir','اتصال مستقیم ایران')],['lan',t('Direct LAN','شبکه محلی')],['only',t('Only selected apps','فقط برنامه‌های انتخابی')]];
return hdr(t('Routing','مسیریابی'),btn('×','go(0)'))+card(btn(t('Test Google services','تست سرویس‌های گوگل'),'gcheck()')+list.map(x=>toggle(...x)).join('')+pair(t('App selection','انتخاب برنامه‌ها')+' · '+D.apps.length,btn(ico('list'),'go(7)'))+(D.ads?'<p>AdGuard DNS · 94.140.14.14</p><small>'+t('Xray TUN only. In-stream ads may remain.','برای تونل ایکس‌ری. تبلیغ داخل ویدیو ممکن است باقی بماند.')+'</small>':pair('DNS','<select onchange="set(\'dns\',this.value)">'+['1.1.1.1','8.8.8.8','9.9.9.9'].map(x=>'<option '+(x==D.dns?'selected':'')+'>'+x+'</option>').join('')+'</select>')))+card([['direct',t('Direct','مستقیم')],['via',t('Proxy','پراکسی')],['deny',t('Block','مسدود')],['ips','IP / CIDR']].map(([k,n])=>n+'<textarea onchange="D.'+k+'=this.value;save()">'+esc(D[k]||'')+'</textarea>').join('')+btn(t('Save','ذخیره'),'go(0)'))}
function appList(){let entries=Object.entries(JSON.parse(A.apps()));window.names=entries.map(x=>x[0]);return hdr(t('Applications','برنامه‌ها'),btn('✓','go(5)'))+card(entries.map(([p,n],i)=>pair(esc(n)+'<br><small>'+esc(p)+'</small>','<input type=checkbox '+(D.apps.includes(p)?'checked':'')+' onchange="set(\'apps\',this.checked?D.apps.concat(names['+i+']):D.apps.filter(x=>x!=names['+i+']))">')).join(''))}
function render(){document.documentElement.className=D.calm?"calm":"";document.documentElement.style.setProperty("--lime",accent());document.documentElement.dir=D.fa?'rtl':'ltr';$('screen1').innerHTML=[orbitHome,profiles,profiles,usage,settings,route,()=>hdr(t('Logs','گزارش‌ها'),btn('×','A.clear();render()'))+card(JSON.parse(A.logs()).map(x=>'<p dir=ltr>'+esc(x)+'</p>').join('')),appList,speedView][tab]();nav10();animateSky();counters()}
function counters(){meters()}
let prev=D.previous||{};setInterval(()=>{let s=JSON.parse(A.state()),changed=s.id!=S.id;if(s.msg&&s.msg!=last){last=s.msg;msg(last)}S=s;if(S.id){let day=new Date().toISOString().slice(0,10),key=day+S.id,g=D.usage[key]||(D.usage[key]={id:S.id,name:current()?.name||'VPN',day,u:0,d:0});let same=prev.since==s.since;g.u+=Math.max(0,s.up-(same?prev.up:0));g.d+=Math.max(0,s.down-(same?prev.down:0));prev=D.previous={since:s.since,up:s.up,down:s.down};if(Date.now()%5000<1000)save()}if(changed){save();if(!S.id)endIP=null;else if(D.geo)trace();render()}else counters()},1000);render();















