using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Globalization;

partial class Dragon {
    PortraitRoom portraitRoom;
    void StudioPanel() {
        if (portraitRoom == null) {
            portraitRoom = new PortraitRoom(this);
            portraitRoom.Closed += delegate { portraitRoom=null; };
            portraitRoom.Show();
        }
        if(portraitRoom.WindowState==WindowState.Minimized) portraitRoom.WindowState=WindowState.Normal;
        portraitRoom.Activate();
    }
    void EndStudio() {
        if(portraitRoom!=null && portraitRoom.IsVisible) portraitRoom.Close();
    }

    sealed class PortraitRoom : Window {
        static readonly string[] poseNames = {"待机","小跑","扑翼","打盹","阿巴阿巴","交替攀爬","发力拉扯","扒窗探头"};
        static readonly string[] themes = {"月光海","蜜桃日落","薄荷汽水","紫藤花园","暖橘山丘","云上晴空"};
        static readonly string[] effects = {"原色","暖光","冰晶","胶片","黑白"};
        static readonly string[] decals = {"星星","爱心","月牙","花朵","无贴纸"};
        static readonly string[] captions = {"今天也要阿巴阿巴","抱走一小片月光","本龙宣布，今天放假","摸鱼也要有仪式感","你的小队友已上线","和你一起发呆","显卡是布丁味的吗","晚安，明天见","先睡五分钟","一只龙的好天气"};
        static readonly string[][] palette = {
            new[]{"#25284E","#9C88CC","#FAEBA4","#514F85","#303765","#F9F7FF"},
            new[]{"#FB9799","#FFE5C6","#FFF7CF","#DD7D94","#8D526D","#5A334D"},
            new[]{"#74D9BF","#FFFAD9","#FFFCBB","#54B5A4","#247A7B","#203F43"},
            new[]{"#ACA2F2","#FFE3FF","#FFF6DA","#9583CB","#695294","#3F325F"},
            new[]{"#FFAC60","#FFE7BB","#FFF5D8","#DA7542","#844B3C","#582F21"},
            new[]{"#7BB9F0","#E3F9FC","#FFF4BF","#508ACD","#334F94","#193866"}
        };
        static readonly Brush TextInk=Paint("#302646"), Secondary=Paint("#776C8F");
        readonly ComboBox pose=new ComboBox(), bg=new ComboBox(), fx=new ComboBox(), sticker=new ComboBox();
        readonly TextBox label=new TextBox();
        readonly TextBlock frameLabel=Small(""), message=Small("");
        readonly Slider frame=new Slider{Minimum=1,Maximum=24,Value=1,TickFrequency=1,IsSnapToTickEnabled=true,SmallChange=1,LargeChange=1};
        readonly CheckBox stamp=new CheckBox{Content="标记日期",IsChecked=true,Foreground=TextInk};
        readonly CheckBox mirror=new CheckBox{Content="左右镜像",Foreground=TextInk};
        readonly Random random=new Random();
        readonly Image preview=new Image {Width=400,Height=500};
        readonly Button copyButton;
        DateTime date=DateTime.Now;
        string lastFile;
        bool ready;
        int cachedPose=-1,cachedFx=-1;
        BitmapSource cached;
        DrawingVisual artwork;

