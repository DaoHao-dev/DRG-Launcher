using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using Microsoft.Win32;

namespace ToSau {
internal static class Util {
    public static bool Included(string name) {
        return Assembly.GetExecutingAssembly().GetManifestResourceInfo(name)!=null;
    }
    public static byte[] Resource(string name) {
        using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
        using(var m=new MemoryStream()){s.CopyTo(m);return m.ToArray();}
    }
    public static BinaryReader Packed(string name) {
        return new BinaryReader(new GZipStream(new MemoryStream(Resource(name)),CompressionMode.Decompress));
    }
    public static bool Active() {
        return new[]{"FSD","FSD-Win64-Shipping"}.Any(n=>Process.GetProcessesByName(n).Length>0);
    }
    public static void Closed(){if(Active())throw new IOException("Hãy thoát hẳn game trước khi thay đổi.");}
    public static string Sum(byte[] b){using(var s=new SHA256Cng())return BitConverter.ToString(s.ComputeHash(b));}
    public static string Digest(string p){using(var f=File.OpenRead(p)) using(var s=new SHA256Cng())return BitConverter.ToString(s.ComputeHash(f));}
    public static void Require(bool ok,string msg){if(!ok)throw new InvalidDataException(msg);}
    public static void Local(string path) {
        for(var p=Path.GetFullPath(path);p!=null;p=Path.GetDirectoryName(p)){
            if(File.Exists(p)||Directory.Exists(p)) Require((File.GetAttributes(p)&FileAttributes.ReparsePoint)==0,"Đường dẫn chứa liên kết chuyển hướng. Hãy chọn thư mục thật.");
        }
    }
    public static void NewFile(string p,byte[] data){
        Local(p);
        Directory.CreateDirectory(Path.GetDirectoryName(p));
        using(var f=new FileStream(p,FileMode.CreateNew,FileAccess.Write,FileShare.None)){f.Write(data,0,data.Length);f.Flush(true);}
    }
    public static void Write(string p,byte[] orig,byte[] next,string backup) {
        Closed();Local(p);Local(backup);
        Require(File.ReadAllBytes(p).SequenceEqual(orig),"Tệp vừa thay đổi. Vui lòng quét lại.");
        Directory.CreateDirectory(Path.GetDirectoryName(backup));
        string scratch=p+"."+Guid.NewGuid().ToString("N")+".tmp";
        NewFile(scratch,next);
        try {File.Replace(scratch,p,backup);}
        finally {if(File.Exists(scratch))File.Delete(scratch);}
    }
}
internal sealed class Recipe {
    public byte[] Add;
    public string Hash,TailHash;
    public Dictionary<int,byte[]> Fix=new Dictionary<int,byte[]>();
    public Recipe(BinaryReader r) {
        Hash=BitConverter.ToString(r.ReadBytes(32));TailHash=BitConverter.ToString(r.ReadBytes(32));
        Add=r.ReadBytes(r.ReadInt32());
        for(int i=r.ReadInt32();i>0;i--)Fix.Add(r.ReadInt32(),r.ReadBytes(r.ReadInt32()));
    }
    public byte[] Tail(byte[] original){
        var next=(byte[])original.Clone();
        foreach(var p in Fix)Buffer.BlockCopy(p.Value,0,next,p.Key,p.Value.Length);
        Util.Require(Util.Sum(next)==TailHash,"Cấu trúc gói không đúng với phiên bản 27475788.");
        return next;
    }
}
internal sealed class Pack {
    public static readonly Recipe[] Modes=new Recipe[4];
    public static readonly long Prefix;
    public static readonly int IndexBytes;
    static Pack(){
        if(!Util.Included("pack")){Prefix=2599936572L;IndexBytes=8344345;return;}
        using(var r=Util.Packed("pack")) {
            Prefix=r.ReadInt64();IndexBytes=r.ReadInt32();
            for(int i=0;i<4;i++)Modes[i]=new Recipe(r);
        }
    }
    public static int Inspect(Stream f,out byte[] tail) {
        tail=null;
        if(f.Length<IndexBytes)return -1;
        f.Position=f.Length-IndexBytes;
        tail=new BinaryReader(f).ReadBytes(IndexBytes);
        string sum=Util.Sum(tail);
        if(!Util.Included("pack")){
            var lengths=new long[]{2608280917L,2611136736L,2609682462L,2612537568L};
            var indices=new[]{"0a035cac3ecf4e445f3531f67e59110be5b55c5711b8239fe783d75bedf17fe3","ae5f557c1b80be97efb4ef07ce509c6fd73bc942e54ca09122edb71c34adb5dd","1773861ffab1d835c964ea31845d89e1437dc6a271b4e9db93a37480395c2b9e","0619a9205536a7a8279d163155ac4c770a54cee42946dc8499e9e32305682f9e"};
            int k=Array.IndexOf(lengths,f.Length);
            return k>=0&&sum.Replace("-","").ToLowerInvariant()==indices[k]?k:-1;
        }
        for(int i=0;i<4;i++)if(f.Length==Prefix+IndexBytes+Modes[i].Add.Length && sum==Modes[i].TailHash)return i;
        return -1;
    }
    public static int Inspect(string file) {
        using(var f=File.OpenRead(file)){byte[] t;return Inspect(f,out t);}
    }
    public static string SpanCopy(Stream src,Stream dst,Action<int> progress) {
        byte[] buf=new byte[4*1024*1024];long pos=0;
        src.Position=0;
        using(var s=new SHA256Cng()){
            while(pos<src.Length) {
                int n=src.Read(buf,0,(int)Math.Min(buf.Length,src.Length-pos));
                if(n<1)throw new EndOfStreamException();
                s.TransformBlock(buf,0,n,null,0);
                if(pos<Prefix && dst!=null)dst.Write(buf,0,(int)Math.Min(n,Prefix-pos));
                pos+=n;progress((int)(pos*100/src.Length));
            }
            s.TransformFinalBlock(new byte[0],0,0);return BitConverter.ToString(s.Hash);
        }
    }
    public static void Build(Stream input,Stream output,int before,int after,Action<int> progress) {
        Util.Require(Util.Included("pack"),"Thiếu dữ liệu Việt hóa cục bộ.");
        byte[] tail;
        Util.Require(Inspect(input,out tail)==before && before>=0,"Tệp game đã đổi. Hãy quét lại.");
        string live=SpanCopy(input,output,x=>progress(x*65/100));
        Util.Require(live==Modes[before].Hash,"Tệp game đã bị thay đổi. Chưa ghi đè dữ liệu.");
        var target=Modes[after];
        var end=target.Tail(tail);
        output.Write(target.Add,0,target.Add.Length);output.Write(end,0,end.Length);
        output.Flush();
        Util.Require(SpanCopy(output,null,x=>progress(65+x*34/100))==target.Hash,"Bản mới không khớp. Giữ nguyên game.");
    }
}
internal sealed class Game {
    public readonly string Root,Main,Cfg,Saves,Bin,Backup,Manifest;
    public Game(string p){
        Root=Path.GetFullPath(p);
        Main=Path.Combine(Root,@"Content\Paks\FSD-WindowsNoEditor.pak");
        Cfg=Path.Combine(Root,@"Saved\Config\WindowsNoEditor\GameUserSettings.ini");
        Saves=Path.Combine(Root,@"Saved\SaveGames");Bin=Path.Combine(Root,@"Binaries\Win64");
        Backup=Path.Combine(Root,@"Saved\DRGLauncher\Backup");
        Manifest=Path.GetFullPath(Path.Combine(Root,@"..\..\..\appmanifest_548430.acf"));
    }
    public static string Library {
        get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DRGLauncherVN","fsd.txt");}
    }
    public static Game Locate(string dir){
        foreach(var d in new[]{dir,Path.Combine(dir,"FSD"),Path.Combine(dir,@"steamapps\common\Deep Rock Galactic\FSD")}){
            var g=new Game(d);
            if(File.Exists(g.Main)&&File.Exists(Path.Combine(g.Bin,"FSD-Win64-Shipping.exe")))return g;
        }
        return null;
    }
    public static Game Find(){
        var candidates=new List<string>();
        if(File.Exists(Library))candidates.Add(File.ReadAllText(Library).Trim());
        string steam=null;
        try{steam=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath","") as string;}
        catch(System.Security.SecurityException){}catch(UnauthorizedAccessException){}
        if(!string.IsNullOrEmpty(steam))candidates.Add(steam);
        candidates.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"Steam"));
        foreach(var c in candidates.ToArray()){
            string vdf=Path.Combine(c,@"steamapps\libraryfolders.vdf");
            if(File.Exists(vdf))foreach(Match m in Regex.Matches(File.ReadAllText(vdf),"\"path\"\\s+\"([^\"]+)\""))candidates.Add(m.Groups[1].Value.Replace(@"\\",@"\"));
        }
        foreach(var d in candidates.Where(p=>!String.IsNullOrWhiteSpace(p)&&Directory.Exists(p))){
            var g=Locate(d);if(g!=null)return g;
        }
        return null;
    }
    public string Snapshot(string name){return Path.Combine(Backup,DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+"-"+name);}
    public bool Supported(){
        if(!File.Exists(Manifest))return true;
        return Regex.IsMatch(File.ReadAllText(Manifest),"\"buildid\"\\s+\"27475788\"");
    }
    public void Ready(){
        Util.Closed();Util.Local(Main);
        Util.Require(File.Exists(Main)&&Supported()&&Pack.Inspect(Main)>=0,"Phiên bản game không khớp. Launcher chỉ hỗ trợ Steam 27475788.");
        if(File.Exists(Manifest))Util.Require(Regex.IsMatch(File.ReadAllText(Manifest),"\"StateFlags\"\\s+\"4\""),"Steam đang bận. Hãy đợi cập nhật xong.");
    }
    public void Change(int before,int after,Action<int> progress){
        Ready();
        Util.Require(!File.Exists(Path.Combine(Path.GetDirectoryName(Main),"FSD-VietHoa_1_P.pak")),"Gói Việt hóa rời vẫn đang bật. Hãy chuyển gói đó ra ngoài thư mục Paks.");
        Util.Require(new DriveInfo(Path.GetPathRoot(Main)).AvailableFreeSpace>2800000000L,"Cần khoảng 2,8 GB trống để tạo bản mới.");
        string tmp=Main+"."+Guid.NewGuid().ToString("N")+".tmp";
        var stamp=File.GetLastWriteTimeUtc(Main);
        try {
            using(var src=File.OpenRead(Main))
            using(var dst=new FileStream(tmp,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None)){
                Pack.Build(src,dst,before,after,progress);dst.Flush(true);
            }
            Ready();
            Util.Require(stamp==File.GetLastWriteTimeUtc(Main) && Pack.Inspect(Main)==before,"Game vừa thay đổi. Đã dừng.");
            string dir=Path.Combine(Backup,"27475788");
            Util.Local(dir);Directory.CreateDirectory(dir);
            string bak=Path.Combine(dir,"FSD-original.bak");
            if(File.Exists(bak)||before!=0)bak=null;
            Util.Closed();
            File.Replace(tmp,Main,bak);
            progress(100);
        } finally {if(File.Exists(tmp))File.Delete(tmp);}
    }
    static readonly Encoding Ini=Encoding.GetEncoding(28591);
    static readonly Regex Subs=new Regex(@"(?im)^bShowSubtitles=(True|False)(?=\r*$)");
    public int Subtitles(){
        if(!File.Exists(Cfg))return -1;
        var m=Subs.Match(Ini.GetString(File.ReadAllBytes(Cfg)));
        return !m.Success?-1:(m.Groups[1].Value.Equals("true",StringComparison.OrdinalIgnoreCase)?1:0);
    }
    public void SetSub(bool enabled){
        Ready();
        var b=File.ReadAllBytes(Cfg);string txt=Ini.GetString(b);
        Util.Require(Subs.Matches(txt).Count==1,"Không tìm được tùy chọn phụ đề. Hãy vào game một lần rồi quét lại.");
        Util.Write(Cfg,b,Ini.GetBytes(Subs.Replace(txt,"bShowSubtitles="+enabled.ToString())),Snapshot("GameUserSettings.ini"));
    }
    public string Player(){
        if(!Directory.Exists(Saves))return null;
        var arr=Directory.GetFiles(Saves,"*_Player.sav").Where(s=>Regex.IsMatch(Path.GetFileName(s),@"^\d+_Player\.sav$",RegexOptions.IgnoreCase)).ToArray();
        return arr.Length==1?arr[0]:null;
    }
    public string Slot(string p){return p.Substring(0,p.Length-10)+"ThuSkin.sav";}
    public void NewSlot(){
        Ready();string player=Player();
        Util.Require(player!=null,"Cần đúng một bản lưu Steam chính.");
        string file=Slot(player);
        Util.Require(!File.Exists(file),"Đã có ô ThuSkin. Không ghi đè.");
        var orig=File.ReadAllBytes(player);
        var data=Wardrobe.Add(orig);
        Util.NewFile(Snapshot(Path.GetFileName(player)),orig);
        Util.Closed();
        Util.Require(File.ReadAllBytes(player).SequenceEqual(orig),"Bản lưu đã thay đổi. Hãy thử lại sau khi đồng bộ Steam.");
        Util.NewFile(file,data);
    }
    public string Mods(){
        foreach(string d in new[]{Path.Combine(Bin,"ue4ss"),Bin})
            if(File.Exists(Path.Combine(d,"UE4SS.dll")) && File.Exists(Path.Combine(d,@"Mods\mods.txt")))return Path.Combine(d,"Mods");
        return null;
    }
    string Proxy{get{return Path.Combine(Bin,"dwmapi.dll");}}
    string Off{get{return Path.Combine(Bin,"dwmapi.dll.DRGLauncher.off");}}
    const string ProxySum="21FAFB3E49958E2B16721D57D5C1AF3EFCAAAE6D91A430BB6124A67E80F5FB42";
    bool Managed(){return File.Exists(Path.Combine(Bin,@"ue4ss\DRGLauncher-v4.txt"));}
    public void InstallRuntime(){
        Ready(); Util.Local(Bin);
        string target=Path.Combine(Bin,"ue4ss");
        Util.Require(Directory.Exists(Bin)&&!Directory.Exists(target)&&!File.Exists(Proxy)&&!File.Exists(Off)&&!File.Exists(Path.Combine(Bin,"UE4SS.dll"))&&!File.Exists(Path.Combine(Bin,"override.txt")),"Đã có trình nạp hoặc cấu hình khác. Không ghi đè. Hãy kiểm tra thư mục Win64.");
        var zip=Util.Resource("runtime");
        Util.Require(Util.Sum(zip).Replace("-","")=="05E9497F2D636DE0B1E5FA740282B4D98066CAD42356C2AFC4F77B3D08C01AFE","Gói UE4SS không khớp.");
        string stage=Snapshot("UE4SS");
        using(var archive=new ZipArchive(new MemoryStream(zip),ZipArchiveMode.Read)){
            foreach(var name in new[]{"dwmapi.dll","ue4ss/LICENSE","ue4ss/UE4SS-settings.ini","ue4ss/UE4SS.dll","ue4ss/Mods/shared/UEHelpers/UEHelpers.lua","ue4ss/UE4SS_SDK_Backends/UE4SS.json"}){
                using(var source=archive.GetEntry(name).Open())
                using(var buffer=new MemoryStream()){source.CopyTo(buffer);Util.NewFile(Path.Combine(stage,name),buffer.ToArray());}
            }
        }
        var folder=Path.Combine(stage,"ue4ss");
        Util.NewFile(Path.Combine(folder,@"Mods\mods.txt"),Encoding.ASCII.GetBytes("DRGToSau : 1\r\n"));
        Util.NewFile(Path.Combine(folder,@"Mods\DRGToSau\Scripts\main.lua"),Util.Resource("lua"));
        Util.NewFile(Path.Combine(folder,"DRGLauncher-v4.txt"),Encoding.UTF8.GetBytes("UE4SS 4.0.0 | https://github.com/UE4SS-RE/RE-UE4SS/releases/tag/v4.0.0"));
        string proxy=Path.Combine(stage,"dwmapi.dll");
        Util.Require(Util.Digest(proxy).Replace("-","")==ProxySum,"Không xác minh được tệp trình nạp.");
        Util.Closed();Directory.Move(folder,target);
        try{File.Move(proxy,Proxy);}
        catch{Directory.Move(target,folder);throw;}
        Directory.Delete(stage,false);
    }
    static readonly Regex Flag=new Regex(@"(?im)^([ \t]*DRGToSau[ \t]*:[ \t]*)([01])(?=[ \t]*(?:;[^\r\n]*)?\r?$)");
    public int Coop(){
        string d=Mods(); if(d==null)return -1;
        if(Managed()&&!File.Exists(Proxy)&&!File.Exists(Off))return -2;
        string file=Path.Combine(d,@"DRGToSau\Scripts\main.lua");
        if(File.Exists(file)&&!File.ReadAllBytes(file).SequenceEqual(Util.Resource("lua")))return -2;
        if(File.Exists(Path.Combine(d,@"DRGToSau\enabled.txt")))return -2;
        var m=Flag.Match(File.ReadAllText(Path.Combine(d,"mods.txt")));
        return File.Exists(file)&&m.Success&&m.Groups[2].Value=="1"&&!(Managed()&&File.Exists(Off))?1:0;
    }
    public void SetCoop(bool on){
        Ready();
        string dir=Mods();
        Util.Require(dir!=null && Coop()>=0,"Kiểm tra UE4SS và phiên bản DRGToSau hiện tại.");
        var file=Path.Combine(dir,@"DRGToSau\Scripts\main.lua");
        var list=Path.Combine(dir,"mods.txt");
        var raw=File.ReadAllBytes(list);
        var s=Ini.GetString(raw);
        var bom=s.StartsWith("\u00ef\u00bb\u00bf",StringComparison.Ordinal)?s.Substring(0,3):"";
        s=s.Substring(bom.Length);
        Util.Require(s.IndexOf('\0')<0 && Flag.Matches(s).Count<=1,"Không thể cập nhật mods.txt một cách an toàn.");
        if(!Flag.IsMatch(s)){
            Util.Require(!Regex.IsMatch(s,@"(?im)^[ \t]*DRGToSau\b"),"Hãy kiểm tra cấu hình DRGToSau trong mods.txt.");
            s=s.TrimEnd('\r','\n')+"\r\nDRGToSau : 1\r\n";
        } else s=Flag.Replace(s,m=>m.Groups[1].Value+(on?"1":"0"));
        bool resume=on&&Managed()&&File.Exists(Off);
        if(resume)Util.Require(!File.Exists(Proxy)&&Util.Digest(Off).Replace("-","")==ProxySum,"Không thể khôi phục trình nạp. Đã phát hiện tệp khác.");
        if(on&&!File.Exists(file))Util.NewFile(file,Util.Resource("lua"));
        Util.Write(list,raw,Ini.GetBytes(bom+s),Snapshot("mods.txt"));
        if(resume)File.Move(Off,Proxy);
        if(!on&&Managed()&&s.Trim()=="DRGToSau : 0"&&Directory.GetDirectories(dir).Length==2&&File.Exists(Proxy)&&!File.Exists(Off)&&Util.Digest(Proxy).Replace("-","")==ProxySum)
            File.Move(Proxy,Off);
    }
}
}
