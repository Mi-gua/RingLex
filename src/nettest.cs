using System;
using System.Linq;
using System.Net;
using System.Threading;
using System.Text;
using System.Reflection;
namespace Ring {
 class Config {
    public bool OnlyPrimary = false;
    public string Provider = "MyMemory", Key = "", Region = "", Endpoint = "", Model = "", Proxy = "", AppId = "";
 }
 class Test {
    static void Check(bool pass) { if (!pass) throw new Exception("Assertion"); }
    static void Main() {
        var cfg = new Config();
        var end = typeof(Providers).GetMethod("EndOfSegment", BindingFlags.NonPublic|BindingFlags.Static);
        string test = String.Concat(Enumerable.Repeat("Anne wanted to read a book about algorithms. The limit includes 中文标点符号。 😀", 50));
        for (int i=0;i<test.Length;) {
            int next=(int)end.Invoke(null, new object[] {test, i, 495});
            Check(next>i && Encoding.UTF8.GetByteCount(test.Substring(i,next-i))<=495 && !Char.IsHighSurrogate(test[next-1]));
            i=next;
        }
        Console.WriteLine("Split OK");
        var token=CancellationToken.None;
        bool cancelled = false;
        try { Providers.Translate("Hello", "en", "zh-CN", cfg, new CancellationToken(true)).GetAwaiter().GetResult(); }
        catch(OperationCanceledException) { cancelled=true; }
        Check(cancelled);
        Console.WriteLine("Cancel OK");
        cfg.Provider = "OpenAI";
        cfg.Model = "example";
        cfg.Key = "not-a-real-key";
        cfg.Endpoint = "http://example.org/v1";
        bool blocked=false;
        try { Providers.Translate("Hello", "en", "zh-CN", cfg, token).GetAwaiter().GetResult(); }
        catch(InvalidOperationException e) { blocked=e.Message.Contains("HTTPS"); }
        Check(blocked);
        Console.WriteLine("Block insecure API OK");
        cfg=new Config();
        ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
        Console.WriteLine("MyMemory EN-ZH "+Providers.Translate("Science is a way of thinking.", "en", "zh-CN", cfg,token).GetAwaiter().GetResult());
        Console.WriteLine("MyMemory ZH-EN "+Providers.Translate("科学是一种思维方式。", "zh-CN", "en", cfg,token).GetAwaiter().GetResult());
        Console.WriteLine("Long text "+Providers.Translate(test.Substring(0,530), "en", "zh-CN", cfg,token).GetAwaiter().GetResult());
        Console.WriteLine("Fetch dictionary "+Providers.Fetch("https://api.dictionaryapi.dev/api/v2/entries/en/hypothesis",cfg,token,100000).GetAwaiter().GetResult().Length);
    }
 }
}
