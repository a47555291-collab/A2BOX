package app.a2box.client;
import android.service.notification.*;
import android.provider.Telephony;
import android.app.Notification;
import java.util.Locale;
public class Promo extends NotificationListenerService {
 public void onNotificationPosted(StatusBarNotification item){
  if(!getSharedPreferences("promo",0).getBoolean("enabled",false))return;
  if(!item.getPackageName().equals(Telephony.Sms.getDefaultSmsPackage(this)))return;
  Notification n=item.getNotification();
  if((n.flags&Notification.FLAG_GROUP_SUMMARY)!=0||item.isOngoing())return;
  String text=String.valueOf(n.extras.getCharSequence(Notification.EXTRA_TEXT)).toLowerCase(Locale.ROOT);
  if(text.matches("(?s).*(رمز|کد ورود|تایید|تأیید|otp|verification|password|اعتبارسنجی|برداشت|واریز).*"))return;
  if(text.matches("(?s).*(تخفیف|حراج|فروش ویژه|جشنواره فروش|لغو ۱۱|لغو11|unsubscribe|discount|flash sale|special offer).*"))cancelNotification(item.getKey());
 }
}
