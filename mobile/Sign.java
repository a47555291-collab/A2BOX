import java.io.*;import java.security.*;import java.util.*;import java.security.cert.X509Certificate;import com.android.apksig.*;
class Sign{public static void main(String[] args)throws Exception{char[] pass=System.getenv("BOXKEY").toCharArray();var k=KeyStore.getInstance("PKCS12");try(var stream=new FileInputStream("release.p12")){k.load(stream,pass);}
var cfg=new ApkSigner.SignerConfig.Builder("A2BOX",(PrivateKey)k.getKey("box",pass),List.of((X509Certificate)k.getCertificate("box"))).build();
var apk=new File("../dist/A2Box-12-Android.apk");new ApkSigner.Builder(List.of(cfg)).setInputApk(new File("unsigned.apk")).setOutputApk(apk).setMinSdkVersion(26).setV1SigningEnabled(true).setV2SigningEnabled(true).setV3SigningEnabled(true).setV4SigningEnabled(false).build().sign();
var result=new ApkVerifier.Builder(apk).build().verify();System.out.println("Verified: "+result.isVerified()+" V2: "+result.isVerifiedUsingV2Scheme()+" V3: "+result.isVerifiedUsingV3Scheme());if(!result.isVerified())throw new Exception(result.getErrors().toString());}}




