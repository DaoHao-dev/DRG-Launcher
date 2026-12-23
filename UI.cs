using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.Windows.Threading;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Reflection;
using System.IO;
using System.Text;
using System.Linq;
using Forms=System.Windows.Forms;
namespace ToSau {
internal class Launcher {
    internal Window Window;
    Game game;
    bool busy, running,hasCollection,hasSlot;
    int mode=-1,sub=-1,coop=-1;
    string player;
    Action ok,alt;
    readonly DispatcherTimer timer=new DispatcherTimer();
    readonly TextBlock[] labels=new TextBlock[5];
    readonly Button[] buttons=new Button[5];
    readonly string[] titles={"Việt hóa trực tiếp","Phông chữ tiếng Việt","Phụ đề hội thoại","Trang phục & skin","Phòng 6 người"};
    T Get<T>(string name) where T:FrameworkElement{return (T)Window.FindName(name);}
    static Brush Ink(string s){return (Brush)new BrushConverter().ConvertFromString(s);}
    static TextBlock Text(string s,int size,string col){return new TextBlock{Text=s,FontSize=size,Foreground=Ink(col),VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};}
    void Row(int i){
        var line=new Grid{Height=39};
        foreach(var width in new[]{189,305,148})line.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(width)});
        var title=Text(titles[i],14,"#20392B");
        title.FontWeight=FontWeights.Bold;title.Margin=new Thickness(8,0,0,0);
        line.Children.Add(title);
        var status=labels[i]=Text("",13,"#427239");
        status.FontWeight=FontWeights.SemiBold;
        Grid.SetColumn(status,1);line.Children.Add(status);
        var b=buttons[i]=new Button{Width=140,Height=29,Padding=new Thickness(4,1,4,1)};
        b.Click+=(s,e)=>Handle(i);
        System.Windows.Automation.AutomationProperties.SetHelpText(b,titles[i]);
        Grid.SetColumn(b,2);line.Children.Add(b);
        var item=new Border{Child=line,Background=Brushes.Transparent,CornerRadius=new CornerRadius(8)};
        item.MouseEnter+=(s,e)=>item.Background=Ink("#F1F1DC");
        item.MouseLeave+=(s,e)=>item.Background=Brushes.Transparent;
        Get<StackPanel>("Rows").Children.Add(item);
    }
    void Set(int i,string state,string action,string desc,int value){
        labels[i].Text="●  "+state;
        labels[i].Foreground=Ink(value>0?"#3D7636":value<0?"#986400":"#626F62");
        buttons[i].Content=action;
        buttons[i].Background=Ink(value==0?"#FFE066":"#FFFEF7");
        buttons[i].BorderBrush=Ink("#61705C");
        ((Border)Get<StackPanel>("Rows").Children[i]).ToolTip=desc.Replace("\n"," ");
        buttons[i].IsEnabled=!busy && (i==4 || (mode>=0&&!running&&(i!=2||sub>=0)&&(i!=3||player!=null)));
    }
    void Menu(bool open){
        if(busy || Get<Grid>("Shade").Visibility==Visibility.Visible)return;
        Get<Grid>("Home").Visibility=open?Visibility.Collapsed:Visibility.Visible;
        Get<Grid>("Options").Visibility=open?Visibility.Visible:Visibility.Collapsed;
        Get<Button>(open?"Back":"More").Focus();
    }
    void HomeStatus(){
        bool installed=mode>=0 && (mode&1)!=0;
        string status=game==null?"Chưa tìm thấy game":mode<0?"Bản game chưa hỗ trợ":installed?"Đã cài Việt hóa":"Chưa cài Việt hóa";
        Get<TextBlock>("Status").Text=status;
        Get<System.Windows.Shapes.Ellipse>("Lamp").Fill=Ink(installed?"#47863E":"#B97D22");
        Get<System.Windows.Shapes.Path>("Mark").Data=Geometry.Parse(installed?"M5,11 L9,15 16,6":"M10.5,5 L10.5,11 M10.5,15 L10.5,15.2");
        Get<TextBlock>("PlayText").Text=running?"Game đang chạy":game==null?"Chọn thư mục":"Chơi qua Steam";
        Get<Button>("Play").ToolTip=game==null?"Chọn thư mục Deep Rock Galactic hoặc FSD":"Deep Rock Galactic • Steam";
    }
    internal Launcher(){
        using(var ms=new MemoryStream(Util.Resource("window")))Window=(Window)XamlReader.Load(ms);
        double scale=Math.Min(1,Math.Min((SystemParameters.WorkArea.Width-16)/708,(SystemParameters.WorkArea.Height-16)/350));
        Window.Width=708*scale;Window.Height=350*scale;
        Get<Button>("Exit").Click+=(s,e)=>Window.Close();
        Get<Button>("Minimize").Click+=(s,e)=>Window.WindowState=WindowState.Minimized;
        foreach(var name in new[]{"Drag","MenuDrag","BoxDrag"})
            Get<Grid>(name).MouseLeftButtonDown+=(s,e)=>{if(e.LeftButton==MouseButtonState.Pressed)Window.DragMove();};
        for(int i=0;i<5;i++)Row(i);
        Get<Button>("More").Click+=(s,e)=>Menu(true);
        Get<Button>("Back").Click+=(s,e)=>Menu(false);
        Get<Button>("CloseBox").Click+=(s,e)=>Hide();
        Get<Button>("OK").Click+=(s,e)=>RunOption(ok);
        Get<Button>("Alt").Click+=(s,e)=>RunOption(alt);
        Get<Button>("Play").Click+=(s,e)=>{if(game==null)Locate();else Open("steam://rungameid/548430");};
        Get<Button>("Help").Click+=(s,e)=>Help();
        Get<Button>("Refresh").Click+=(s,e)=>Scan("");
        Get<Button>("Locate").Click+=(s,e)=>Locate();
        Window.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape){if(Get<Grid>("Shade").Visibility==Visibility.Visible)Hide();else if(Get<Grid>("Options").Visibility==Visibility.Visible)Menu(false);e.Handled=true;}};
        Window.Closing+=(s,e)=>{if(busy){e.Cancel=true;Message("Hãy đợi ghi và kiểm tra dữ liệu xong trước khi đóng.");}};
        Window.Closed+=(s,e)=>timer.Stop();
        timer.Interval=TimeSpan.FromSeconds(3);
        timer.Tick+=(s,e)=>{if(!busy && Get<Grid>("Shade").Visibility!=Visibility.Visible && running!=Util.Active())Scan("");};
        Scan("");timer.Start();
    }
    void RunOption(Action a){Hide();try{if(a!=null)a();}catch(Exception e){Error(e);}}
    void Message(string msg){var t=Get<TextBlock>("Info");t.Text=msg;t.ToolTip=msg;}
    void Error(Exception ex){
        var msg=ex is UnauthorizedAccessException?"Windows từ chối ghi vào thư mục game. Kiểm tra quyền truy cập thư mục Steam.":ex.Message;
        Message("Thao tác chưa hoàn tất.");
        Box("Không thể hoàn tất",msg);
    }
    void Hide(){
        Get<Grid>("Shade").Visibility=Visibility.Collapsed;
        Controls(!busy);ok=null;alt=null;
    }
    void Controls(bool enable){
        foreach(var name in new[]{"Play","Locate","Refresh","Help","More","Back"})Get<Button>(name).IsEnabled=enable&&(name!="Play"||!running);
        Get<StackPanel>("Rows").IsEnabled=enable;
        Get<StackPanel>("Chrome").IsEnabled=Get<Grid>("Shade").Visibility!=Visibility.Visible;
    }
    void Box(string title,string body,string action=null,Action yes=null,string other=null,Action more=null){
        Controls(false);
        Get<TextBlock>("DialogTitle").Text=title;
        Get<TextBlock>("DialogBody").Text=body;
        ok=yes;alt=more;
        Get<Button>("OK").Content=action;Get<Button>("OK").Visibility=yes==null?Visibility.Collapsed:Visibility.Visible;
        Get<Button>("Alt").Content=other;Get<Button>("Alt").Visibility=more==null?Visibility.Collapsed:Visibility.Visible;
        Get<Button>("CloseBox").Content=yes==null?"Đóng":"Quay lại";
        Get<Grid>("Shade").Visibility=Visibility.Visible;Get<StackPanel>("Chrome").IsEnabled=false;Get<ScrollViewer>("Scroll").ScrollToTop();Get<Button>("CloseBox").Focus();
    }
    void Open(string path){try{Process.Start(new ProcessStartInfo(path){UseShellExecute=true});}catch(Exception e){Error(e);}}
    void Locate(){
        using(var f=new Forms.FolderBrowserDialog{Description="Chọn Deep Rock Galactic hoặc thư mục FSD",ShowNewFolderButton=false}){
            if(f.ShowDialog()!=Forms.DialogResult.OK)return;
            try{
                var g=Game.Locate(f.SelectedPath);
                if(g==null)throw new IOException("Không tìm thấy tệp game và gói dữ liệu trong thư mục này.");
                Directory.CreateDirectory(Path.GetDirectoryName(Game.Library));File.WriteAllText(Game.Library,g.Root);
                game=g;Scan("");
            }catch(Exception e){Error(e);}
        }
    }
    void Help(){
        string t="Mỗi nút chỉ thay đổi phần bạn chọn. Hãy đóng game trước khi cài. Bấm mũi tên quay lại để chơi qua Steam.\n\nViệt hóa dùng ngôn ngữ English. Bản dịch có hỗ trợ của máy, vẫn còn một số câu tiếng Anh. Tắt Việt hóa và phông chữ để phục hồi gói gốc.\n\nSkin tạo ô ThuSkin từ tiến trình hiện tại. Vào Tùy chọn → Quản lý bản lưu để chọn ô. Không ghi đè ô chính hoặc mở DLC trả phí.\n\nPhòng 6 người là bản thử. Chủ phòng cần UE4SS. Nhấn Ctrl + F6 tại trạm trước khi mở phòng bạn bè. Shift + F6 khôi phục giới hạn cũ.";
        if(game==null){Box("Hướng dẫn",t);return;}
        Box("Hướng dẫn",t,"Kiểm tra dữ liệu",()=>Verify(),"Mở thư mục game",()=>Open(game.Root));
    }
    void Verify(){
        if(!Util.Included("pack")){Box("Bản mã nguồn","Bản này chỉ nhận diện phiên bản. Cần gói dữ liệu riêng để kiểm tra toàn bộ nội dung.");return;}
        if(mode<0){Box("Chưa thể xác minh","Hãy chọn bản Steam 27475788.");return;}
        int original=mode;
        Work("Đang đọc toàn bộ gói",p=>{
            using(var f=File.OpenRead(game.Main))Util.Require(Pack.SpanCopy(f,null,p)==Pack.Modes[original].Hash,"Dữ liệu gói không khớp. Hãy kiểm tra bản cài Steam.");
        },"Đã xác minh toàn bộ tệp dữ liệu game.");
    }
    void Scan(string msg){
        try{
            running=Util.Active();mode=-1;coop=-1;sub=-1;hasSlot=false;hasCollection=false;player=null;
            if(game==null||!File.Exists(game.Main))game=Game.Find();
            var hero=Artwork.Find(game,"library_hero.jpg",1920);
            var logo=Artwork.Find(game,"logo.png",640);
            Get<Image>("Hero").Source=hero;
            Get<Image>("Logo").Source=logo;
            Get<Canvas>("FallbackArt").Visibility=hero==null?Visibility.Visible:Visibility.Collapsed;
            Get<StackPanel>("TextLogo").Visibility=logo==null?Visibility.Visible:Visibility.Collapsed;
            if(game!=null){
                if(game.Supported())mode=Pack.Inspect(game.Main);
                sub=game.Subtitles();coop=game.Coop();player=game.Player();
                if(player!=null&&Util.Included("wardrobe")){
                    hasSlot=File.Exists(game.Slot(player));
                    try{var b=File.ReadAllBytes(player);hasCollection=Wardrobe.Add(b).SequenceEqual(b);}
                    catch(Exception){hasCollection=false;}
                }
            }
            HomeStatus();
            var folder=Get<TextBlock>("Folder");
            folder.Text=game==null?"Chọn thư mục Deep Rock Galactic để bắt đầu.":game.Root;folder.ToolTip=folder.Text;
            bool vi=(mode&1)>0,font=(mode&2)>0;
            Set(0,vi?"Đang dùng":"Chưa cài",vi?"Về tiếng Anh":"Cài Việt hóa","15.454 đoạn đã dịch,\ntích hợp vào game.",vi?1:0);
            Set(1,font?"Đang dùng":"Chưa cài",font?"Về font gốc":"Cài phông chữ","Oswald và Tektur\nhỗ trợ dấu tiếng Việt.",font?1:0);
            Set(2,sub==1?"Đang bật":sub==0?"Đang tắt":"Chưa có cài đặt",sub==1?"Tắt phụ đề":"Bật phụ đề","Hiện lời thoại theo\nngôn ngữ trong game.",sub);
            Set(3,hasSlot?"Đã có ô riêng":player==null?"Thiếu hồ sơ":hasCollection?"Đã có skin":"Chưa tạo ô",hasSlot?"Xem bản lưu":"Tạo ô riêng",hasSlot?"Dùng ô ThuSkin trong Quản lý bản lưu.":hasCollection?"Tạo ô bản lưu riêng\nđể thử trang phục.":"Thêm ngoại hình, skin và phụ kiện cuốc vào ô ThuSkin.",hasSlot||hasCollection?1:player==null?-1:0);
            Set(4,coop==1?"Đã bật":coop==0?"Đang tắt":coop==-2?"Khác phiên bản":"Chưa cài",coop==1?"Tắt co-op":coop==0?"Bật co-op":coop==-2?"Xem chi tiết":"Cài co-op",coop==1?"Chủ phòng nhấn Ctrl + F6 tại trạm trước khi tạo phòng.":"Bản thử nghiệm dùng\nUE4SS và DRGToSau.",coop==-1?0:coop);
            if(!Util.Included("pack")){Missing(0);Missing(1);}
            if(!Util.Included("wardrobe"))Missing(3);
            if(coop==-1&&!Util.Included("runtime"))Set(4,"Cần UE4SS","Xem UE4SS","Cài UE4SS trước khi bật phòng 6 người.",-1);
            if(mode<0)for(int i=0;i<5;i++){labels[i].Text="—";buttons[i].Content="Chưa sẵn sàng";buttons[i].IsEnabled=false;}
            if(running)buttons[4].IsEnabled=false;
            Controls(true);
            Message(!String.IsNullOrEmpty(msg)?msg:mode<0?"Chọn đúng thư mục game để quản lý.":running?"Hãy thoát game để thay đổi từng phần.":"Sẵn sàng. Bạn có thể cài riêng từng mục.");
        }catch(Exception e){mode=-1;HomeStatus();for(int i=0;i<5;i++)buttons[i].IsEnabled=false;Controls(true);Error(e);}
    }
    void Missing(int i){
        Set(i,"Thiếu dữ liệu","Chưa có gói","Cần gói dữ liệu riêng.\nXem tệp README.",-1);
        buttons[i].IsEnabled=false;
    }
    void Handle(int i){
        if(busy || mode<0)return;
        if(i<2){
            int before=mode, after=mode^(1<<i);
            bool on=(after&(1<<i))!=0;
            string caption=i==0?(on?"Cài Việt hóa":"Về tiếng Anh"):(on?"Cài phông chữ":"Về font gốc");
            string detail=(i==0?"Chỉ thay phần văn bản trong game. Giữ lựa chọn English trong cài đặt ngôn ngữ.":"Chỉ thay phông chữ. Khi dùng font gốc, một số chữ tiếng Việt có thể thiếu dấu.");
            Box(caption,detail+"\n\nLauncher sẽ tạo và kiểm tra gói mới trước khi thay tệp chính. Cần khoảng 2,8 GB trống tạm thời. Không thay đổi bản lưu.",caption,()=>Work(caption,p=>game.Change(before,after,p),"Đã cập nhật "+titles[i].ToLower()+"."));return;
        }
        if(i==2){bool next=sub==0; Work("Đang cập nhật phụ đề",p=>game.SetSub(next),next?"Đã bật phụ đề.":"Đã tắt phụ đề.");return;}
        if(i==3){
            if(hasSlot){Box("Ô ThuSkin đã tồn tại","Vào Tùy chọn → Quản lý bản lưu → ThuSkin. Chọn lại bản chính để quay về tiến trình cũ. Launcher không ghi đè ô đã có.","Mở bản lưu",()=>Open(game.Saves));return;}
            Box("Tạo ô ThuSkin", "Sao chép tiến trình hiện tại sang một ô riêng, bổ sung các món còn thiếu từ bộ 742 món ngoại hình, 526 skin, 149 bộ phận cuốc và 44 tư thế. DLC trả phí không được mở.\n\nBản chính được sao lưu trong FSD\\Saved\\DRGLauncher\\Backup. Steam Cloud có thể đồng bộ ô mới.","Tạo ô riêng",()=>Work("Đang tạo ô riêng",p=>game.NewSlot(),"Đã tạo ThuSkin. Hãy chọn ô này trong Quản lý bản lưu."));return;
        }
        if(coop==-2){
            Box("Kiểm tra trình nạp","Đã có tập lệnh khác hoặc thiếu tệp UE4SS. Launcher giữ nguyên các tệp này.","Mở thư mục",()=>Open(game.Bin));return;
        }
        if(coop==-1){
            if(!Util.Included("runtime")){
                Box("Cài UE4SS","Bản mã nguồn không tích hợp trình nạp. Cài UE4SS theo tài liệu của dự án rồi nhấn Quét lại.","Trang UE4SS",()=>Open("https://github.com/UE4SS-RE/RE-UE4SS/releases"));return;
            }
            Box("Cài phòng 6 người","Cài UE4SS 4.0.0 và DRGToSau vào FSD\\Binaries\\Win64. Trình nạp của bên thứ ba sẽ chạy cùng game. Không cài các mod mẫu.\n\nBản thử chưa được kiểm chứng trong trận 6 người. Có thể gặp lỗi khởi động hoặc không mở đủ chỗ. Không dùng cùng More Players Balanced.\n\nSau khi cài, chủ phòng nhấn Ctrl + F6 tại trạm. Để hoàn tác, thoát game rồi chọn Tắt co-op.","Cài UE4SS và co-op",()=>Work("Đang cài co-op",p=>game.InstallRuntime(),"Đã cài co-op. Nhấn Ctrl + F6 tại trạm trước khi tạo phòng."),"Xem nguồn UE4SS",()=>Open("https://github.com/UE4SS-RE/RE-UE4SS/releases/tag/v4.0.0"));return;
        }
        bool enable=coop==0;
        Box(enable?"Bật phòng 6 người":"Tắt phòng 6 người",enable?"Launcher sẽ chép DRGToSau vào Mods của UE4SS và bật trong mods.txt. Tại trạm, nhấn Ctrl + F6 trước khi tạo phòng bạn bè. Không chạy cùng More Players Balanced.\n\nChưa thử kết nối 6 máy thật.":"Tắt DRGToSau trong mods.txt. Các mod khác và UE4SS được giữ nguyên.",enable?"Cài và bật":"Tắt co-op",()=>Work("Đang cập nhật co-op",p=>game.SetCoop(enable),"Đã cập nhật phòng 6 người."));
    }
    async void Work(string label,Action<Action<int>> action,string success){
        busy=true;Controls(false);
        int shown=-1;
        Action<int> report=x=>{if(x==shown)return;shown=x;Window.Dispatcher.Invoke(new Action(()=>{Get<Border>("Indicator").Width=6.42*x;Message(label+"  •  "+x+"%");}));};
        Message(label+"…");
        Exception error=null;
        try{await Task.Run(()=>action(report));}catch(Exception e){error=e;}
        busy=false;Get<Border>("Indicator").Width=0;
        Scan(error==null?success:"");if(error!=null)Error(error);
    }
}
}
