using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace ToSau {
internal static class Artwork {
    static IEnumerable<string> Roots(Game game) {
        var choices=new List<string>();
        try {
            choices.Add(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath",null) as string);
        }catch(System.Security.SecurityException){}catch(UnauthorizedAccessException){}
        if(game!=null)choices.Add(Path.GetFullPath(Path.Combine(game.Root,@"..\..\..\..")));
        choices.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"Steam"));
        foreach(var dir in choices.Where(c=>!String.IsNullOrEmpty(c)).Distinct(StringComparer.OrdinalIgnoreCase)) {
            string cache=Path.Combine(dir,@"appcache\librarycache");
            if(!Directory.Exists(cache))continue;
            yield return Path.Combine(cache,"548430");
            yield return cache;
        }
    }
    static BitmapImage Load(string path,int width) {
        try {
            if(!File.Exists(path) || new FileInfo(path).Length>20000000)return null;
            using(var input=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)) {
                var art=new BitmapImage();
                art.BeginInit();art.CacheOption=BitmapCacheOption.OnLoad;
                art.StreamSource=input;art.DecodePixelWidth=width;art.EndInit();art.Freeze();
                return art;
            }
        }catch(Exception){return null;}
    }
    public static BitmapImage Find(Game game,string filename,int width) {
        foreach(var dir in Roots(game)) {
            if(!Directory.Exists(dir))continue;
            try {
                bool folder=Path.GetFileName(dir)=="548430";
                var list=new List<string>{Path.Combine(dir,folder?filename:"548430_"+filename)};
                if(folder)list.AddRange(Directory.GetDirectories(dir).Where(p=>(File.GetAttributes(p)&FileAttributes.ReparsePoint)==0).Select(d=>Path.Combine(d,filename)));
                foreach(var entry in list.Where(File.Exists).OrderByDescending(File.GetLastWriteTimeUtc)){
                    var image=Load(entry,width);
                    if(image!=null)return image;
                }
            }catch(IOException){}catch(UnauthorizedAccessException){}
        }
        return null;
    }
}
}
