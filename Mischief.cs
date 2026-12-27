using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

partial class Dragon {
    PrankStage skit;
    bool PrankOpen {get{return skit!=null;}}
    void EndPrank(){if(skit!=null)skit.Close();}
    void Prank(int kind) {
        if(PrankOpen||kind<0||kind>=5||!IsVisible||WindowState==WindowState.Minimized)return;
        var scene=new PrankStage(this,kind);
        skit=scene;
        scene.Closed+=delegate{if(skit==scene)skit=null;};
        try {scene.Show();} catch {skit=null;throw;}
    }
    sealed class PrankStage:Window {
        static readonly string[] names={"显卡大逃亡","龙脑接线员","布丁传送带","阿巴翻译局","龙窝发工资"};
        static readonly string[] rules={"点中偷跑的显卡三次，别让龙把它啃了！","按下开关会翻转自己和相邻的灯。全亮即可。","只点布丁，收齐 4 份。吃显卡会扣一份！","按原话的顺序点词，把龙语翻译回来。","选一份工资袋，今天的薪水由龙爪决定。"};
        readonly Dragon owner;
        readonly int kind;
        readonly Random random=new Random();
        readonly DispatcherTimer clock=new DispatcherTimer();
        readonly Stopwatch elapsed=new Stopwatch();
        readonly Canvas play=new Canvas{Width=360,Height=109,ClipToBounds=true};
        readonly Border rail=new Border{CornerRadius=new CornerRadius(2),HorizontalAlignment=HorizontalAlignment.Left,Height=4};
        readonly TextBlock message=Text("",13,"#FDE5A0",false);
        readonly TextBlock count=Text("25 s",12,"#DDD2FF",false);
        readonly Brush ink=Paint("#2F2648"), pearl=Paint("#F3EEFF"), mint=Paint("#79F0CF"),violet=Paint("#DFCAFF"),rose=Paint("#FFB8C9"),gold=Paint("#FFDA8B");
        readonly Button[] pieces=new Button[6];
        double seconds,doneAt=25,spin=-1;
        int score,wire,paid,rollTarget;
        bool done;
        string[] words;
        RotateTransform fan1,fan2;
        readonly bool[] fruit=new bool[5];
        readonly double[] belt=new double[5];

