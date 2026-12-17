using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Drawing;
namespace Ring{
 internal class TrayTest{
  [STAThread]static void Main(){
    Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
    Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
    Store.Folder=Path.Combine(Environment.CurrentDirectory,"testtray");
    using(var r=new Reader()){r.Start(true);r.Trial();Application.Run();}
  }
 }
 internal partial class Reader{
  public async void Trial(){
    try{
      Console.WriteLine("started in tray "+(!Visible)+" "+failed);
      if(Visible||failed!="")throw new Exception("Hotkey conflict");
      await Task.Delay(1200);
      var proc=Process.GetCurrentProcess();proc.Refresh();
      double t=proc.TotalProcessorTime.TotalMilliseconds;
      await Task.Delay(10000);proc.Refresh();
      Console.WriteLine("idle in 10s process CPU time ms {0}, private MB {1:N1}, WS MB {2:N1}",proc.TotalProcessorTime.TotalMilliseconds-t,proc.PrivateMemorySize64/1048576.0,proc.WorkingSet64/1048576.0);
      Opacity=0;Native.PostMessage(Handle,0x312,new IntPtr(103),IntPtr.Zero);
      await Task.Delay(160);if(!Visible||!input.Focused)throw new Exception("quick input");
      Query("abstract");if(!compact||!word.Equals("abstract"))throw new Exception("local lookup");
      Settings();Back();EditOriginal();if(!editor.Visible)throw new Exception("edit");
      Dismiss();Console.WriteLine("quick input, settings navigation and tray dismiss OK");
      for(int j=0;j<50;j++){var z=Lexicon.Lookup("robust");if(z==null)throw new Exception("lookup");}
      await Task.Delay(500);proc.Refresh();Console.WriteLine("after local lookups Private MB {0:N1}, WS MB {1:N1}",proc.PrivateMemorySize64/1048576.0,proc.WorkingSet64/1048576.0);
    }catch(Exception e){Console.WriteLine(e);Environment.ExitCode=1;}
    finally{ExitApp();}
  }
 }
}
