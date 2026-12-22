using System.Windows;
using System.Windows.Documents;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Globalization;
using System.Text;
partial class Box{
 static readonly HashSet<string> icons=typeof(Box).Assembly.GetManifestResourceNames().ToHashSet();
 TextBlock NameLabel(string label){
 var block=L("");block.TextWrapping=TextWrapping.NoWrap;block.TextTrimming=TextTrimming.CharacterEllipsis;block.MaxWidth=240;
 var parts=StringInfo.GetTextElementEnumerator(label);var plain=new StringBuilder();
 void Flush(){if(plain.Length>0){block.Inlines.Add(new Run(plain.ToString()));plain.Clear();}}
 while(parts.MoveNext()){
 var part=parts.GetTextElement();
 if(part.Length==1&&part[0]<128){plain.Append(part);continue;}
 var key="emoji."+string.Join("-",part.EnumerateRunes().Select(c=>c.Value.ToString("x")))+".png";
 if(!icons.Contains(key))key=key.Replace("-fe0f","");
 if(!icons.Contains(key)){plain.Append(part);continue;}
 Flush();using var stream=typeof(Box).Assembly.GetManifestResourceStream(key);
 var b=new BitmapImage();b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;b.StreamSource=stream;b.EndInit();b.Freeze();
 block.Inlines.Add(new InlineUIContainer(new Image{Source=b,Width=18,Height=18,Margin=new Thickness(1,0,2,0)}){BaselineAlignment=BaselineAlignment.Center});}
 Flush();return block;}
}
