package app.a2box.client;
import android.app.*;import android.widget.Toast;import android.os.*;import android.content.*;import android.graphics.*;import android.view.*;import android.webkit.*;import android.hardware.Camera;import android.net.*;import android.util.Base64;import android.security.keystore.*;import javax.crypto.*;import javax.crypto.spec.*;import java.security.KeyStore;import java.io.*;import java.net.*;import java.util.concurrent.*;import java.util.*;import org.json.*;import com.google.zxing.*;import com.google.zxing.common.*;import com.google.zxing.qrcode.*;
public class Main extends Activity{
 WebView web;Camera cam;Dialog scanner;volatile boolean processing;final ExecutorService jobs=Executors.newFixedThreadPool(2), probes=Executors.newFixedThreadPool(2);String next;
 protected void onCreate(Bundle b){super.onCreate(b);getWindow().setStatusBarColor(Color.BLACK);getWindow().setNavigationBarColor(Color.BLACK);
 web=new WebView(this);web.setBackgroundColor(Color.BLACK);web.setOnApplyWindowInsetsListener((v,i)->{v.setPadding(i.getSystemWindowInsetLeft(),i.getSystemWindowInsetTop(),i.getSystemWindowInsetRight(),i.getSystemWindowInsetBottom());return i.consumeSystemWindowInsets();});setContentView(web);
 WebSettings s=web.getSettings();s.setJavaScriptEnabled(true);s.setAllowFileAccess(false);s.setAllowContentAccess(false);s.setBlockNetworkLoads(true);web.setWebChromeClient(new WebChromeClient());web.setWebViewClient(new WebViewClient(){public boolean shouldOverrideUrlLoading(WebView w,WebResourceRequest r){return true;}});
 web.addJavascriptInterface(new Bridge(),"A");web.loadUrl("file:///android_asset/index.html");}
 void js(String fn,String... args){StringJoiner j=new StringJoiner(",");for(String a:args)j.add(JSONObject.quote(a));runOnUiThread(()->web.evaluateJavascript(fn+"("+j+")",null));}
 void toast(String s){runOnUiThread(()->Toast.makeText(this,s,Toast.LENGTH_SHORT).show());}
 static String read(InputStream is)throws Exception{try(InputStream in=is;ByteArrayOutputStream out=new ByteArrayOutputStream()){byte[] b=new byte[8192];int n;while((n=in.read(b))>0){out.write(b,0,n);if(out.size()>4194304)throw new IOException();}return out.toString("UTF-8");}}
 SecretKey secret()throws Exception{KeyStore ks=KeyStore.getInstance("AndroidKeyStore");ks.load(null);if(ks.containsAlias("a2"))return (SecretKey)ks.getKey("a2",null);KeyGenerator kg=KeyGenerator.getInstance("AES","AndroidKeyStore");kg.init(new KeyGenParameterSpec.Builder("a2",3).setBlockModes("GCM").setEncryptionPaddings("NoPadding").build());return kg.generateKey();}
 class Bridge{
 @JavascriptInterface public void github(){runOnUiThread(()->{try{startActivity(new Intent(Intent.ACTION_VIEW,Uri.parse("https://github.com/a47555291-collab")));}catch(Exception e){toast("Browser unavailable");}});}
 @JavascriptInterface public boolean smsEnabled(){return getSharedPreferences("promo",0).getBoolean("enabled",false);}
 @JavascriptInterface public boolean smsGranted(){if(Build.VERSION.SDK_INT<27){String enabled=android.provider.Settings.Secure.getString(getContentResolver(),"enabled_notification_listeners");return enabled!=null&&enabled.contains(getPackageName()+"/");}return getSystemService(NotificationManager.class).isNotificationListenerAccessGranted(new ComponentName(Main.this,Promo.class));}
 @JavascriptInterface public void sms(boolean on){getSharedPreferences("promo",0).edit().putBoolean("enabled",on).apply();if(on&&!smsGranted())runOnUiThread(()->{try{startActivity(new Intent(android.provider.Settings.ACTION_NOTIFICATION_LISTENER_SETTINGS));}catch(Exception e){toast("Notification access unavailable");}});}