        static TextBlock Text(string value,int size,string color,bool bold){
            return new TextBlock{Text=value,Foreground=Paint(color),FontSize=size,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center};
        }
        static void Put(Canvas scene,UIElement node,double x,double y){
            Canvas.SetLeft(node,x);Canvas.SetTop(node,y);scene.Children.Add(node);
        }
        Button Piece(int i,object caption,double x,double y,double width,double height,Brush bg,Action<int> press){
            var b=new Button{Content=caption,Width=width,Height=height,Background=bg,Foreground=ink,BorderThickness=new Thickness(0),Padding=new Thickness(0),Cursor=Cursors.Hand,FontSize=15,FontWeight=FontWeights.SemiBold,Focusable=false};
            b.Click+=delegate{if(!done&&elapsed.Elapsed.TotalSeconds<25)press(i);};pieces[i]=b;Put(play,b,x,y);return b;
        }
        public PrankStage(Dragon parent,int index){
            owner=parent;kind=index;Owner=parent;Title="阿巴龙游戏 · "+names[index];
            WindowStyle=WindowStyle.None;AllowsTransparency=true;ResizeMode=ResizeMode.NoResize;
            ShowActivated=false;ShowInTaskbar=false;Topmost=true;Background=Brushes.Transparent;
            var area=SystemParameters.WorkArea;
            Width=Math.Min(400,area.Width);Height=Math.Min(272,area.Height);
            Left=Clamp(parent.Left+parent.Width/2<area.Left+area.Width/2?area.Right-Width-26:area.Left+26,area.Left,area.Right-Width);
            Top=Clamp(area.Bottom-Height-30,area.Top,area.Bottom-Height);
            FontFamily=new FontFamily("Microsoft YaHei UI");
            var root=new Canvas{Width=400,Height=272};
            var bg=new LinearGradientBrush(Color.FromRgb(70,53,110),Color.FromRgb(32,27,62),74);
            Put(root,new Border{Width=400,Height=272,CornerRadius=new CornerRadius(22),BorderThickness=new Thickness(1),BorderBrush=Paint("#A893D5"),Background=bg},0,0);
            var drag=new Border{Width=344,Height=62,Background=Brushes.Transparent,Cursor=Cursors.SizeAll};
            drag.MouseLeftButtonDown+=delegate{if(Mouse.LeftButton==MouseButtonState.Pressed)DragMove();};
            Put(root,new Image{Source=Sprite(99),Width=59,Height=59},9,5);
            Put(root,Text("阿巴龙游戏   /   0"+(kind+1),11,"#D7C7FF",false),72,10);
            Put(root,Text(names[kind],20,"#FFFFFF",true),71,26);
            Put(root,count,300,21);Put(root,drag,0,0);
            var exit=Btn("×",Close);
            exit.FontSize=20;exit.Height=30;exit.Width=30;exit.Padding=new Thickness(0,-2,0,1);exit.Margin=new Thickness(0);exit.ToolTip="关闭小游戏";
            System.Windows.Automation.AutomationProperties.SetName(exit,"关闭小游戏");Put(root,exit,352,15);
            Put(root,Text(rules[kind],13,"#EEE7FF",false),20,69);
            Put(root,new Border{Width=372,Height=115,Background=Paint("#211B3D"),CornerRadius=new CornerRadius(14)},14,97);
            Put(root,play,20,100);Put(root,message,20,222);
            Put(root,new Border{Width=360,Height=4,CornerRadius=new CornerRadius(2),Background=Paint("#5B5078")},20,252);
            rail.Background=mint;rail.Width=360;Put(root,rail,20,252);
            Content=new Viewbox{Child=root};
            PreviewKeyDown+=(o,e)=>{if(e.Key==Key.Escape)Close();};
            switch(kind){case 0:Gpu();break;case 1:Wire();break;case 2:Belt();break;case 3:Translate();break;default:Pay();break;}
            clock.Interval=TimeSpan.FromMilliseconds(32);clock.Tick+=delegate{Pulse();};
            Loaded+=delegate{elapsed.Start();clock.Start();};Closed+=delegate{clock.Stop();elapsed.Stop();};
        }
        void Win(string result,int coins){
            if(done)return;
            done=true;doneAt=Math.Min(25,elapsed.Elapsed.TotalSeconds+3.2);
            owner.Reward(names[kind],coins);message.Text=result+"   +"+coins+" 金币";message.Foreground=mint;
            play.IsHitTestVisible=false;count.Text="完成";rail.Width=360;rail.Background=gold;
        }
        void Pulse(){
            seconds=elapsed.Elapsed.TotalSeconds;
            if(seconds>=doneAt){Close();return;}
            if(done)return;
            rail.Width=Math.Max(0,(25-seconds)*14.4);count.Text=((int)Math.Ceiling(25-seconds))+" s";
            if(kind==0){
                fan1.Angle=fan2.Angle=seconds*240;
                Canvas.SetLeft(pieces[0],121+116*Math.Sin(seconds*(1.16+score*.31)));
                Canvas.SetTop(pieces[0],28+25*Math.Cos(seconds*2.03));
            }else if(kind==2){
                for(int i=0;i<5;i++){
                    double pos=((seconds*87+500-i*100)%500)-70;
                    if(pos+20<belt[i])Refill(i);
                    belt[i]=pos;Canvas.SetLeft(pieces[i],pos);
                }
            }else if(kind==4&&spin>=0){
                double interval=seconds-spin;
                if(interval>=.94||seconds>24.8){
                    pieces[paid].Content="+"+rollTarget+" 金币";pieces[paid].Background=mint;
                    Win(rollTarget>=12?"本月最佳龙骑士！":"阿巴财务已打款。",rollTarget);
                }else pieces[paid].Content="+"+random.Next(1,21);
            }
        }
        RotateTransform Fan(Canvas card,int x){
            var disk=new Canvas{Width=36,Height=36,RenderTransformOrigin=new Point(.5,.5)};
            var rt=new RotateTransform();disk.RenderTransform=rt;
            Put(disk,new Ellipse{Width=36,Height=36,Fill=ink},0,0);
            for(int i=0;i<6;i++)Put(disk,new Rectangle{Width=5,Height=14,RadiusX=2,RadiusY=2,Fill=mint,RenderTransform=new RotateTransform(i*60,0,15)},18,3);
            Put(disk,new Ellipse{Width=8,Height=8,Fill=gold},14,14);Put(card,disk,x,4);return rt;
        }
        void Gpu(){
            var card=new Canvas{Width=104,Height=48};
            fan1=Fan(card,7);fan2=Fan(card,57);
            Put(card,new Rectangle{Width=67,Height=4,Fill=gold},15,43);
            Piece(0,card,121,28,118,54,mint,delegate{
                if(++score==3)Win("显卡保住了，龙没吃饱。",9);
                else message.Text="抢救进度   "+score+" / 3     它加速了！";
            });
            message.Text="抢救进度   0 / 3     抓住它！";
        }
        int Wires(int index){return (7<<index)>>1 & 31;}
        void Wire(){

            // Generate from the solved board so even a singular lamp matrix has a solution.
            wire=31;for(int j=0;j<5;j++)if(random.Next(2)>0)wire^=Wires(j);
            if(wire==31)wire^=Wires(2);
            for(int i=0;i<5;i++)Piece(i,"",9+i*70,19,62,70,pearl,n=>{
                score++;wire^=Wires(n);WirePaint();if(wire==31)Win("龙脑上线！用了 "+score+" 步。",score<=5?14:9);
            });
            WirePaint();
        }
        void WirePaint(){
            for(int j=0;j<5;j++){
                bool lit=(wire&(1<<j))!=0;pieces[j].Background=lit?mint:Paint("#B9B1D5");
                pieces[j].Content=lit?"亮":"暗";pieces[j].Foreground=lit?ink:Brushes.Black;
            }
            message.Text="已按 "+score+" 次    ·    五步内修好有额外奖金";
        }
        void Refill(int index){
            fruit[index]=(index%2)==0;
            pieces[index].Content=fruit[index]?"布丁":"显卡";
            pieces[index].Background=fruit[index]?gold:violet;pieces[index].Visibility=Visibility.Visible;
        }
        void Belt(){
            Put(play,new Rectangle{Width=360,Height=10,Fill=Paint("#564B78")},0,77);
            for(int j=0;j<15;j++)Put(play,new Ellipse{Width=6,Height=6,Fill=violet},8+j*24,79);
            for(int i=0;i<5;i++){
                Piece(i,"",-70,19,71,56,gold,n=>{
                    score=Math.Max(0,score+(fruit[n]?1:-1));
                    pieces[n].Visibility=Visibility.Hidden;
                    message.Text=(fruit[n]?"好吃！":"这块怎么嚼不动？")+"    "+score+" / 4";
                    if(score==4)Win("肚子满意，显卡平安。",10);
                });
                Refill(i);
            }
            message.Text="布丁   0 / 4    ·    小心紫色的显卡";
        }
        void Translate(){
            string[] lines={"今天|我把|显卡|当成|布丁|吃了","它说|阿巴|其实|就是|想你|了呀","不要|告诉|主人|我在|偷偷|摸鱼","这次|一定|认真|工作|五|分钟"};
            words=lines[random.Next(lines.Length)].Split('|');
            Put(play,Text("原话    "+string.Join("",words),15,"#FAECDA",true),12,12);
            int[] order={0,1,2,3,4,5};
            for(int j=5;j>0;j--){int swap=random.Next(j+1);int t=order[j];order[j]=order[swap];order[swap]=t;}
            for(int j=0;j<6;j++)Piece(order[j],words[order[j]],6+j*59,46,53,49,pearl,n=>{
                if(n<score)return;
                if(n!=score){message.Text="下一块是「"+words[score]+"」，再试试！";return;}
                pieces[n].Background=mint;score++;
                message.Text="已翻译   "+score+" / 6";
                if(score==6)Win("龙语八级！翻译完成。",8);
            });
            message.Text="已翻译   0 / 6";
        }
        void Pay(){
            string[] envelopes={"龙角津贴","呆毛补贴","摸鱼奖金"};
            for(int i=0;i<3;i++)Piece(i,envelopes[i],9+i*117,14,107,81,i==0?gold:i==1?rose:violet,n=>{
                if(spin>=0)return;
                spin=elapsed.Elapsed.TotalSeconds;paid=n;rollTarget=random.Next(4,17);
                for(int k=0;k<3;k++)if(k!=n)pieces[k].Opacity=.33;
                message.Text="正在清点金币……";
                if(spin>24){pieces[n].Content="+"+rollTarget+" 金币";Win("阿巴财务已打款。",rollTarget);}
            });
            message.Text="免费拆一袋    ·    每袋 4 到 16 金币";
        }
    }
}

