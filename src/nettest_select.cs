using System;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Windows.Automation;
namespace Ring {
  class TestUI {
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    static async Task<string> Selected(Form form, Control control) {
        if (GetForegroundWindow()==form.Handle) return await Selection.Read(form.Handle);
        var hwnd=form.Handle;
        var target=control.Handle;
        return await Task.Run(() => {
            var method=typeof(Selection).GetMethod("SelectedText",BindingFlags.Static|BindingFlags.NonPublic);
            var result=method.Invoke(null,new object[] {hwnd,AutomationElement.FromHandle(target)});
            var value=(string)result.GetType().GetField("Value").GetValue(result);
            var error=(string)result.GetType().GetField("Error").GetValue(result);
            if (error!=null) throw new InvalidOperationException(error);
            if (String.IsNullOrWhiteSpace(value)) throw new InvalidOperationException("no selection");
            return value;
        });
    }
    [STAThread] static void Main() {
      using (var f=new Form { Text="Ring · 选区自测", Width=250, Height=100, Opacity=0.02, ShowInTaskbar=false, FormBorderStyle=FormBorderStyle.None })
      using (var edit=new RichTextBox { Text="000 hello ABC sample 000", Dock=DockStyle.Fill })
      using (var pass=new TextBox { PasswordChar='*', Text="sample", Dock=DockStyle.Top }) {
         f.Controls.Add(edit); f.Controls.Add(pass);
         f.Shown+=async (s,e) => {
             try {
                edit.Focus(); edit.Select(4,9);
                await Task.Delay(80);
                Console.WriteLine("Own window foreground: "+(GetForegroundWindow()==f.Handle));
                if (!f.ContainsFocus || !edit.Focused) throw new Exception("did not get focus");
                if (GetForegroundWindow()!=f.Handle){
                    bool refused=false;
                    try { await Selection.Read(f.Handle); } catch(InvalidOperationException){refused=true;}
                    if(!refused) throw new Exception("Foreground guard failure");
                    Console.WriteLine("Foreground guard OK");
                }
                string value=await Selected(f,edit);
                if (value!="hello ABC") throw new Exception("wrong selection");
                Console.WriteLine("Own RichTextBox selection OK");
                edit.Select(0,0);
                bool blocked=false;
                try { await Selected(f,edit); } catch(InvalidOperationException) {blocked=true;}
                if (!blocked)throw new Exception("Empty range accepted");
                Console.WriteLine("Empty range OK");
                pass.Focus(); pass.SelectAll(); blocked=false;
                try { await Selected(f,pass); } catch(InvalidOperationException ex) {blocked=ex.Message.Contains("密码");}
                if (!blocked)throw new Exception("Password not blocked");
                Console.WriteLine("Password guard OK");
             } catch(Exception x) { Console.WriteLine(x); Environment.ExitCode=1; }
             finally { f.Close(); }
         };
         Application.Run(f);
      }
    }
  }
}