 private double measure(int port,int mode)throws Exception{
 boolean up=mode==1;int n=mode==2?1:up?1000000:3000000;
 URL url=new URL("https://speed.cloudflare.com/"+(up?"__up?":"__down?bytes="+n+"&")+"r="+UUID.randomUUID());
 HttpURLConnection h=(HttpURLConnection)url.openConnection(port>0?new java.net.Proxy(java.net.Proxy.Type.HTTP,new InetSocketAddress("127.0.0.1",port)):java.net.Proxy.NO_PROXY);
 h.setConnectTimeout(15000);h.setReadTimeout(60000);h.setUseCaches(false);h.setInstanceFollowRedirects(false);
 byte[] payload=new byte[up?n:0];if(up)new java.security.SecureRandom().nextBytes(payload);long start=System.nanoTime();
 try{if(up){h.setDoOutput(true);h.setRequestMethod("POST");h.setFixedLengthStreamingMode(n);h.setRequestProperty("Content-Type","application/octet-stream");try(OutputStream out=h.getOutputStream()){out.write(payload);}}
 int code=h.getResponseCode();if(code<200||code>=300)throw new IOException();
 int sum=0;long last=start;try(InputStream in=h.getInputStream()){byte[] buf=new byte[32768];int r;while((r=in.read(buf))!=-1){sum+=r;long now=System.nanoTime();if(mode==0&&now-last>220000000L){last=now;js("live10",Double.toString(sum*8000.0/(now-start)));}}}
 if(!up&&sum!=n)throw new IOException();if(mode==2)return (System.nanoTime()-start)/1000000.0;return n*8000.0/(System.nanoTime()-start);}finally{h.disconnect();}}
 @JavascriptInterface public void speed(){bench("");}
 @JavascriptInterface public void isolated(String raw){if(raw!=null&&!raw.isEmpty())bench(raw);}
 void bench(String raw){int original=Tunnel.http;long session=Tunnel.since;jobs.execute(()->{java.lang.Process temp=null;int port=original;try{
 if(!raw.isEmpty()){if(!Tunnel.current.isEmpty())throw new IOException();JSONObject cfg=new JSONObject(raw).getJSONObject("config");cfg.put("inbounds",new JSONArray().put(cfg.getJSONArray("inbounds").getJSONObject(0)));cfg.getJSONObject("routing").put("rules",new JSONArray());port=Tunnel.free();temp=Tunnel.core(Main.this,cfg,port);}

 measure(port,2);
 double[] p=new double[5];double jitter=0;
 for(int i=0;i<5;i++){if(original!=Tunnel.http||session!=Tunnel.since)throw new IOException();p[i]=measure(port,2);if(i>0)jitter+=Math.abs(p[i]-p[i-1])/4;}
 Arrays.sort(p);js("progress10","0",Double.toString(p[2]));js("sample11","ping",Double.toString(jitter));
 double[] results=new double[2];
 for(int m=0;m<2;m++){double[] rates=new double[3];for(int i=0;i<3;i++){
 if(original!=Tunnel.http||session!=Tunnel.since)throw new IOException();
 rates[i]=measure(port,m);if(original!=Tunnel.http||session!=Tunnel.since)throw new IOException();
 js("sample11",m==0?"down":"up",Double.toString(rates[i]));}
 Arrays.sort(rates);results[m]=rates[1];if(m==0)js("progress10",Double.toString(results[0]),Double.toString(p[2]));}
 js("speedDone",String.format(Locale.US,"↓ %.2f   ↑ %.2f Mbps",results[0],results[1]));}catch(Exception e){js("speedDone","Test incomplete");}finally{if(temp!=null)temp.destroyForcibly();}});}



