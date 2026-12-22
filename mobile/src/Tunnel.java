package app.a2box.client;
import android.app.*;import android.os.*;import java.lang.Process;import android.net.*;import android.content.*;import org.json.*;import java.io.*;import java.net.*;import java.util.*;import java.util.concurrent.*;import java.nio.charset.StandardCharsets;import org.amnezia.awg.hevtunnel.TProxyService;import static org.amnezia.awg.GoBackend.*;import static com.wireguard.android.backend.GoBackend.*;
public class Tunnel extends VpnService{
 static volatile int http=0;static volatile String mode="";static volatile String current="",note="",pending="";static volatile long since=0;static volatile boolean running=false;
 static final List<String> logs=new CopyOnWriteArrayList<>();
 static void log(String s){note=s;logs.add(0,new java.text.SimpleDateFormat("HH:mm:ss",Locale.US).format(new Date())+"  "+s);if(logs.size()>100)logs.remove(logs.size()-1);}
 static int free()throws Exception{try(ServerSocket s=new ServerSocket(0,1,InetAddress.getByName("127.0.0.1"))){return s.getLocalPort();}}
 static synchronized void assets(Context c)throws Exception{File f=new File(c.getFilesDir(),"geosite.dat");if(f.exists()&&f.length()==11860592L)return;try(InputStream in=c.getAssets().open("geosite.dat");OutputStream out=new FileOutputStream(f)){byte[] b=new byte[32768];int n;while((n=in.read(b))>0)out.write(b,0,n);}}
 static Process core(Context c,JSONObject cfg,int port)throws Exception{
 assets(c);cfg.getJSONArray("inbounds").getJSONObject(0).put("port",port);
 ProcessBuilder pb=new ProcessBuilder(c.getApplicationInfo().nativeLibraryDir+"/libxray.so","run","-format","json","-c","stdin:");pb.directory(c.getFilesDir());pb.environment().put("XRAY_LOCATION_ASSET",c.getFilesDir().toString());pb.redirectErrorStream(true);
 Process p=pb.start();new Thread(()->{try(InputStream in=p.getInputStream()){byte[] b=new byte[1024];while(in.read(b)!=-1){}}catch(Exception ignored){}}).start();
 try{try(OutputStream out=p.getOutputStream()){out.write(cfg.toString().getBytes(StandardCharsets.UTF_8));}
 for(int i=0;i<60;i++){if(!p.isAlive())throw new IOException("Xray config");try(Socket s=new Socket("127.0.0.1",port)){return p;}catch(IOException e){Thread.sleep(75);}}throw new SocketTimeoutException();}catch(Exception e){p.destroyForcibly();throw e;}}
 static String ping(Context c,String raw){return probe(c,raw);}
 static String probe(Context c,String raw){Process p=null;
 try{JSONObject req=new JSONObject(raw);if(!req.has("config")){long t=System.nanoTime();boolean ok=InetAddress.getByName(req.getString("host")).isReachable(4000);return ok?(System.nanoTime()-t)/1000000+" ms":"Timeout";}
 int port=free();JSONObject cfg=req.getJSONObject("config");
 cfg.put("inbounds",new JSONArray().put(cfg.getJSONArray("inbounds").getJSONObject(0)));
 cfg.getJSONObject("routing").put("rules",new JSONArray());
 p=core(c,cfg,port);
 String preferred=req.optString("check","Auto");
 java.net.Proxy proxy=new java.net.Proxy(java.net.Proxy.Type.HTTP,new InetSocketAddress("127.0.0.1",port));
 String failure="No response";
 List<String> targets=new ArrayList<>(Arrays.asList("https://www.google.com/generate_204","https://www.gstatic.com/generate_204","https://www.cloudflare.com/cdn-cgi/trace","https://www.msftconnecttest.com/connecttest.txt"));int idx=Arrays.asList("Google","Gstatic","Cloudflare","Microsoft").indexOf(preferred);if(idx>=0)targets.add(0,targets.remove(idx));for(String url:targets){
 String label=url.contains("msft")?"Microsoft":url.contains("gstatic")?"Gstatic":url.contains("cloudflare")?"Cloudflare":"Google";
 
 if(label.equals("Microsoft")){try{long start=System.nanoTime();try(Socket sock=new Socket("127.0.0.1",port)){sock.setSoTimeout(6000);sock.getOutputStream().write("GET http://www.msftconnecttest.com/connecttest.txt HTTP/1.1\r\nHost: www.msftconnecttest.com\r\nConnection: close\r\n\r\n".getBytes("US-ASCII"));BufferedReader in=new BufferedReader(new InputStreamReader(sock.getInputStream(),"US-ASCII"));String status=in.readLine();if(status==null||!status.contains(" 200 "))continue;String line;while((line=in.readLine())!=null&&!line.isEmpty()){}if("Microsoft Connect Test".equals(in.readLine()))return ""+Math.max(1,(System.nanoTime()-start)/1000000)+" ms";}}catch(Exception ignored){}continue;}
 long best=Long.MAX_VALUE;String results="";
 for(int i=0;i<2;i++){
 HttpURLConnection h=null;try{URL target=new URL(url);h=(HttpURLConnection)target.openConnection(proxy);h.setConnectTimeout(6500);h.setReadTimeout(4800);h.setInstanceFollowRedirects(false);h.setUseCaches(false);
 long t=System.nanoTime();int r=h.getResponseCode();if(label.equals("Cloudflare")?r!=200:r!=204)throw new IOException();
 ByteArrayOutputStream data=new ByteArrayOutputStream();int size=0;try(InputStream body=h.getInputStream()){byte[] b=new byte[2048];int n;while((n=body.read(b))!=-1){data.write(b,0,n);size+=n;if(size>131072)throw new IOException();}}
 
 if(label.equals("Cloudflare")&&!data.toString("UTF-8").contains("ip="))throw new IOException();long sample=Math.max(1,(System.nanoTime()-t)/1000000);best=Math.min(best,sample);results+=sample+" ms ";h=null;
 }catch(SocketTimeoutException e){failure="Timeout";results+="Timeout ";if("Auto".equals(preferred))break;}catch(Exception ignored){results+=ignored.getClass().getSimpleName()+" ";}finally{if(h!=null)h.disconnect();}}
 log(label+" • "+results);if(best!=Long.MAX_VALUE)return best+" ms";}
 try(Socket sock=new Socket("127.0.0.1",port)){sock.setSoTimeout(5000);long start=System.nanoTime();sock.getOutputStream().write("GET http://connectivitycheck.gstatic.com/generate_204 HTTP/1.1\r\nHost: connectivitycheck.gstatic.com\r\nConnection: close\r\n\r\n".getBytes("US-ASCII"));String line=new BufferedReader(new InputStreamReader(sock.getInputStream())).readLine();if(line!=null&&line.contains(" 204 "))return Math.max(1,(System.nanoTime()-start)/1000000)+" ms";}catch(Exception ignored){}return failure;
 }catch(Exception e){return "Config error";}finally{if(p!=null)p.destroyForcibly();}}
 final ExecutorService queue=Executors.newSingleThreadExecutor();
 Process x;ParcelFileDescriptor tun;boolean aw,hev;int handle=-1;
 public int onStartCommand(Intent intent,int flags,int id){
 if(intent==null||"stop".equals(intent.getAction())){queue.execute(()->{end();stopSelf(id);});return START_NOT_STICKY;}
 NotificationManager nm=getSystemService(NotificationManager.class);nm.createNotificationChannel(new NotificationChannel("vpn","VPN",2));
 PendingIntent open=PendingIntent.getActivity(this,0,new Intent(this,Main.class),PendingIntent.FLAG_IMMUTABLE);
 PendingIntent stop=PendingIntent.getService(this,1,new Intent(this,Tunnel.class).setAction("stop"),PendingIntent.FLAG_IMMUTABLE);
 startForeground(9,new Notification.Builder(this,"vpn").setSmallIcon(getApplicationInfo().icon).setContentTitle("A2Box").setContentText("VPN service").setContentIntent(open).addAction(0,"Disconnect",stop).setOngoing(true).build());
 String job=pending;pending="";queue.execute(()->{try{end();log("Starting…");start(new JSONObject(job));}catch(Throwable e){end();log("Start failed · "+e.getClass().getSimpleName());stopSelf(id);}});return START_NOT_STICKY;}
 void start(JSONObject j)throws Exception{
 Builder b=new Builder().setSession("A2Box").setMtu(1350);JSONArray apps=j.optJSONArray("apps");
 if(apps!=null&&apps.length()>0&&j.optBoolean("only")){for(int i=0;i<apps.length();i++)b.addAllowedApplication(apps.getString(i));}
 else{if(j.has("config"))b.addDisallowedApplication(getPackageName());if(apps!=null)for(int i=0;i<apps.length();i++)b.addDisallowedApplication(apps.getString(i));}
 if(j.has("config")){
 int port=free();JSONObject cfg=j.getJSONObject("config");int socks=free();while(socks==port)socks=free();
 cfg.getJSONArray("inbounds").getJSONObject(1).put("port",socks);
 x=core(this,cfg,port);http=port;
 if(j.optBoolean("tun",true)){
 b.addAddress("10.77.0.1",30).addAddress("fd77:44::1",126).addRoute("0.0.0.0",0).addRoute("::",0).addDnsServer(j.optString("dns","1.1.1.1"));
 tun=b.establish();if(tun==null)throw new IOException();
 File f=new File(getFilesDir(),"hev.yml");try(FileWriter out=new FileWriter(f)){out.write("tunnel:\n  mtu: 1350\nsocks5:\n  address: '127.0.0.1'\n  port: "+socks+"\n  udp: 'udp'\nmisc:\n  log-level: warn\n");}
 TProxyService.TProxyStartService(f.toString(),tun.getFd());hev=true;log("Xray · TUN");}
 else log("Local HTTP 127.0.0.1:"+port);
 Process proc=x;new Thread(()->{try{proc.waitFor();if(x==proc)queue.execute(()->{if(x==proc){end();log("Xray stopped");stopSelf();}});}catch(Exception ignored){}}).start();}
 else{aw=j.getString("kind").equals("AmneziaWG");StringBuilder u=new StringBuilder();boolean peer=false;
 for(String row:j.getString("raw").split("\n")){row=row.split("#",2)[0].trim();if(row.isEmpty()||row.equalsIgnoreCase("[Interface]"))continue;if(row.equalsIgnoreCase("[Peer]")){if(!peer)u.append("replace_peers=true\n");peer=true;continue;}
 String[] kv=row.split("=",2);if(kv.length!=2)throw new IOException();String key=kv[0].trim().toLowerCase(Locale.US),val=kv[1].trim();
 if(key.equals("dns")){for(String item:val.split(","))if(item.trim().matches("[0-9A-Fa-f:.]+"))b.addDnsServer(item.trim());continue;}
 if(key.equals("mtu")){b.setMtu(Integer.parseInt(val));continue;}
 if(key.equals("address")||key.equals("allowedips")){if(peer)u.append("replace_allowed_ips=true\n");for(String item:val.split(",")){String[] parts=item.trim().split("/");int n=parts.length<2?(parts[0].contains(":")?128:32):Integer.parseInt(parts[1]);if(peer){b.addRoute(parts[0],n);u.append("allowed_ip="+parts[0]+"/"+n+"\n");}else b.addAddress(parts[0],n);}continue;}
 if(key.endsWith("key")){key=key.replace("key","_key");byte[] bytes=android.util.Base64.decode(val,0);if(bytes.length!=32)throw new IOException();StringBuilder hex=new StringBuilder();for(byte v:bytes)hex.append(String.format(Locale.US,"%02x",v&255));val=hex.toString();}
 else if(key.equals("endpoint")){int cut=val.lastIndexOf(':');String ip=InetAddress.getByName(val.substring(0,cut)).getHostAddress();val=(ip.contains(":")?"["+ip+"]":ip)+val.substring(cut);}
 else if(key.equals("persistentkeepalive"))key="persistent_keepalive_interval";else if(key.equals("listenport"))key="listen_port";else if(!aw||!key.matches("jc|jmin|jmax|[his][1-5]"))throw new IOException();
 u.append(key+"="+val+"\n");}
 if(!peer)throw new IOException();tun=b.establish();if(tun==null)throw new IOException();
 handle=aw?awgTurnOn("a2box",tun.detachFd(),u.toString(),getFilesDir().toString()):wgTurnOn("a2box",tun.detachFd(),u.toString());
 if(handle<0)throw new IOException();protect(aw?awgGetSocketV4(handle):wgGetSocketV4(handle));protect(aw?awgGetSocketV6(handle):wgGetSocketV6(handle));log(j.getString("kind")+" · adapter active");}
 mode=note;current=j.getString("id");since=System.currentTimeMillis();running=true;instance=this;}
 static Tunnel instance;
 static synchronized long[] stats(){Tunnel v=instance;if(v!=null&&running)try{if(v.hev){long[] s=TProxyService.TProxyGetStats();return new long[]{s[1],s[3]};}if(v.handle>=0){String cfg=v.aw?awgGetConfig(v.handle):wgGetConfig(v.handle);long[] out=new long[2];for(String l:cfg.split("\n"))if(l.startsWith("tx_bytes=")||l.startsWith("rx_bytes="))out[l.startsWith("tx")?0:1]+=Long.parseLong(l.split("=")[1]);return out;}}catch(Throwable ignored){}return new long[]{0,0};}
 void end(){synchronized(Tunnel.class){instance=null;running=false;http=0;mode="";current="";if(hev){TProxyService.TProxyStopService();hev=false;}if(handle>=0){if(aw)awgTurnOff(handle);else wgTurnOff(handle);handle=-1;}}
 if(tun!=null)try{tun.close();}catch(Exception ignored){}tun=null;if(x!=null){Process old=x;x=null;old.destroyForcibly();}log("Disconnected");}
 public void onRevoke(){queue.execute(()->{end();stopSelf();});}
 public void onDestroy(){queue.execute(this::end);queue.shutdown();super.onDestroy();}
}