        static TextBlock Small(string s) {
            return new TextBlock{Text=s,FontSize=12,Foreground=Secondary,VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.Wrap};
        }
        static void Caption(StackPanel parent,string s) {
            var t=Small(s);t.Margin=new Thickness(0,12,0,4);parent.Children.Add(t);
        }
        void Selector(StackPanel parent,ComboBox list,string[] values) {
            list.ItemsSource=values;list.SelectedIndex=0;list.FontSize=14;list.Foreground=TextInk;list.Height=31;
            list.Padding=new Thickness(8,4,5,4);list.SelectionChanged+=delegate{Refresh();};parent.Children.Add(list);
        }
        public PortraitRoom(Dragon owner) {
            Owner=owner;Title="阿巴龙  ·  照片亭";
            WindowStartupLocation=WindowStartupLocation.CenterScreen;ResizeMode=ResizeMode.CanMinimize;
            Width=Math.Min(SystemParameters.WorkArea.Width,760);Height=Math.Min(SystemParameters.WorkArea.Height,655);
            ShowInTaskbar=false;Background=Paint("#F4F2FA");FontFamily=new FontFamily("Microsoft YaHei UI");
            var body=new StackPanel { Width=700,Margin=new Thickness(20,14,20,14) };
            Content=new Viewbox{Child=body};
            var head=new DockPanel {Margin=new Thickness(0,0,0,14)};
            head.Children.Add(new TextBlock{Text="白龙照片亭",FontWeight=FontWeights.Bold,FontSize=23,Foreground=TextInk});
            var sub=Small("私人收藏   /   PNG   /   1200 × 1500");sub.HorizontalAlignment=HorizontalAlignment.Right;head.Children.Add(sub);
            body.Children.Add(head);
            var row=new StackPanel{Orientation=Orientation.Horizontal};
            row.Children.Add(preview);
            var opts=new StackPanel {Width=245};
            row.Children.Add(new Border{CornerRadius=new CornerRadius(14),Padding=new Thickness(16,12,16,12),
                Background=Brushes.White,Margin=new Thickness(19,0,0,0),Child=opts,Height=500});
            body.Children.Add(row);
            var bar=new DockPanel();bar.Children.Add(Small("动作"));frameLabel.HorizontalAlignment=HorizontalAlignment.Right;bar.Children.Add(frameLabel);
            bar.Margin=new Thickness(0,0,0,5);opts.Children.Add(bar);Selector(opts,pose,poseNames);
            frame.ValueChanged+=delegate{Refresh();};frame.Margin=new Thickness(0,8,0,0);opts.Children.Add(frame);
            Caption(opts,"背景");Selector(opts,bg,themes);
            Caption(opts,"白龙滤镜");Selector(opts,fx,effects);
            Caption(opts,"贴纸");Selector(opts,sticker,decals);
            Caption(opts,"题字  ·  最多 24 个字符");
            label.Text=captions[0];label.FontSize=14;label.Foreground=TextInk;label.MaxLength=24;
            label.Padding=new Thickness(7);label.TextChanged+=delegate{Refresh();};opts.Children.Add(label);
            var toggles=new System.Windows.Controls.Primitives.UniformGrid{Columns=2,Margin=new Thickness(0,13,0,13)};
            toggles.Children.Add(stamp);toggles.Children.Add(mirror);stamp.Click+=delegate{Refresh();};mirror.Click+=delegate{Refresh();};opts.Children.Add(toggles);
            var buttons=new System.Windows.Controls.Primitives.UniformGrid{Columns=2,Margin=new Thickness(-5,4,0,0)};
            buttons.Children.Add(Btn("随机抽卡",Shuffle));buttons.Children.Add(Btn("保存 PNG",Export,true));opts.Children.Add(buttons);
            var bottom=new DockPanel{Margin=new Thickness(2,11,0,0)};
            copyButton=Btn("复制文件路径",CopyPath);copyButton.IsEnabled=false;DockPanel.SetDock(copyButton,Dock.Right);
            bottom.Children.Add(copyButton);message.Text="拖动滑块挑选动作帧，保存到桌宠目录下的 Photos 文件夹。";bottom.Children.Add(message);body.Children.Add(bottom);
            ready=true;Refresh();
        }