 @JavascriptInterface public String load(){try{String v=getPreferences(0).getString("box","");if(v.isEmpty())return "{}";String[] p=v.split(":");Cipher c=Cipher.getInstance("AES/GCM/NoPadding");c.init(2,secret(),new GCMParameterSpec(128,Base64.decode(p[0],0)));return new String(c.doFinal(Base64.decode(p[1],0)),"UTF-8");}catch(Exception e){toast("Storage unavailable");return "{}";}}
 @JavascriptInterface public void save(String s){try{Cipher c=Cipher.getInstance("AES/GCM/NoPadding");c.init(1,secret());getPreferences(0).edit().putString("box",Base64.encodeToString(c.getIV(),2)+":"+Base64.encodeToString(c.doFinal(s.getBytes("UTF-8")),2)).apply();}catch(Exception e){toast("Save failed");}}
 @JavascriptInterface public String state(){try{long[] v=Tunnel.stats();return new JSONObject().put("id",Tunnel.current).put("mode",Tunnel.mode).put("msg",Tunnel.note).put("since",Tunnel.since).put("up",v[0]).put("down",v[1]).toString();}catch(Exception e){return "{}";}}
 @JavascriptInterface public String logs(){return new JSONArray(Tunnel.logs).toString();}
 @JavascriptInterface public void clear(){Tunnel.logs.clear();}
 @JavascriptInterface public void connect(String job){runOnUiThread(()->{try{if(Tunnel.running){startService(new Intent(Main.this,Tunnel.class).setAction("stop"));return;}next=job;Intent ask=VpnService.prepare(Main.this);if(ask!=null)startActivityForResult(ask,1);else launch();}catch(Exception e){toast("VPN permission required");}});}
 @JavascriptInterface public void ping(String id,String data){probes.execute(()->{String r=Tunnel.ping(Main.this,data);Tunnel.log("Test · "+r);js("pong",id,r);});}
 @JavascriptInterface public void fetch(String url,String fn){if(!url.startsWith("https://")||(!fn.equals("feed")&&!fn.equals("located")))return;jobs.execute(()->{try{HttpURLConnection h=(HttpURLConnection)new URL(url).openConnection();h.setConnectTimeout(10000);h.setReadTimeout(15000);h.setRequestProperty("User-Agent","A2Box/7 Android");String text=read(h.getInputStream());js(fn,url,text,h.getHeaderField("Subscription-Userinfo"));h.disconnect();}catch(Exception e){toast("HTTPS failed");}});}
 @JavascriptInterface public void google(){int port=Tunnel.http;if(port<=0)return;jobs.execute(()->{StringBuilder out=new StringBuilder();for(String url:new String[]{"https://gemini.google.com/","https://labs.google/fx/tools/flow","https://antigravity.google/","https://accounts.google.com/"}){
 try{URL u=new URL(url);out.append(u.getHost()+" · ");HttpURLConnection h=(HttpURLConnection)u.openConnection(new java.net.Proxy(java.net.Proxy.Type.HTTP,new InetSocketAddress("127.0.0.1",port)));h.setConnectTimeout(6000);h.setReadTimeout(6000);h.setInstanceFollowRedirects(false);out.append(h.getResponseCode()+"\n");h.disconnect();}catch(Exception e){out.append("Failed\n");}}js("report",out.toString());});}
 @JavascriptInterface public void locate(boolean exit){String id=Tunnel.current;int port=Tunnel.http;
 jobs.execute(()->{if(exit&&id.isEmpty())return;
 String val=geo(exit?port:0);
 if(!Tunnel.current.equals(id))return;
 if(val!=null)js("located",exit?"exit":"original",val);else{Tunnel.log("IP lookup failed");toast("IP unavailable");}});}
 @JavascriptInterface public String land(){try{return read(getAssets().open("land.json"));}catch(Exception e){return "[]";}}
 @JavascriptInterface public String apps(){JSONObject obj=new JSONObject();try{for(android.content.pm.ResolveInfo a:getPackageManager().queryIntentActivities(new Intent(Intent.ACTION_MAIN).addCategory(Intent.CATEGORY_LAUNCHER),0))if(!getPackageName().equals(a.activityInfo.packageName))obj.put(a.activityInfo.packageName,a.loadLabel(getPackageManager()).toString());}catch(Exception e){}return obj.toString();}
 @JavascriptInterface public void share(String raw){runOnUiThread(()->startActivity(Intent.createChooser(new Intent(Intent.ACTION_SEND).setType("text/plain").putExtra(Intent.EXTRA_TEXT,raw),"A2Box")));}
 @JavascriptInterface public void copy(String raw){runOnUiThread(()->{getSystemService(ClipboardManager.class).setPrimaryClip(ClipData.newPlainText("A2Box",raw));toast("Copied");});}
 @JavascriptInterface public void clipboard(){runOnUiThread(()->{ClipData d=getSystemService(ClipboardManager.class).getPrimaryClip();if(d!=null&&d.getItemCount()>0)js("ingest",d.getItemAt(0).coerceToText(Main.this).toString());else toast("Clipboard empty");});}
 @JavascriptInterface public void pick(boolean image){runOnUiThread(()->startActivityForResult(new Intent(Intent.ACTION_OPEN_DOCUMENT).setType(image?"image/*":"*/*").addCategory(Intent.CATEGORY_OPENABLE),image?2:3));}
 @JavascriptInterface public void scan(){runOnUiThread(()->{if(checkSelfPermission("android.permission.CAMERA")!=0)requestPermissions(new String[]{"android.permission.CAMERA"},4);else camera();});}
 @JavascriptInterface public String code(String raw){try{Map<EncodeHintType,Object> hints=new HashMap<>();hints.put(EncodeHintType.CHARACTER_SET,"UTF-8");BitMatrix m=new QRCodeWriter().encode(raw,BarcodeFormat.QR_CODE,600,600,hints);Bitmap b=Bitmap.createBitmap(600,600,Bitmap.Config.RGB_565);for(int y=0;y<600;y++)for(int x=0;x<600;x++)b.setPixel(x,y,m.get(x,y)?Color.BLACK:Color.WHITE);ByteArrayOutputStream out=new ByteArrayOutputStream();b.compress(Bitmap.CompressFormat.PNG,100,out);return Base64.encodeToString(out.toByteArray(),2);}catch(Exception e){return "";}}
 @JavascriptInterface public void close(){runOnUiThread(()->{if(Tunnel.running)stopService(new Intent(Main.this,Tunnel.class));finishAndRemoveTask();});}
 }
 String geo(int http){
 for(String u:new String[]{"https://ipwho.is/","https://ipapi.co/json/","https://www.cloudflare.com/cdn-cgi/trace"}){
 HttpURLConnection h=null;try{URL url=new URL(u);h=(HttpURLConnection)url.openConnection(http>0?new java.net.Proxy(java.net.Proxy.Type.HTTP,new InetSocketAddress("127.0.0.1",http)):java.net.Proxy.NO_PROXY);
 h.setConnectTimeout(4000);h.setReadTimeout(4500);h.setInstanceFollowRedirects(false);h.setUseCaches(false);h.setRequestProperty("User-Agent","A2Box Android/7");
 String body=read(h.getInputStream());if(u.contains("cloudflare.com")){String ip="",iso="";for(String line:body.split("\n")){if(line.startsWith("ip="))ip=line.substring(3).trim();if(line.startsWith("loc="))iso=line.substring(4).trim();}if(!iso.matches("[A-Z]{2}")||ip.isEmpty())continue;return new JSONObject().put("success",true).put("ip",ip).put("country_code",iso).put("country",new Locale("",iso).getDisplayCountry(Locale.ENGLISH)).put("estimated",true).toString();}JSONObject v=new JSONObject(body);if(!v.optBoolean("success",true)||v.optBoolean("error",false))continue;
 String code=v.getString("country_code");String country=v.has("country_name")?v.getString("country_name"):v.getString("country");
 return new JSONObject().put("success",true).put("ip",v.getString("ip")).put("country",country).put("country_code",code).put("latitude",v.getDouble("latitude")).put("longitude",v.getDouble("longitude")).toString();
 }catch(Exception ignored){}finally{if(h!=null)h.disconnect();}}
 return null;}
 boolean launching=false;
 void launch(){if(launching)return;launching=true;String data=next;
 jobs.execute(()->{try{if(new JSONObject(data).optBoolean("geo",false)){String before=geo(0);if(before!=null)js("located","original",before);}}catch(Exception ignored){}
 runOnUiThread(()->{launching=false;if(isFinishing()||isDestroyed())return;try{Tunnel.pending=data;startForegroundService(new Intent(this,Tunnel.class));}catch(Exception e){toast("Open A2Box to connect");}});});}
 protected void onActivityResult(int r,int result,Intent data){super.onActivityResult(r,result,data);if(result!=RESULT_OK)return;if(r==1){launch();return;}if(data==null||data.getData()==null)return;
 jobs.execute(()->{try{Uri uri=data.getData();if(r==3){js("ingest",read(getContentResolver().openInputStream(uri)));return;}BitmapFactory.Options opt=new BitmapFactory.Options();opt.inJustDecodeBounds=true;try(InputStream in=getContentResolver().openInputStream(uri)){BitmapFactory.decodeStream(in,null,opt);}opt.inJustDecodeBounds=false;opt.inSampleSize=1;while(Math.max(opt.outHeight,opt.outWidth)/opt.inSampleSize>2000)opt.inSampleSize*=2;
 try(InputStream in=getContentResolver().openInputStream(uri)){Bitmap b=BitmapFactory.decodeStream(in,null,opt);int w=b.getWidth(),h=b.getHeight();int[] px=new int[w*h];b.getPixels(px,0,w,0,0,w,h);js("ingest",decode(new RGBLuminanceSource(w,h,px)));}}catch(Exception e){toast("Cannot read QR / file");}});}
 String decode(LuminanceSource src)throws Exception{return new QRCodeReader().decode(new BinaryBitmap(new HybridBinarizer(src))).getText();}
 public void onRequestPermissionsResult(int code,String[] perms,int[] result){super.onRequestPermissionsResult(code,perms,result);if(code==4&&result.length>0&&result[0]==0)camera();}
 void camera(){scanner=new Dialog(this);SurfaceView view=new SurfaceView(this);scanner.setContentView(view);scanner.setOnDismissListener(d->release());view.getHolder().addCallback(new SurfaceHolder.Callback(){
 public void surfaceCreated(SurfaceHolder holder){try{cam=Camera.open();cam.setDisplayOrientation(90);cam.setPreviewDisplay(holder);Camera.Parameters p=cam.getParameters();if(p.getSupportedFocusModes().contains("continuous-picture")){p.setFocusMode("continuous-picture");cam.setParameters(p);}
 Camera.Size sz=p.getPreviewSize();cam.setPreviewCallback((data,c)->{if(processing)return;processing=true;byte[] frame=data.clone();jobs.execute(()->{try{String val=decode(new PlanarYUVLuminanceSource(frame,sz.width,sz.height,0,0,sz.width,sz.height,false));runOnUiThread(()->{if(scanner.isShowing()){scanner.dismiss();js("ingest",val);}});}catch(Exception ignored){}finally{processing=false;}});});cam.startPreview();}catch(Exception e){scanner.dismiss();toast("Camera unavailable");}}
 public void surfaceChanged(SurfaceHolder s,int a,int b,int c){}public void surfaceDestroyed(SurfaceHolder h){release();}});scanner.show();scanner.getWindow().setLayout(-1,-1);}
 void release(){if(cam!=null){cam.setPreviewCallback(null);cam.stopPreview();cam.release();cam=null;}}
 protected void onResume(){super.onResume();if(web!=null)web.evaluateJavascript("if(typeof render===\u0027function\u0027 && tab===4)render()",null);}
 protected void onDestroy(){jobs.shutdownNow();probes.shutdownNow();web.destroy();super.onDestroy();}
 protected void onPause(){web.evaluateJavascript("save()",null);if(scanner!=null)scanner.dismiss();super.onPause();}
 public void onBackPressed(){web.evaluateJavascript("if(tab===0&&document.getElementById('pop').hidden){true}else{back();false}",v->{if("true".equals(v))moveTaskToBack(true);});}
}












