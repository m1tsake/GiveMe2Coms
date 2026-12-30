// SPDX-License-Identifier: GPL-2.0-or-later
using System;
using System.IO;
using System.IO.Ports;
using System.Net;
using System.Linq;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Collections.Generic;
using System.Threading;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace GiveMe2Coms {
internal sealed class Pair {
    public int Id;
    public string A,B;
    public bool SimA,SimB,Ready;
    public string Key { get { return Id+"-"+A+"-"+B; } }
    public string Title { get { return A+"  ↔  "+B; } }
    public string Mode { get { return SimA!=SimB ? "单向模拟" : SimA ? "模拟波特率" : "不限速"; } }
}
internal static class Ports {
    const string Root=@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\";
    const string Bus=@"Enum\ROOT\COM0COM";
    static string Name(string id) {
        return Registry.GetValue(Root+@"Enum\com0com\port\"+id+@"\Device Parameters","PortName",null) as string ?? id;
    }
    static bool Emu(string id) {
        return Convert.ToInt32(Registry.GetValue(Root+@"Services\com0com\Parameters\"+id,"EmuBR",0))!=0;
    }
    public static Pair[] Read() {
        var ports=SerialPort.GetPortNames();
        var pairs=new List<Pair>();
        using(var key=Registry.LocalMachine.OpenSubKey(Root.Substring(@"HKEY_LOCAL_MACHINE\".Length)+Bus)) {
            if(key==null) return pairs.ToArray();
            foreach(string sub in key.GetSubKeyNames()) {
                object v=Registry.GetValue(Root+Bus+@"\"+sub+@"\Device Parameters","PortNum",null);
                if(!(v is int)) continue;
                int n=(int)v;
                var a=Name("CNCA"+n); var b=Name("CNCB"+n);
                pairs.Add(new Pair {Id=n,A=a,B=b,SimA=Emu("CNCA"+n),SimB=Emu("CNCB"+n),
                    Ready=ports.Contains(a)&&ports.Contains(b)&&a!=b&&Regex.IsMatch(a,@"^COM\d+$")&&Regex.IsMatch(b,@"^COM\d+$")});
            }
        }
        return pairs.OrderBy(p=>p.Id).ToArray();
    }
    public static string Test(Pair pair) {
        if(!Read().Any(p=>p.Key==pair.Key && p.Ready)) throw new IOException("端口状态已改变，请刷新。");
        using(var a=new SerialPort(pair.A,2000000))
        using(var b=new SerialPort(pair.B,2000000)) {
            foreach(var port in new[]{a,b}) {
                port.ReadBufferSize=65536; port.WriteTimeout=3000;port.ReadTimeout=3000;
                port.Open();
            }
            var times=new List<string>();
            foreach(var tx in new[]{a,b}) {
                var rx=tx==a?b:a;
                byte[] sent=new byte[32768],got=new byte[sent.Length];
                new Random(tx==a?41:91).NextBytes(sent);
                var watch=Stopwatch.StartNew();
                var task=tx.BaseStream.WriteAsync(sent,0,sent.Length);
                int pos=0;
                while(pos<sent.Length) {
                    pos+=rx.Read(got,pos,got.Length-pos);
                    if(watch.ElapsedMilliseconds>5000) throw new TimeoutException();
                }
                task.GetAwaiter().GetResult();
                if(!sent.SequenceEqual(got)) throw new IOException("收发内容不一致，请检查端口参数。");
                times.Add(watch.ElapsedMilliseconds+" ms");
            }
            return pair.Title+"   双向通过   ·   每向 32 KiB，逐字节一致   ·   "+String.Join(" / ",times);
        }
    }
}
internal static class Manager {
    const string Url="https://catalog.s.download.windowsupdate.com/d/msdownload/update/driver/drvs/2017/03/3a6be190-78d5-4d50-8a7d-b957789491d3_1e751599f18446e50375e85c981a9cb7215ba282.cab";
    const string Digest="C14225D86E4AD4A8414F7FB44F0014D7A8A1FD1993EC76CF79E5B2E7FE47DB51";
    const string SysHash="AD88AC144EA83AAD589A89C9B24A13EC541997E0FA2270BF5D86B6C85E21E4F4";
    static string Hash(byte[] b) { using(var sha=SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(b)).Replace("-",""); }
    public static string Driver {get{return Path.Combine(Environment.SystemDirectory,@"drivers\com0com.sys");}}
    public static bool Known {get{return File.Exists(Driver)&&Hash(File.ReadAllBytes(Driver))==SysHash;}}
    // Keep the original cache and mutex shared with earlier PortPair builds.
    static string Cache {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PortPair","driver.cab");}}
    static byte[] Checked(string path){
        if(!File.Exists(path)||new FileInfo(path).Length!=115750) return null;
        var bytes=File.ReadAllBytes(path);
        return Hash(bytes)==Digest ? bytes : null;
    }
    public static void Fetch(){
        if(Checked(Cache)!=null)return;
        using(var web=new WebClient()){
            byte[] data=web.DownloadData(Url);
            if(Hash(data)!=Digest) throw new IOException("微软驱动包的 SHA-256 与预期不符，已停止。");
            Directory.CreateDirectory(Path.GetDirectoryName(Cache));
            File.WriteAllBytes(Cache,data);
        }
    }
    static int Run(string dir,string exe,string args) {
        var info=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,exe),args);
        info.WorkingDirectory=dir; info.UseShellExecute=false; info.CreateNoWindow=true;
        using(var p=Process.Start(info)){p.WaitForExit();return p.ExitCode;}
    }
    [System.Runtime.InteropServices.DllImport("kernel32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode,SetLastError=true)]
    static extern IntPtr LoadLibraryEx(string path,IntPtr reserved,uint flags);
    [System.Runtime.InteropServices.DllImport("kernel32.dll",ExactSpelling=true)]
    static extern IntPtr GetProcAddress(IntPtr module,string name);
    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    static extern bool FreeLibrary(IntPtr module);
    delegate int MainA(string program,string command);
    static void Setup(string dir,string args) {
        var dll=LoadLibraryEx(Path.Combine(dir,"setup.dll"),IntPtr.Zero,0x900);
        if(dll==IntPtr.Zero) throw new System.ComponentModel.Win32Exception();
        var cwd=Environment.CurrentDirectory;
        try {
            Environment.CurrentDirectory=dir;
            var call=(MainA)System.Runtime.InteropServices.Marshal.GetDelegateForFunctionPointer(GetProcAddress(dll,"MainA"),typeof(MainA));
            int result=call("setupc","--output result.log --silent "+"--wait 20 "+args);
            if(result!=0)throw new IOException(File.Exists("result.log")?File.ReadAllText("result.log"):"setup "+result);
        }finally{Environment.CurrentDirectory=cwd;FreeLibrary(dll);}
    }
    // Only fixed operations and pair IDs obtained from the local device tree reach setup.dll.
    public static int Apply(string op,string key) {
        if(!new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator))return 10;
        if(!new[]{"create","fast","remove","on","off"}.Contains(op))return 11;
        using(var mutex=new Mutex(false,@"Global\PortPair.DeviceChange.1")){
            try{if(!mutex.WaitOne(0))return 12;}catch(AbandonedMutexException){}
            try {
                var before=Ports.Read();
                bool create=op=="create"||op=="fast";
                var target=before.FirstOrDefault(p=>p.Key==key);
                if(!create && target==null)return 13;
                if((File.Exists(Driver)||before.Length>0)&&!Known)return 14;
                byte[] cab=Checked(Cache); if(cab==null)return 15;
                var dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"GiveMe2Coms-"+Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(dir);
                try {
                    File.WriteAllBytes(Path.Combine(dir,"driver.cab"),cab);
                    if(Run(dir,"expand.exe","-F:* driver.cab .")!=0)return 16;
                    if(create){
                        if(Run(dir,"pnputil.exe","/add-driver comport.inf")!=0)return 17;
                        string port=" PortName=COM#,EmuBR="+(op=="create"?"yes":"no");
                        Setup(dir,"install"+port+port);
                    }else if(op=="remove") {
                        Setup(dir,"remove "+target.Id);
                    }else {
                        foreach(string end in new[]{"A","B"})Setup(dir,"change CNC"+end+target.Id+" EmuBR="+(op=="on"?"yes":"no"));
                    }
                    for(int i=0;i<25;i++){
                        Thread.Sleep(200);
                        var now=Ports.Read();
                        if(create&&now.Any(x=>!before.Any(y=>y.Id==x.Id)&&x.Ready&&x.SimA==(op=="create")&&x.SimB==x.SimA))return 0;
                        if(op=="remove"&&!now.Any(x=>x.Id==target.Id))return 0;
                        if(!create&&op!="remove"&&now.Any(x=>x.Key==key&&x.Ready&&x.SimA==(op=="on")&&x.SimB==x.SimA))return 0;
                    }
                    return 18;
                } finally {
                    foreach(string file in Directory.GetFiles(dir))File.Delete(file);
                    Directory.Delete(dir);
                }
            }finally{mutex.ReleaseMutex();}
        }
    }
    public static int Request(string op,Pair pair) {
        Fetch();
        var info=new ProcessStartInfo(System.Reflection.Assembly.GetExecutingAssembly().Location,
            "--manage "+op+" "+(pair==null?"new":pair.Key)){UseShellExecute=true,Verb="runas"};
        using(var proc=Process.Start(info)){proc.WaitForExit();return proc.ExitCode;}
    }
}
}