        void Shuffle() {
            ready=false;
            pose.SelectedIndex=random.Next(poseNames.Length);frame.Value=random.Next(1,25);
            bg.SelectedIndex=random.Next(themes.Length);fx.SelectedIndex=random.Next(effects.Length);
            sticker.SelectedIndex=random.Next(decals.Length);mirror.IsChecked=random.Next(2)==0;
            label.Text=captions[random.Next(captions.Length)];date=DateTime.Now;
            ready=true;Refresh();
        }
        static byte Channel(double v) { return (byte)Math.Max(0,Math.Min(255,v+.5)); }
        BitmapSource Portrait(int index,int filter) {
            if(index==cachedPose&&filter==cachedFx&&cached!=null)return cached;
            BitmapSource original=Sprite(index);BitmapSource photo=original;
            if(filter!=0) {
                var raw=new FormatConvertedBitmap(original,PixelFormats.Bgra32,null,0);
                int row=raw.PixelWidth*4;byte[] bytes=new byte[row*raw.PixelHeight];raw.CopyPixels(bytes,row,0);
                for(int i=0;i<bytes.Length;i+=4) {
                    if(bytes[i+3]==0)continue;
                    double b=bytes[i],g=bytes[i+1],r=bytes[i+2],v=.213*r+.715*g+.072*b;
                    switch(filter){
                        case 1:r=r*1.06+6;g=g*.985+3;b*=.90;break;
                        case 2:r*=.91;g=g*1.02+2;b=b*1.05+8;break;
                        case 3:r=.88*r+.08*v+17;g=.85*g+.05*v+13;b=.78*b+.05*v+21;break;
                        case 4:r=g=b=v;break;
                    }
                    bytes[i]=Channel(b);bytes[i+1]=Channel(g);bytes[i+2]=Channel(r);
                }
                photo=BitmapSource.Create(raw.PixelWidth,raw.PixelHeight,96,96,PixelFormats.Bgra32,null,bytes,row);
                photo.Freeze();
            }
            cachedPose=index;cachedFx=filter;cached=photo;return photo;
        }

        static void Word(DrawingContext c,string value,double x,double y,double fs,Brush color,double max) {
            var type=new Typeface(new FontFamily("Microsoft YaHei UI"),FontStyles.Normal,FontWeights.Bold,FontStretches.Normal);
            var f=new FormattedText(value,CultureInfo.CurrentCulture,FlowDirection.LeftToRight,type,fs,color,1.0);
            if(f.Width>max)f.SetFontSize(fs*max/f.Width);
            c.DrawText(f,new Point(x-f.Width/2,y-f.Height/2));
        }
        static void Mark(DrawingContext c,int kind,double x,double y,double scale,double angle,Brush ink) {
            if(kind==4)return;
            c.PushTransform(new TranslateTransform(x,y));c.PushTransform(new RotateTransform(angle));c.PushTransform(new ScaleTransform(scale,scale));
            if(kind==3) {
                for(int i=0;i<5;i++){
                    c.PushTransform(new RotateTransform(i*72));c.DrawEllipse(ink,null,new Point(0,-8),5.4,7);c.Pop();
                }
                c.DrawEllipse(Paint("#FFBC6C"),null,new Point(),4.3,4.3);
            } else {
                string path=kind==0?"M 0,-17 Q 2,-2 14,0 Q 2,2 0,17 Q -2,2 -14,0 Q -2,-2 0,-17 Z":
                    kind==1?"M 0,13 C -33,-8 -7,-21 0,-8 C 10,-22 30,-6 0,13 Z":
                    "M 5,-15 A 15,15 0 1 0 15,6 A 13,13 0 0 1 5,-15 Z";
                c.DrawGeometry(ink,null,Geometry.Parse(path));
            }
            c.Pop();c.Pop();c.Pop();
        }

