using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using System.IO;
using System.Text;
namespace Ring {
  class LocalTests {
    static void Check(bool pass) { if (!pass) throw new Exception("Assertion"); }
    static void Main() {
      try {
        Run("v1",false); Run("v1/chat/completions",false); Run("v1",true);
        Console.WriteLine("OpenAI compatible loopback, POST headers, path, JSON and in-flight cancellation OK");
      } catch(Exception ex) { Console.WriteLine(ex.Message); Environment.ExitCode=1; }
    }
    static void Run(string path, bool cancel) {
      var server = new TcpListener(IPAddress.Loopback,0);
      server.Start();
      try {
        var source = new CancellationTokenSource(8000);
        var cfg = new Config {Provider="OpenAI", Model="sample-model", Endpoint="http://127.0.0.1:" + ((IPEndPoint)server.LocalEndpoint).Port + "/" + path, Key="dummy"};
        var result = Providers.Translate("word", "en", "zh-CN", cfg, source.Token);
        var wait = server.AcceptTcpClientAsync();
        Check(wait.Wait(2500));
        using (var client=wait.Result)
        using (var stream=client.GetStream()) {
          stream.ReadTimeout = 2500;
          var reader=new StreamReader(stream, Encoding.UTF8);
          Check(reader.ReadLine().StartsWith("POST /v1/chat/completions "));
          string line; bool auth=false; int size=0;
          while(!String.IsNullOrEmpty(line=reader.ReadLine())) {
            if (line=="Authorization: Bearer dummy") auth=true;
            if (line.StartsWith("Content-Length: ")) size=int.Parse(line.Substring(16));
          }
          Check(size>0 && auth);
          var chars = new char[size];
          Check(reader.ReadBlock(chars,0,size)==size);
          var data=new string(chars);
          Check(data.Contains("word") && data.Contains("sample-model") && !data.Contains("dummy"));
          if (cancel) {
             source.Cancel();
             try { result.GetAwaiter().GetResult();throw new Exception("cancel not honored"); }
             catch(OperationCanceledException) { }
          } else {
            var text="{\"choices\":[{\"message\":{\"content\":\"单词\"}}]}";
            var response=Encoding.UTF8.GetBytes("HTTP/1.1 200 OK\r\nConnection: close\r\nContent-Length: "+Encoding.UTF8.GetByteCount(text)+"\r\n\r\n"+text);
            stream.Write(response,0,response.Length);
            Check(result.GetAwaiter().GetResult()=="单词");
          }
        }
      } finally {server.Stop();}
    }
  }
}
