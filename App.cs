// SPDX-License-Identifier: GPL-2.0-or-later
using System;
using System.IO;
using System.Reflection;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Markup;
using System.Threading.Tasks;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Interop;

[assembly: AssemblyVersion("0.1.0.0")]
[assembly: AssemblyProduct("GiveMe2Coms")]
[assembly: AssemblyCopyright("Copyright (C) 2026 m1tsake")]
namespace GiveMe2Coms {
internal class App {
    [STAThread] static int Main(string[] args){
        try {
            if(args.Length==3 && args[0]=="--manage") return Manager.Apply(args[1],args[2]);
            if(args.Length!=0)return 11;
            var application=new Application();
            var ui=new App();
            return application.Run(ui.win);
        }catch(Exception ex){
            if(args.Length==0)MessageBox.Show(ex.Message,"GiveMe2Coms");
            return 19;
        }
    }
    Window win;
    bool busy;
    string operation;
    Pair selected;
    T Find<T>(string s) where T:class {return (T)win.FindName(s);}
    Button Btn(string s){return Find<Button>(s);}
    TextBlock Label(string s){return Find<TextBlock>(s);}
    static Brush Ink(string hex){return (Brush)new BrushConverter().ConvertFromString(hex);}
    void Status(string s,bool error=false) {
        Label("Status").Text=s; Label("Status").Foreground=Ink(error?"#AB391D":"#435E4A");
    }
    App(){
        using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("Main.xaml"))win=(Window)XamlReader.Load(s);
        Btn("Refresh").Click+=(s,e)=>Refresh("已刷新设备列表");
        Btn("Add").Click+=(s,e)=>Ask("create",null);
        Btn("Cancel").Click+=(s,e)=>Dismiss();
        Btn("Confirm").Click+=(s,e)=>Execute();
        win.PreviewKeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Escape&&!busy)Dismiss();};
        win.Closing+=(s,e)=>{if(busy){e.Cancel=true;Status("正在处理，请稍候再关闭。");}};
        win.SourceInitialized+=(s,e)=>{
            int corners=2;
            try{DwmSetWindowAttribute(new WindowInteropHelper(win).Handle,33,ref corners,4);}catch(EntryPointNotFoundException){}
        };
        Refresh(null);
    }
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
    static TextBlock Text(string text,int size,string color){
        return new TextBlock{Text=text,FontSize=size,Foreground=Ink(color),VerticalAlignment=VerticalAlignment.Center};
    }
    Button ActionButton(string label,string op,Pair p){
        var b=new Button{Content=label,FontSize=13,Margin=new Thickness(7,0,0,0),Padding=new Thickness(12,0,12,0)};
        if(op=="remove"){b.Foreground=Ink("#A34129");b.BorderBrush=Brushes.Transparent;}
        b.Click+=(s,e)=>Ask(op,p);
        return b;
    }
    Border Card(Pair p,bool known){
        var content=new Grid();
        var left=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
        foreach(string name in new[]{p.A,"↔",p.B}){
            bool arrow=name=="↔";
            var t=Text(name,arrow?24:23,arrow?"#B84720":"#242825");
            t.FontFamily=new FontFamily(arrow?"Segoe UI Symbol":"Consolas");
            t.FontWeight=arrow?FontWeights.Normal:FontWeights.Bold;
            if(arrow)t.Margin=new Thickness(14,0,14,0);
            left.Children.Add(t);
        }
        var desc=Text((p.Ready?"就绪":"未就绪")+"   ·   "+p.Mode,13,p.Ready?"#50725D":"#A34129");
        desc.Margin=new Thickness(0,7,0,0);
        var info=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        info.Children.Add(left);info.Children.Add(desc);content.Children.Add(info);
        var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
        var test=ActionButton("通信测试","test",p); test.IsEnabled=p.Ready;
        actions.Children.Add(test);
        var edit=ActionButton("设置","edit",p);edit.IsEnabled=known&&p.Ready;
        var remove=ActionButton("删除","remove",p);remove.IsEnabled=known;
        actions.Children.Add(edit);actions.Children.Add(remove);content.Children.Add(actions);
        return new Border{Background=Brushes.White,BorderBrush=Ink("#DFE1DC"),BorderThickness=new Thickness(1),
            CornerRadius=new CornerRadius(11),Padding=new Thickness(23,19,14,19),Child=content,Margin=new Thickness(0,0,0,10)};
    }
    void Refresh(string message){
        var panel=Find<StackPanel>("Cards");panel.Children.Clear();
        try {
            var data=Ports.Read();
            bool known=Manager.Known, other=!known&&(File.Exists(Manager.Driver)||data.Length>0);
            Label("Driver").Text=other?"其他版本 · 仅查看":known?"com0com  3.0.0.0":"首次创建时安装驱动";
            Find<System.Windows.Shapes.Ellipse>("Dot").Fill=Ink(known?"#39805D":"#A8ADA7");
            Btn("Add").IsEnabled=!other;
            Label("Count").Text=data.Length.ToString();
            foreach(var p in data) panel.Children.Add(Card(p,known));
            if(data.Length==0){
                var empty=Text("还没有虚拟串口对\n点击「新建串口对」，系统会自动分配两个空闲端口。",15,"#69726B");
                empty.TextAlignment=TextAlignment.Center;empty.LineHeight=30;empty.Margin=new Thickness(0,42,0,0);
                panel.Children.Add(empty);
            }
            Status(message??(other?"检测到不同的驱动版本。为避免覆盖，已停用设备更改。":
                "两个程序各打开一端，写入一端的数据就能从另一端读出。"));
        }catch(Exception ex){Btn("Add").IsEnabled=false;Status("读取失败："+ex.Message,true);}
    }
    void Ask(string op,Pair p){
        operation=op;selected=p;
        string title,detail,button;
        var sim=Find<CheckBox>("Simulation");
        sim.Visibility=op=="create"||op=="edit"?Visibility.Visible:Visibility.Collapsed;
        sim.IsChecked=p==null||p.SimA||p.SimB;
        switch(op){
            case "create":title="新建串口对";button="创建";
                detail="Windows 会自动分配两个空闲的 COM 号。首次管理时需联网获取微软目录驱动包，并由管理员确认。";break;
            case "test":title="通信测试  ·  "+p.Title;button="开始测试";
                detail="请先关闭占用这两个端口的程序。测试将以 2,000,000 波特、8N1 双向发送数据，每向 32 KiB，结束后自动释放端口。";break;
            case "edit":title="串口设置  ·  "+p.Title;button="保存";
                detail="开启后，两端按各自应用设置的波特率发送。关闭后尽快传输。更改前请先断开两个端口。";break;
            default:title="删除 "+p.Title+"？";button="删除串口对";
                detail="请先断开这两个端口。删除后原端口号将释放，其他串口对和驱动会保留。";break;
        }
        Label("Question").Text=title;Label("Detail").Text=detail;Btn("Confirm").Content=button;
        Find<Grid>("Main").IsEnabled=false;Find<Grid>("Overlay").Visibility=Visibility.Visible;Btn("Cancel").Focus();
    }
    void Dismiss(){Find<Grid>("Overlay").Visibility=Visibility.Collapsed;Find<Grid>("Main").IsEnabled=true;}
    static string Error(int rc){
        switch(rc){
            case 10:return "未获得管理员权限。";
            case 12:return "另一个窗口正在更改设备，请稍后刷新。";
            case 13:return "端口已经变化，请重新选择。";
            case 14:return "不同版本的驱动已存在，未覆盖。";
            case 15:return "未找到通过校验的驱动包，请用同一账户确认管理员权限。";
            case 16:return "驱动包解压失败。";
            case 17:return "Windows 未能暂存驱动，请检查设备安装日志。";
            case 18:return "设备状态未达到预期，请刷新并检查设备管理器，避免重复创建。";
            default:return "更改未完成，请检查是否有程序占用端口，再刷新确认。";
        }
    }
    async void Execute(){
        if(busy)return;
        bool sim=Find<CheckBox>("Simulation").IsChecked==true;
        var op=operation; var p=selected;
        Dismiss();
        if(op=="edit"&&p.SimA==sim&&p.SimB==sim){Status("设置未改变。");return;}
        if(op=="edit")op=sim?"on":"off";
        if(op=="create"&&!sim)op="fast";
        busy=true;Find<Grid>("Main").IsEnabled=false;
        try{
            Status(op=="test"?"正在测试双向通信…":"正在校验驱动包并更新设备，请留意 Windows 管理员确认窗口…");
            if(op=="test"){Status(await Task.Run(()=>Ports.Test(p)));return;}
            int rc=await Task.Run(()=>Manager.Request(op,p));
            Refresh(rc==0?(op=="remove"?"已删除 "+p.Title:p==null?"已创建串口对。":"已更新 "+p.Title):null);
            if(rc!=0)Status(Error(rc)+"  ("+rc+")",true);
        }catch(UnauthorizedAccessException){Status("无法访问端口或文件，请检查权限及串口占用。",true);}
        catch(TimeoutException){Status("通信超时，请确认两端可用。",true);}
        catch(Win32Exception ex){Status(ex.NativeErrorCode==1223?"已取消操作。":ex.Message,true);}
        catch(Exception ex){Status(ex.Message,true);}
        finally{busy=false;Find<Grid>("Main").IsEnabled=true;}
    }
}
}
