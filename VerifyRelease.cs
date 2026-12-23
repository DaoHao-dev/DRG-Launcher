using System;
using System.Reflection;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Media;
using System.Text;

static class VerifyRelease{
 static Window w;
 static T Get<T>(string id) where T:FrameworkElement{return (T)w.FindName(id);}
 static void Check(bool ok,string what){if(!ok)throw new Exception(what);}
 static void Click(string id){
    var b=Get<Button>(id);
    Check(b.IsEnabled && b.Visibility==Visibility.Visible,id+" unavailable");
    b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
 }
 static void Capture(string filename){
   var surface=(FrameworkElement)w.Content;
   surface.Width=708;surface.Height=350;
   surface.Measure(new Size(708,350));surface.Arrange(new Rect(0,0,708,350));surface.UpdateLayout();
   var image=new RenderTargetBitmap(708,350,96,96,PixelFormats.Pbgra32);image.Render(surface);
   var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(image));
   using(var output=File.Create(filename+".png"))png.Save(output);
 }
 [STAThread] static int Main() {
  Console.OutputEncoding=Encoding.UTF8;
  try {
   var assembly=Assembly.LoadFile(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"DRG Launcher.exe"));
   Console.WriteLine(String.Join(",",assembly.GetManifestResourceNames()));
   var app=new Application();
   var view=Activator.CreateInstance(assembly.GetType("ToSau.Launcher"),true);
   w=(Window)view.GetType().GetField("Window",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(view);
   var shade=Get<Grid>("Shade");
   var options=Get<Grid>("Options");
   var home=Get<Grid>("Home");
   Check(shade.Visibility!=Visibility.Visible,Get<TextBlock>("DialogBody").Text);
   Check(Get<TextBlock>("Author").Text=="Puao","Author");
   Check(home.Visibility==Visibility.Visible && options.Visibility!=Visibility.Visible,"Home");
   Console.WriteLine(Get<TextBlock>("Status").Text);
   Capture("preview");
   Click("More");
   Check(home.Visibility!=Visibility.Visible && options.Visibility==Visibility.Visible,"Menu");
   Capture("settings");
   var rows=Get<StackPanel>("Rows").Children;
   Check(rows.Count==5,"Missing areas");
   foreach(Border b in rows){
    var grid=(Grid)b.Child;
    var button=(Button)grid.Children[2];
    Console.WriteLine(((TextBlock)grid.Children[0]).Text+" -> "+((TextBlock)grid.Children[1]).Text+" -> "+button.Content);
    if(rows.IndexOf(b)==2||!button.IsEnabled)continue;
    button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    Check(shade.Visibility==Visibility.Visible,"Missing dialog");
    Capture("dialog-"+rows.IndexOf(b));
    Click("CloseBox");
    Check(shade.Visibility!=Visibility.Visible,"Close dialog failed");
   }
   Click("Help");
   Capture("help");
   Click("CloseBox");
   Click("Refresh");
   Click("Back");
   Check(options.Visibility!=Visibility.Visible && home.Visibility==Visibility.Visible,"Back");
   Get<Image>("Hero").Source=null;Get<Image>("Logo").Source=null;
   Get<Canvas>("FallbackArt").Visibility=Visibility.Visible;
   Get<StackPanel>("TextLogo").Visibility=Visibility.Visible;
   Capture("fallback");
   w.Close();
   return 0;
  }catch(Exception e){Console.WriteLine(e);return 1;}
 }
}
