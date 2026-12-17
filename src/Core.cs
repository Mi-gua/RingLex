using System;
using System.Net;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using System.IO;
using System.Speech.Synthesis;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System.Reflection;
[assembly:AssemblyTitle("戒语 · RingLex")]
[assembly:AssemblyProduct("RingLex")]
[assembly:AssemblyVersion("1.0.0.0")]
[assembly:AssemblyFileVersion("1.0.0.0")]
[assembly:AssemblyInformationalVersion("1.0")]
namespace Ring {
 internal class Config {
  public string Provider="MyMemory",Key="",Region="",Endpoint="",Model="",Proxy="",AppId="";
  public int Cap=0;
  public bool OnlyPrimary=false;
 }
 internal class Preferences {
  public static readonly string[] Ids={"MyMemory","Google","NiuTrans","Azure","Baidu","DeepL","GoogleCloud","OpenAI","Offline"};
  public static readonly string[] Names={"MyMemory   ·   免 Key","Google 网页   ·   免 Key","小牛翻译","Microsoft Azure","百度翻译","DeepL","Google Cloud","OpenAI 兼容接口","仅离线词典"};
  public static int Index(string id){return Array.IndexOf(Ids,id=="Auto"?"MyMemory":id);}
  public static string Label(string id){return id=="Auto"?"MyMemory":id=="NiuTrans"?"小牛翻译":id;}
  public bool Fallback(){return (Active=="Auto"||Active=="MyMemory")&&!Get(Active).OnlyPrimary;}
  public string Active="MyMemory";
  public Dictionary<string,Config> Sources=new Dictionary<string,Config>();
  public bool Gesture=true, AutoRead=false, UseAudio=true, Merge=true;
  public string[] Keys={"Alt+Q","Alt+W","Alt+E"};
  public Config Get(string id){
   Config c;if(!Sources.TryGetValue(id,out c)) Sources[id]=c=new Config{Provider=id};
   return c;
  }
  public Preferences Clone(){var js=new JavaScriptSerializer();return js.Deserialize<Preferences>(js.Serialize(this));}
 }
 internal class Store {
  public static string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"RingLex");
  public static T Load<T>(string name) where T:new(){
   try {
    string path=Path.Combine(Folder,name);
    if(!File.Exists(path))return new T();
    var data=ProtectedData.Unprotect(File.ReadAllBytes(path),null,DataProtectionScope.CurrentUser);
    return new JavaScriptSerializer{MaxJsonLength=16777216}.Deserialize<T>(Encoding.UTF8.GetString(data));
   } catch {return new T();}
  }
  public static void Save(string name,object obj){
   var js=new JavaScriptSerializer{MaxJsonLength=16777216};
   var data=ProtectedData.Protect(Encoding.UTF8.GetBytes(js.Serialize(obj)),null,DataProtectionScope.CurrentUser);
   Directory.CreateDirectory(Folder);
   var path=Path.Combine(Folder,name);var tmp=path+".tmp";
   File.WriteAllBytes(tmp,data);
   if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
  }
  static Dictionary<string,int> counts;
  static string Period(string id){return id+"-"+DateTime.Now.ToString(id=="MyMemory"||id=="Auto"||id=="Google"?"yyyyMMdd":"yyyyMM");}
  public static int Count(string id) {
   if(counts==null)counts=Load<Dictionary<string,int>>("usage.dat");
   int c;counts.TryGetValue(Period(id),out c);return c;
  }
  public static void Reserve(Config cfg,string q){
   var next=(long)Count(cfg.Provider)+q.Length;
   if(cfg.Cap>0&&next>cfg.Cap)throw new InvalidOperationException("已到本机设定的字符上限，请在设置中查看用量或切换翻译源。");
   counts[Period(cfg.Provider)]=(int)Math.Min(int.MaxValue,next);
   try{Save("usage.dat",counts);}catch{if(cfg.Cap>0)throw new InvalidOperationException("无法保存用量，已暂停请求。请检查本地存储权限。");}
  }
 }
 internal static class TextTools {
  public static string Clean(string text,bool join){
   string q=text.Trim().Replace("\r\n","\n").Replace('\r','\n').Replace("\u00ad","").Replace("ﬁ","fi").Replace("ﬂ","fl");
   if(!join || q.IndexOf('\n')<0)return q;
   q=Regex.Replace(q,@"(?<=[A-Za-z])-[ \t]*\n[ \t]*(?=[a-z])","");
   q=Regex.Replace(q,@"[ \t]*\n[ \t]*","\n");
   return Regex.Replace(q,@"(?<=[^\n])\n(?!\n)"," ");
  }
  public static bool IsEnglish(string q){return Regex.Matches(q,@"[\u3400-\u9fff]").Count*2<=Regex.Matches(q,"[A-Za-z]").Count;}
  public static bool Single(string q){return q.Length<95&&Regex.IsMatch(q,@"^[A-Za-z][A-Za-z'\-’]+[.,!?;:]?$");}
  public static string Lines(string s){return s.Replace("\r\n","\n").Replace("\n","\r\n");}
  public static string Fingerprint(string s){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(s))).Replace("-","");}
  public static readonly Dictionary<string,string> Cache=new Dictionary<string,string>();
  public static async Task<string> Translate(string q,Config cfg,CancellationToken ct) {
#if RINGTEST
    if(q!="The model is accurate.")throw new InvalidOperationException("Unexpected test input blocked");
#endif
    if(cfg.Provider=="Offline")throw new InvalidOperationException("已开启离线模式，词典中没有此词条。段落翻译需要在设置中选择在线来源。");
    bool en=IsEnglish(q);
    string k=Fingerprint(String.Join("|",cfg.Provider,cfg.Model,cfg.Endpoint,cfg.OnlyPrimary.ToString(),q));string result;
    if(Cache.TryGetValue(k,out result))return result;
    if(q.Length>30000)throw new InvalidOperationException("每次最多翻译 30,000 个字符，请减小选区。");
    if(cfg.Provider=="NiuTrans"&&String.IsNullOrWhiteSpace(cfg.Key))throw new InvalidOperationException("请在设置中填写小牛翻译的 API 密钥。");
    Store.Reserve(cfg,q);
    result=await Providers.Translate(q,en?"en":"zh-CN",en?"zh-CN":"en",cfg,ct);
    ct.ThrowIfCancellationRequested();
    if(Cache.Count>=80)Cache.Clear();
    Cache[k]=result;
    return result;
  }
 }
 internal sealed class Voice : IDisposable {
  [DllImport("winmm.dll",CharSet=CharSet.Unicode)]static extern int mciSendString(string command,StringBuilder result,int len,IntPtr handle);
  SpeechSynthesizer speech;CancellationTokenSource source;
  bool media;
  public void Stop(){
   if(source!=null){source.Cancel();source.Dispose();source=null;}
   if(speech!=null){try{speech.SpeakAsyncCancelAll();}catch{}}
   if(media){mciSendString("close ringSound",null,0,IntPtr.Zero);media=false;}
  }
  public void Dispose(){Stop();if(speech!=null)speech.Dispose();}
  internal static async Task<string> Audio(string word,string accent,Config cfg,CancellationToken ct){
   if(!Regex.IsMatch(word,@"^[a-zA-Z\-']{1,70}$"))return null;
   word=word.ToLowerInvariant();
   var dir=Path.Combine(Store.Folder,"Audio");
   string stem=Path.Combine(dir,TextTools.Fingerprint(word+accent).Substring(0,30));
   foreach(string ext in new[]{".mp3",".wav"})if(File.Exists(stem+ext))return stem+ext;
   if(cfg.Provider=="Offline")return null;
   string url="https://dict.youdao.com/dictvoice?audio="+Uri.EscapeDataString(word)+"&type="+(accent=="uk"?"1":"2");
   var data=await Providers.Fetch(url,cfg,ct,1048576);
   ct.ThrowIfCancellationRequested();
   if(data.Length<256)return null;
   bool wave=Encoding.ASCII.GetString(data,0,4)=="RIFF"&&Encoding.ASCII.GetString(data,8,4)=="WAVE";
   if(!wave&&!((data[0]==255&&(data[1]&224)==224)||(data[0]==73&&data[1]==68&&data[2]==51)))return null;
   Directory.CreateDirectory(dir);
   string name=stem+(wave?".wav":".mp3");
   File.WriteAllBytes(name,data);
   return name;
  }
  public async Task Say(string text,string accent,bool slow,bool online,Config cfg,Action<string> msg){
    Stop();source=new CancellationTokenSource();var ct=source.Token;
    if(online&&!slow) {
      msg("正在查找发音…");
      try {
        string file=await Audio(text,accent,cfg,ct);
        if(ct.IsCancellationRequested)return;
        if(file!=null){
         media=mciSendString("open \""+file+"\" type "+(file.EndsWith(".wav")?"waveaudio":"mpegvideo")+" alias ringSound",null,0,IntPtr.Zero)==0;
         if(media&&mciSendString("play ringSound",null,0,IntPtr.Zero)==0){msg((accent=="uk"?"英音":"美音")+" · 有道词典");return;}
        }
      } catch(Exception) {}
    }
    if(ct.IsCancellationRequested)return;
    try {
     if(speech==null)speech=new SpeechSynthesizer();
     bool english=TextTools.IsEnglish(text);
     var voices=speech.GetInstalledVoices().Where(x=>x.Enabled&&x.VoiceInfo.Culture.TwoLetterISOLanguageName==(english?"en":"zh")).Select(x=>x.VoiceInfo).ToArray();
     if(voices.Length==0){msg("未安装匹配语言的系统语音");return;}
     var chosen=voices.FirstOrDefault(v=>v.Culture.Name==(accent=="uk"?"en-GB":"en-US"))??voices[0];
     speech.SelectVoice(chosen.Name);speech.Rate=slow?-4:0;
     speech.SpeakAsync(text);
     msg((english&&accent=="uk"&&chosen.Culture.Name!="en-GB"?"英音不可用，改用":"")+(slow?"慢速 · ":"系统语音 · ")+chosen.Culture.Name);
    } catch {msg("暂时无法播放，请检查系统语音");}
  }
 }
 internal static class App {
  [STAThread] public static void Main(string[] args){
   bool created;
   using(var gate=new Mutex(true,@"Local\RingLex_Tray_26",out created)){
    if(!created){Native.PostMessage(new IntPtr(0xffff),Native.Wake,IntPtr.Zero,IntPtr.Zero);return;}
    Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
    ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
    Application.ThreadException+=(o,e)=>MessageBox.Show("本次操作未完成。"+e.Exception.GetType().Name,"戒语",MessageBoxButtons.OK,MessageBoxIcon.Warning);
    using(var main=new Reader()){
     main.Start(args.Contains("--tray")||args.Contains("--ring"));
     Application.Run();
    }
    gate.ReleaseMutex();
   }
  }
 }
}
