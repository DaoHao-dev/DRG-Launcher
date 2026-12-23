using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Threading;
using System.Text;
using System.Linq;
[assembly: System.Reflection.AssemblyTitle("Deep Rock Galactic • Việt hóa")]
[assembly: System.Reflection.AssemblyCompany("Puao")]
[assembly: System.Reflection.AssemblyVersion("1.2.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.2.0.0")]
namespace ToSau {
internal static class Program {
    [STAThread] public static int Main(string[] args){
        try{
            using(var guard=new Mutex(false,"Local\\DRGLaunchVN27475788")){
                bool got=false;try{got=guard.WaitOne(0);}catch(AbandonedMutexException){got=true;}
                if(!got){MessageBox.Show("Launcher đã được mở trong một cửa sổ khác.");return 0;}
                var app=new Application();
                var ui=new Launcher();
                return app.Run(ui.Window);
            }
        }catch(Exception e){
            MessageBox.Show(e.Message,"DRG Launcher");return 1;
        }
    }
}
}
