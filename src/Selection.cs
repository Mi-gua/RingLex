using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Automation;
using System.Windows.Forms;

namespace Ring {
    internal static class Selection {
        const string Missing = "没有读到选中文字。请重新划词，或用截图翻译。";
        const string Changed = "焦点已经改变，请重新选中文字。";
        const string ClipboardBusy = "剪贴板正忙或包含复杂内容，请使用截图翻译。";
        const int MaxChars = 30000;
        static int probing;
        static int generation;
        static readonly HashSet<string> CopyApps = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
            "chrome","msedge","firefox","brave","opera","vivaldi","arc","zen","waterfox","librewolf",
            "Acrobat","AcroRd32","SumatraPDF","FoxitPDFReader","FoxitReader","PDFXEdit","PDFXCview",
            "PDFgear","Zotero","okular","CAJViewer","PDFReader"
        };

        [StructLayout(LayoutKind.Sequential)]
        struct GUIINFO {
            public int size, flags;
            public IntPtr active, focus, capture, menu, move, caret;
            public int left, top, right, bottom;
        }
        [StructLayout(LayoutKind.Explicit, Size=40)]
        struct INPUT {
            [FieldOffset(0)] public uint type;
            [FieldOffset(8)] public ushort vk;
            [FieldOffset(12)] public uint flags;
        }
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr w, uint flags);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr w, out uint pid);
        [DllImport("user32.dll")] static extern bool GetGUIThreadInfo(uint thread, ref GUIINFO info);
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr w,StringBuilder s,int n);
        [DllImport("user32.dll")] static extern int GetWindowLongW(IntPtr w, int offset);
        [DllImport("user32.dll")] static extern uint SendInput(uint n, INPUT[] inputs, int size);
        [DllImport("user32.dll")] static extern uint GetClipboardSequenceNumber();
        [DllImport("user32.dll")] static extern IntPtr GetClipboardOwner();
        [DllImport("user32.dll")] static extern bool OpenClipboard(IntPtr w);
        [DllImport("user32.dll")] static extern bool CloseClipboard();
        [DllImport("user32.dll")] static extern bool EmptyClipboard();
        [DllImport("user32.dll")] static extern uint EnumClipboardFormats(uint f);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClipboardFormatName(uint f,StringBuilder name,int n);
        [DllImport("user32.dll")] static extern IntPtr GetClipboardData(uint f);
        [DllImport("user32.dll")] static extern IntPtr SetClipboardData(uint f, IntPtr data);
        [DllImport("kernel32.dll")] static extern UIntPtr GlobalSize(IntPtr p);
        [DllImport("kernel32.dll")] static extern IntPtr GlobalLock(IntPtr p);
        [DllImport("kernel32.dll")] static extern bool GlobalUnlock(IntPtr p);
        [DllImport("kernel32.dll")] static extern IntPtr GlobalFree(IntPtr p);
        [DllImport("ole32.dll")] static extern IntPtr OleDuplicateData(IntPtr h, ushort format, uint flags);

        static IntPtr Focus(IntPtr foreground, int request) {
            if (request != generation || foreground == IntPtr.Zero || GetForegroundWindow() != foreground)
                throw new InvalidOperationException(Changed);
            uint pid;
            var info = new GUIINFO { size = Marshal.SizeOf(typeof(GUIINFO)) };
            uint thread = GetWindowThreadProcessId(foreground, out pid);
            if (thread == 0 || !GetGUIThreadInfo(thread,ref info) || info.focus == IntPtr.Zero)
                throw new InvalidOperationException(Changed);
            var cls = new StringBuilder(256);
            GetClassName(info.focus,cls,cls.Capacity);
            if (cls.ToString().IndexOf("edit", StringComparison.OrdinalIgnoreCase) >= 0 &&
                (GetWindowLongW(info.focus,-16) & 0x20) != 0)
                throw new InvalidOperationException("密码输入框不支持取词。");
            return info.focus;
        }

        static bool Pressed() {
            foreach (var key in new [] { 0x12, 0x11, 0x10, 0x5B, 0x5C, 1, 2, 0x43, 0x51 })
                if (GetAsyncKeyState(key) < 0) return true;
            return false;
        }

        public static async Task<string> Read(IntPtr foreground) {
            int request = Interlocked.Increment(ref generation);
            IntPtr focus = Focus(foreground,request);
            for (int i=0; i<120 && Pressed(); ++i) await Task.Delay(20);
            if (Pressed()) throw new InvalidOperationException("请松开快捷键后重试。");
            await Task.Delay(30);
            if (focus != Focus(foreground,request)) throw new InvalidOperationException(Changed);
            if (Interlocked.CompareExchange(ref probing, 1, 0) != 0)
                throw new InvalidOperationException("上一次取词仍在等待应用响应，请用截图翻译。");
            // A UIA provider lives in another process and may block. Never wait
            // indefinitely on the UI thread or accumulate hung worker threads.
            var probe = Task.Run(() => {
                try { return Probe(foreground); }
                catch (Exception) { return new ProbeResult { Error = Missing }; }
                finally { Interlocked.Exchange(ref probing,0); }
            });
            if (await Task.WhenAny(probe, Task.Delay(1400)) != probe)
                throw new InvalidOperationException("阅读器响应超时，请重试或使用截图翻译。");
            var result = await probe;
            if (focus != Focus(foreground,request)) throw new InvalidOperationException(Changed);
            if (result.Error != null) throw new InvalidOperationException(result.Error);
            if (!String.IsNullOrWhiteSpace(result.Value)) return Validate(result.Value);
            uint pid;
            GetWindowThreadProcessId(foreground, out pid);
            string app;
            try { using (var proc=Process.GetProcessById((int)pid)) app=proc.ProcessName; }
            catch (Exception) { throw new InvalidOperationException(Changed); }
            if (!CopyApps.Contains(app)) throw new InvalidOperationException(Missing);
            return await Copy(foreground,focus,request,pid);
        }

        static string Validate(string s) {
            if (String.IsNullOrWhiteSpace(s)) throw new InvalidOperationException(Missing);
            if (s.Length > MaxChars) throw new InvalidOperationException("选区过长，请分段翻译。");
            return s.Trim();
        }

        sealed class ProbeResult { public string Value, Error; }
        static ProbeResult Probe(IntPtr foreground) {
            if (GetForegroundWindow()!=foreground) return new ProbeResult { Error=Changed };
            var e=AutomationElement.FocusedElement;
            if (GetForegroundWindow()!=foreground) return new ProbeResult { Error=Changed };
            return SelectedText(foreground,e);
        }
        static ProbeResult SelectedText(IntPtr foreground, AutomationElement e) {
            if (e==null) return new ProbeResult { Error=Missing };
            if (e.Current.IsPassword) return new ProbeResult { Error="密码输入框不支持取词。" };
            var parent=e;
            bool verified=false;
            for (int i=0; parent!=null && i<48; ++i) {
                IntPtr hwnd=(IntPtr)parent.Current.NativeWindowHandle;
                if (hwnd!=IntPtr.Zero) {
                    verified = hwnd==foreground || GetAncestor(hwnd,2)==foreground;
                    break;
                }
                parent=TreeWalker.RawViewWalker.GetParent(parent);
            }
            if (!verified) return new ProbeResult { Error=Changed };
            object raw;
            if (!e.TryGetCurrentPattern(TextPattern.Pattern,out raw)) return new ProbeResult();
            var pattern=(TextPattern)raw;
            if (pattern.SupportedTextSelection == SupportedTextSelection.None) return new ProbeResult();
            var value = new StringBuilder();
            foreach (var range in pattern.GetSelection()) {
                string part=range.GetText(MaxChars+1);
                if (String.IsNullOrWhiteSpace(part)) continue;
                if (value.Length>0) value.AppendLine();
                value.Append(part);
                if (value.Length>MaxChars) break;
            }
            return new ProbeResult { Value=value.ToString() };
        }

        // Snapshot only formats that can be faithfully duplicated as HGLOBAL.
        // Never replace a file drop, bitmap, or unknown private clipboard type.
        sealed class Snapshot : IDisposable {
            readonly Dictionary<uint, IntPtr> saved = new Dictionary<uint, IntPtr>();
            public uint Sequence;
            public void Take(IntPtr owner) {
                if (!OpenClipboard(owner)) throw new InvalidOperationException(ClipboardBusy);
                try {
                    ulong bytes=0;
                    for (uint f=EnumClipboardFormats(0); f!=0; f=EnumClipboardFormats(f)) {
                        if (f!=1 && f!=7 && f!=13 && f!=16) {
                            var name=new StringBuilder(160);
                            GetClipboardFormatName(f,name,name.Capacity);
                            switch (name.ToString()) {
                                case "HTML Format": case "Rich Text Format": case "Rich Text Format Without Objects":
                                case "text/html": case "text/plain": case "Chromium Web Custom MIME Data Format":
                                case "UniformResourceLocator": case "UniformResourceLocatorW":
                                case "CanIncludeInClipboardHistory": case "CanUploadToCloudClipboard":
                                case "ExcludeClipboardContentFromMonitorProcessing":
                                case "Preferred DropEffect": case "Locale": break;
                                default: throw new InvalidOperationException(ClipboardBusy);
                            }
                        }
                        var data=GetClipboardData(f);
                        if (data==IntPtr.Zero || (bytes+=GlobalSize(data).ToUInt64())>8388608UL)
                            throw new InvalidOperationException(ClipboardBusy);
                        var copy=OleDuplicateData(data,(ushort)f,2);
                        if (copy==IntPtr.Zero) throw new InvalidOperationException(ClipboardBusy);
                        saved.Add(f,copy);
                    }
                    Sequence=GetClipboardSequenceNumber();
                } finally { CloseClipboard(); }
            }
            public void Restore() {
                if (!EmptyClipboard()) return;
                foreach (uint f in new List<uint>(saved.Keys))
                    if (SetClipboardData(f,saved[f])!=IntPtr.Zero) saved.Remove(f);
            }
            public void Dispose() { foreach (var handle in saved.Values) GlobalFree(handle); }
        }

        static INPUT Key(ushort code,bool up) {
            return new INPUT { type=1, vk=code, flags=up?2u:0u };
        }
        static async Task<string> Copy(IntPtr foreground,IntPtr focus,int request,uint pid) {
            var window=new NativeWindow();
            window.CreateHandle(new CreateParams { Parent=(IntPtr)(-3) });
            try {
                using (var old=new Snapshot()) {
                    old.Take(window.Handle);
                    if (focus!=Focus(foreground,request) || Pressed() || old.Sequence!=GetClipboardSequenceNumber())
                        throw new InvalidOperationException(Changed);
                    var keys=new [] {Key(17,false),Key(67,false),Key(67,true),Key(17,true)};
                    if (SendInput(4,keys,Marshal.SizeOf(typeof(INPUT)))!=4)
                        throw new InvalidOperationException(Missing);
                    for (int i=0; i<35; ++i) {
                        await Task.Delay(16);
                        if (focus!=Focus(foreground,request)) throw new InvalidOperationException(Changed);
                        uint seq=GetClipboardSequenceNumber();
                        if (seq==old.Sequence || !OpenClipboard(window.Handle)) continue;
                        try {
                            IntPtr owner=GetClipboardOwner();
                            uint source;
                            if (owner==IntPtr.Zero || GetWindowThreadProcessId(owner,out source)==0 || source!=pid ||
                                GetClipboardSequenceNumber()!=seq) throw new InvalidOperationException(Changed);
                            string s=null;
                            try {
                                var data=GetClipboardData(13);
                                if (data!=IntPtr.Zero) {
                                    var p=GlobalLock(data);
                                    if (p!=IntPtr.Zero) try {
                                        int size=(int)Math.Min((ulong)(MaxChars+1),GlobalSize(data).ToUInt64()/2);
                                        s=Marshal.PtrToStringUni(p,size);
                                        int nul=s.IndexOf('\0');
                                        if (nul>=0) s=s.Substring(0,nul);
                                    } finally { GlobalUnlock(data); }
                                }
                            } finally {
                                // Both the comparison and replacement happen
                                // under the same exclusive clipboard lock.
                                if (GetClipboardSequenceNumber()==seq && GetClipboardOwner()==owner) old.Restore();
                            }
                            if (focus!=Focus(foreground,request)) throw new InvalidOperationException(Changed);
                            return Validate(s);
                        } finally { CloseClipboard(); }
                    }
                }
                throw new InvalidOperationException(Missing);
            } finally { window.DestroyHandle(); }
        }
    }
}
