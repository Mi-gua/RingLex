using System;
using System.Windows.Forms;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;
namespace Ring {
 internal partial class Reader {
  HintBox Field(Control p,int y,string caption,string val,string hint,bool secret=false,int x=0,int w=451){
   Pal.Label(p,caption,x,y,98,35,12,Pal.Dim);
   var pad=Pal.Box(p,x+99,y,w-99,35,Pal.Card);
   var b=Pal.Input(pad,hint,3,3,w-122,24,13,false);
   b.UseSystemPasswordChar=secret;b.Text=val??"";b.AccessibleName=caption;
   return b;
  }
  Leaf Toggle(Control p,int x,int y,int w,string title,bool initial,Action<bool> change){
   var btn=Pal.Button(p,"",x,y,w,30,()=>{},6,12.5f);btn.LeftAlign=true;
   Action draw=()=>{btn.Picked=initial;btn.Text=title;btn.AccessibleName=title+(initial?"，已开启":"，已关闭");btn.Invalidate();};
   btn.Click+=(s,e)=>{initial=!initial;change(initial);draw();};draw();return btn;
  }
  void Settings(){
   Page("偏好设置",true,536);
   var edited=opt.Clone();
   var pane=Pal.Panel(view,20,45,456,479,Pal.Base);
   var options=Pal.Panel(pane,0,43,456,213,Pal.Base);
   var note=Pal.Label(pane,"",1,255,450,28,11.7f,Pal.Dim);
   Pal.LineAt(pane,0,291,450);
   var l=new[]{"划词","截图","输入"};
   for(int i=0;i<3;i++){
    int n=i;
    Pal.Label(pane,l[i],i*153,301,35,34,12,Pal.Dim);
    var pad=Pal.Box(pane,34+i*153,301,109,34,Pal.Card);
    var key=Pal.Input(pad,"",1,3,92,21,12,false);
    key.Text=edited.Keys[i];key.ReadOnly=true;key.TextAlign=HorizontalAlignment.Center;
    tips.SetToolTip(key,"点击后按下新组合键");
    key.Enter+=(s,e)=>key.SelectAll();
    key.KeyDown+=(s,e)=>{
      if(e.KeyCode==Keys.Tab)return;
      e.SuppressKeyPress=true;
      if(e.KeyCode<Keys.A||e.KeyCode>Keys.Z||!(e.Control||e.Alt))return;
      edited.Keys[n]=new KeysConverter().ConvertToInvariantString(e.KeyData);key.Text=edited.Keys[n];
    };
   }
   Toggle(pane,0,344,204,"按住 Alt 拖选翻译",edited.Gesture,v=>edited.Gesture=v);
   Toggle(pane,222,344,226,"查词后自动朗读",edited.AutoRead,v=>edited.AutoRead=v);
   Toggle(pane,0,377,204,"有道发音 · 联网并缓存",edited.UseAudio,v=>edited.UseAudio=v);
   Toggle(pane,222,377,226,"合并 PDF 行内断行",edited.Merge,v=>edited.Merge=v);
   Pal.LineAt(pane,0,416,450);
   AddHomeButton(pane,0,436);
   var state=Pal.Label(pane,"密钥仅保存在本机，使用 Windows 加密",36,433,282,34,11.7f,Pal.Dim);
   var picker=Pal.Button(pane,"",0,0,451,35,()=>{},1,13);picker.LeftAlign=true;
   Action refresh=()=>{
    options.SuspendLayout();
    while(options.Controls.Count>0)options.Controls[0].Dispose();
    string id=edited.Active;int index=Preferences.Index(id);
    picker.Text=Preferences.Names[index];
    var cfg=edited.Get(id);int y=0;
    Action<string,string,string,Action<string>,bool> field=(name,val,hint,write,secret)=>{
      var box=Field(options,y,name,val,hint,secret);box.TextChanged+=(s,e)=>write(box.Text.Trim());y+=42;
    };
    if(id=="MyMemory")field("联系邮箱",cfg.AppId,"可留空。填写后此服务会收到邮箱",v=>cfg.AppId=v,false);
    if(id=="Baidu")field("APP ID",cfg.AppId,"百度翻译 APP ID",v=>cfg.AppId=v,false);
    if(id=="OpenAI"){
      field("接口地址",cfg.Endpoint,"https://api.openai.com/v1",v=>cfg.Endpoint=v,false);
      field("模型名称",cfg.Model,"输入兼容服务商提供的模型名",v=>cfg.Model=v,false);
    }
    if(id=="Azure")field("资源区域",cfg.Region,"global 或资源所属区域",v=>cfg.Region=v,false);
    if(index>=2&&id!="Offline")field("API 密钥",cfg.Key,id=="OpenAI"?"按接口要求填写":id=="NiuTrans"?"小牛翻译控制台的 APIKEY":"输入密钥",v=>cfg.Key=v,true);
    if(id!="Offline"){
     field("HTTP 代理",cfg.Proxy,"留空跟随系统，direct 直连，或 127.0.0.1:7890",v=>cfg.Proxy=v,false);
     var limit=Field(options,y,index<2?"每日字符上限":"每月字符上限",cfg.Cap>0?cfg.Cap.ToString():"","本机计数 "+Store.Count(id).ToString("N0")+" · 留空不设上限");
     limit.TextChanged+=(s,e)=>{int cap=0;string v=limit.Text.Trim();cfg.Cap=v==""?0:Int32.TryParse(v,out cap)&&cap>0?cap:-1;};y+=42;
     if(id=="MyMemory"||id=="Auto"){Toggle(options,0,y,435,"请求失败时，将原文交给 Google 网页翻译",!cfg.OnlyPrimary,v=>cfg.OnlyPrimary=!v);y+=30;}
     if(y<170){
       string tip=id=="MyMemory"?"公共接口有每日限额。请勿发送保密文稿。":
        id=="Auto"?"使用免密钥配置。请勿发送保密文稿。":
        id=="NiuTrans"?"使用小牛翻译云平台的 APIKEY，按账户额度计费。\n只向小牛翻译发送原文，不切换到其他来源。":
        id=="Google"?"非官方网页接口，可能限流或中断。": "使用自己的 API 凭据，费用取决于服务商及套餐。";
       Pal.Label(options,tip,1,y,446,Math.Min(64,213-y),12,Pal.Dim);
     }
     note.Text="本机已计 "+Store.Count(id).ToString("N0")+" 字符  ·  含尝试请求，实际用量以平台为准";
    }else {
     Pal.Label(options,"仅查询本地英汉词典，截图识别在本机进行。\n可使用已缓存的录音与 Windows 系统语音。\n\n关闭此模式后可恢复在线段落翻译。",1,8,444,145,14,Pal.Dim);
     note.Text="此模式下不会发起翻译、词典或发音网络请求。";
    }
    options.ResumeLayout();
   };
   picker.Click+=(s,e)=>{
    var choices=new ContextMenuStrip{Renderer=new DarkRenderer(),ShowImageMargin=false,Font=Pal.F(13)};
    for(int i=0;i<Preferences.Ids.Length;i++){
     int n=i;choices.Items.Add(Preferences.Names[i],null,(o,a)=>{edited.Active=Preferences.Ids[n];refresh();});
    }
    choices.Closed+=(o,a)=>BeginInvoke((Action)(()=>choices.Dispose()));
    choices.Show(picker,0,picker.Height);
   };
   Pal.Button(pane,"保存设置",329,432,121,36,()=>{
    if(edited.Active=="NiuTrans"&&String.IsNullOrWhiteSpace(edited.Get("NiuTrans").Key)){state.Text="请填写小牛翻译的 API 密钥";return;}
    if(edited.Keys.Distinct().Count()!=3){state.Text="三个快捷键不能相同";return;}
    if(edited.Sources.Values.Any(c=>c.Cap<0)){state.Text="字符上限须为正整数，或留空";return;}
    try{Store.Save("settings.dat",edited);}catch{state.Text="无法保存，请检查本地目录权限";return;}
    opt=edited;Back();if(alive)SetupKeys();
    if(word!="")plain.Visible=opt.Active!="Offline";
    Message(failed!=""?failed:"已保存  ·  "+DefaultStatus());
   },2);
   refresh();
  }
 }
}