        void Refresh() {
            if(!ready || pose.SelectedIndex<0||bg.SelectedIndex<0||fx.SelectedIndex<0||sticker.SelectedIndex<0)return;
            int k=(int)frame.Value,index=pose.SelectedIndex*24+k-1,kind=sticker.SelectedIndex;
            frameLabel.Text=k.ToString("00")+" / 24";
            string[] p=palette[bg.SelectedIndex];
            var sky=new LinearGradientBrush((Color)ColorConverter.ConvertFromString(p[0]),(Color)ColorConverter.ConvertFromString(p[1]),90);
            Brush ivory=Paint("#FFFDFA"),accent=Paint(p[2]),far=Paint(p[3]),near=Paint(p[4]),ink=Paint(p[5]);
            var image=Portrait(index,fx.SelectedIndex);
            var visual=new DrawingVisual();
            using(var c=visual.RenderOpen()){
                c.DrawRectangle(ivory,null,new Rect(0,0,400,500));
                c.PushClip(new RectangleGeometry(new Rect(12,12,376,398),7,7));
                c.DrawRectangle(sky,null,new Rect(12,12,376,398));
                c.DrawEllipse(accent,null,new Point(310,109),57,57);
                var dots=new Random(bg.SelectedIndex+2026);
                for(int j=0;j<55;j++){
                    double r=.6+dots.NextDouble()*1.3;
                    c.DrawEllipse(ivory,null,new Point(19+dots.Next(358),53+dots.Next(313)),r,r);
                }
                c.DrawGeometry(far,null,Geometry.Parse("M 10,328 Q 67,259 159,320 Q 218,350 271,309 Q 355,248 390,283 L 390,415 10,415 Z"));
                c.DrawGeometry(near,null,Geometry.Parse("M 10,324 Q 68,292 183,360 Q 251,405 390,305 L 390,415 10,415 Z"));
                for(int j=0;j<14;j++) {
                    double x=16+dots.Next(371);double y=367+dots.Next(44);
                    Mark(c,0,x,y,.14+(.22*dots.NextDouble()),12,accent);
                }
                c.DrawEllipse(Paint("#40212045"),null,new Point(200,369),90,9);
                if(mirror.IsChecked==true)c.PushTransform(new ScaleTransform(-1,1,200,228));
                c.DrawImage(image,new Rect(24,46,352,352));
                if(mirror.IsChecked==true)c.Pop();
                Mark(c,kind,60,108,1.18,-17,accent);
                Mark(c,kind,81,82,.58,14,ivory);
                Mark(c,kind,343,222,.85,20,ivory);
                Mark(c,kind,324,248,.48,-20,accent);
                Word(c,"ABA     /     DRAGON",80,34,11,ink,122);
                Word(c,"NO.  "+(index+1).ToString("000"),344,34,11,ink,70);
                c.Pop();
                string text=label.Text.Replace('\r',' ').Replace('\n',' ').Trim();
                Word(c,text==""?poseNames[pose.SelectedIndex]:text,200,439,22,TextInk,365);
                c.DrawLine(new Pen(Paint("#DED9E9"),1),new Point(26,460),new Point(374,460));
                Word(c,themes[bg.SelectedIndex]+"   /   "+poseNames[pose.SelectedIndex],93,477,11,near,160);
                Word(c,stamp.IsChecked==true?date.ToString("yyyy . MM . dd"):"ABA   STUDIO",326,477,11,near,100);
            }
            artwork=visual;
            var render=new RenderTargetBitmap(400,500,96,96,PixelFormats.Pbgra32);render.Render(visual);
            preview.Source=render;
        }
        void Export() {
            try {
                var root=Path.Combine(home,"Photos");Directory.CreateDirectory(root);
                string filename="Aba-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+"-"+Guid.NewGuid().ToString("N").Substring(0,8)+".png";
                string full=Path.Combine(root,filename);
                var bitmap=new RenderTargetBitmap(1200,1500,288,288,PixelFormats.Pbgra32);
                bitmap.Render(artwork);
                var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));
                using(var stream=new FileStream(full,FileMode.CreateNew,FileAccess.Write,FileShare.None))encoder.Save(stream);
                lastFile=full;copyButton.IsEnabled=true;message.Text="已保存到 Photos / "+filename;
            }catch(Exception e) {message.Text="照片保存失败，"+e.Message;}
        }
        void CopyPath(){
            if(String.IsNullOrEmpty(lastFile))return;
            try { Clipboard.SetText(lastFile);message.Text="已复制上一张照片的路径。"; }
            catch(System.Runtime.InteropServices.ExternalException){message.Text="剪贴板正忙，请再试一次。";}
        }
    }
}

