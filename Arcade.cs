using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

partial class Dragon {
    DragonRoom dragonRoom;

    void ArcadePanel() {
        if (dragonRoom == null) {
            dragonRoom = new DragonRoom(this);
            dragonRoom.Closed += delegate { dragonRoom = null; };
            dragonRoom.Show();
        }
        if (dragonRoom.WindowState == WindowState.Minimized) dragonRoom.WindowState = WindowState.Normal;
        dragonRoom.Activate();
    }

    void EndArcade() {
        if (dragonRoom != null) { dragonRoom.StopGame(); if (dragonRoom.IsVisible) dragonRoom.Close(); }
    }

    sealed class DragonRoom : Window {
        readonly Dragon dragon;
        readonly DispatcherTimer pulse = new DispatcherTimer();
        readonly Stopwatch watch = new Stopwatch();
        readonly Random dice = new Random();
        readonly GameBoard board;
        readonly TextBlock scoreLabel, bestLabel, clockLabel, hint, footer;
        readonly Button[] tabs = new Button[4];
        readonly Button action, cancel;
        readonly string path = Path.Combine(home, "arcade-scores.txt");
        readonly int[] records = new int[4];
        static readonly string[] titles = { "接星星", "翻牌配对", "龙爪反应", "月光校准" };
        static readonly string[] rules = {
            "移动鼠标或按左右键接星星。粉色尖刺会扣分，连续接住有加成。",
            "翻开相同图案的两张牌。记住开局亮牌的位置，越快配完奖励越高。",
            "看到白龙立刻点它！也可以按数字键 1 到 9，点错会断连击。",
            "光标进入蓝色区域时按空格或点击画面。越靠近金线分数越高。"
        };
        static readonly int[] duration = { 30, 65, 25, 30 };
        enum Stage { Ready, Playing, Paused, Results }
        Stage stage;
        int game, score, streak, hits, misses, attempts;
        double previous, next, deadline, roundDuration, cursor, hero, target, lockTime;
        int active, oldActive, first, second;
        readonly int[] cards = new int[16];
        readonly bool[] matched = new bool[16];
        readonly List<SkyDrop> drops = new List<SkyDrop>();
        readonly List<Spark> sparks = new List<Spark>();
        string result, detail;
        bool saved = true;
        double TimeNow { get { return watch.Elapsed.TotalSeconds; } }
        double Remaining { get { return Math.Max(0, duration[game] - TimeNow); } }
        sealed class SkyDrop { public double x,y,dy; public bool thorn; }
        sealed class Spark { public double x,y,born; public string text; public Brush ink; }
        static readonly Brush Snow = Paint("#FCFAFF"), Muted = Paint("#C2BADF"), Gold = Paint("#FFDA84"),
            Cyan = Paint("#79EEE5"), Coral = Paint("#FF91AD"), Grape = Paint("#292545"), Plum = Paint("#40395E"),
            Purple = Paint("#9586E8"), Night = Paint("#201C39"), Silver = Paint("#E6E1F4");

        static TextBlock Label(string text, double size, Brush color, bool bold) {
            return new TextBlock { Text = text, FontSize = size, Foreground = color,
                FontWeight = bold ? FontWeights.Bold : FontWeights.Normal, VerticalAlignment = VerticalAlignment.Center };
        }
        static Border Pane(UIElement child, Brush bg, int margin, int radius) {
            return new Border { Child = child, Background = bg, Padding = new Thickness(margin), CornerRadius = new CornerRadius(radius) };
        }
        static TextBlock Counter(Grid row, string title, int column, Brush color) {
            row.ColumnDefinitions.Add(new ColumnDefinition());
            StackPanel pair = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            pair.Children.Add(Label(title+"   ",12,Muted,false));
            TextBlock value = Label("0",18,color,true);
            pair.Children.Add(value);
            Grid.SetColumn(pair,column);row.Children.Add(pair);return value;
        }

        public DragonRoom(Dragon owner) {
            dragon = owner; Owner = owner;
            Title = "阿巴龙  ·  星夜游乐厅";
            Rect box = SystemParameters.WorkArea;
            Width = Math.Min(650, box.Width); Height = Math.Min(636, box.Height);
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = Paint("#F5F3FC"); FontFamily = new FontFamily("Microsoft YaHei UI");
            ResizeMode = ResizeMode.CanMinimize; ShowInTaskbar = false;
            StackPanel main = new StackPanel { Width = 590, Margin = new Thickness(20,13,20,15) };
            Content = new Viewbox { Stretch = Stretch.Uniform, Child = main };
            DockPanel head = new DockPanel();
            head.Children.Add(new Image { Source=Sprite(50), Width=55, Height=55 });
            head.Children.Add(Label(" 星夜游乐厅",23,Night,true));
            var tag = Pane(Label("完成挑战赢金币",12,Grape,true),Paint("#FFEAC1"),8,11);
            tag.VerticalAlignment = VerticalAlignment.Center;tag.HorizontalAlignment=HorizontalAlignment.Right;
            head.Children.Add(tag);main.Children.Add(head);
            var nav = new System.Windows.Controls.Primitives.UniformGrid { Columns=4, Margin=new Thickness(-5,8,0,9) };
            for (int i=0; i<4; ++i) {
                int slot=i;
                tabs[i] = Btn((i+1).ToString("00")+"    "+titles[i],delegate{ SelectGame(slot); });
                nav.Children.Add(tabs[i]);
            }
            main.Children.Add(nav);
            hint=Label("",14,Plum,false);hint.Margin=new Thickness(5,2,0,12);main.Children.Add(hint);
            Grid stats = new Grid { Height=44 };
            scoreLabel=Counter(stats,"得分",0,Gold);
            bestLabel=Counter(stats,"最佳",1,Snow);
            clockLabel=Counter(stats,"倒计时",2,Cyan);
            board=new GameBoard(this);
            StackPanel gameStack=new StackPanel();
            gameStack.Children.Add(stats); gameStack.Children.Add(board);
            main.Children.Add(Pane(gameStack,Night,8,18));
            DockPanel bottom=new DockPanel { Margin=new Thickness(2,12,0,0) };
            action=Btn("开始",Toggle,true); action.Width=108;
            cancel=Btn("结束本局",Abandon);cancel.Width=99;
            DockPanel.SetDock(action,Dock.Right);bottom.Children.Add(action);
            DockPanel.SetDock(cancel,Dock.Right);bottom.Children.Add(cancel);
            footer=Label("",13,Plum,true);footer.TextWrapping=TextWrapping.Wrap;bottom.Children.Add(footer);
            main.Children.Add(bottom);
            ReadScores();
            SelectGame(0);
            PreviewKeyDown += Keys;
            Deactivated += delegate{ if(stage==Stage.Playing)Toggle(); };
            Closed += delegate { watch.Stop();pulse.Stop(); };
            pulse.Interval = TimeSpan.FromMilliseconds(20);
            pulse.Tick += delegate { Advance(); };
        }

        public void StopGame() { watch.Stop();pulse.Stop(); }
        void ReadScores() {
            try {
                if (!File.Exists(path)) return;
                var a = File.ReadAllLines(path);
                for(int i=0;i<Math.Min(a.Length,4);i++) {
                    int value;if(int.TryParse(a[i],out value)&&value>=0)records[i]=value;
                }
            } catch(IOException) { saved=false; } catch(UnauthorizedAccessException) { saved=false; }
        }
        void WriteScores() {
            try { File.WriteAllLines(path,Array.ConvertAll(records,i=>i.ToString()));saved=true; }
            catch(IOException) { saved=false; } catch(UnauthorizedAccessException) { saved=false; }
        }

        void SelectGame(int index) {
            if(stage==Stage.Playing || stage==Stage.Paused)return;
            game=index;stage=Stage.Ready;score=0;
            for(int i=0;i<4;i++) tabs[i].Background = i==game ? Paint("#CABCFB") : Silver;
            watch.Reset();hint.Text=rules[game]; Refresh();
        }
        void Refresh() {
            bool running=stage==Stage.Playing;
            bool locked=running || stage==Stage.Paused;
            for(int i=0;i<4;i++) tabs[i].IsEnabled=!locked;
            action.Content=running?"暂停  P":stage==Stage.Paused?"继续  P":stage==Stage.Results?"再来一局":"开始挑战";
            cancel.Visibility=locked?Visibility.Visible:Visibility.Collapsed;
            string text;
            if(stage==Stage.Paused)text="已暂停，继续后恢复计时。";
            else if(stage==Stage.Ready)text="空格开始   ·   P 暂停   ·   切换窗口自动暂停";
            else if(stage==Stage.Results)text=saved?"已结算   ·   选一个游戏继续挑战":"本局已结算，最高分暂时无法保存。";
            else if(game==0)text="接住 "+hits+" 颗    ·    连击 "+streak+"    ·    碰刺 "+misses;
            else if(game==1)text=TimeNow<2?"记住这 8 对图案！":"已配对 "+hits+" / 8    ·    尝试 "+attempts+" 次";
            else if(game==2)text="命中 "+hits+" 次    ·    连击 "+streak+"    ·    漏掉 "+misses;
            else text="校准 "+attempts+" / 10    ·    完美 "+hits+" 次";
            if(footer.Text!=text)footer.Text=text;
            scoreLabel.Text=score.ToString();bestLabel.Text=records[game].ToString();
            clockLabel.Text=((int)Math.Ceiling(Remaining)).ToString()+" 秒";
            clockLabel.Foreground=Remaining<=5?Coral:Cyan;
            board.InvalidateVisual();
        }
        void Toggle() {
            if(stage==Stage.Playing) {
                stage=Stage.Paused;watch.Stop();pulse.Stop();
            } else {
                if(stage!=Stage.Paused)ResetMatch();
                stage=Stage.Playing;watch.Start();pulse.Start();board.Focus();
            }
            Refresh();
        }
        void ResetMatch() {
            watch.Reset();score=streak=attempts=hits=misses=0;
            previous=next=lockTime=0;hero=287;
            first=second=active=oldActive=-1;
            drops.Clear();sparks.Clear();
            for(int i=0;i<16;i++){cards[i]=i/2;matched[i]=false;}
            for(int i=15;i>0;--i){
                int j=dice.Next(i+1);int tmp=cards[j];cards[j]=cards[i];cards[i]=tmp;
            }
            SetTarget();
        }
        void Abandon() {
            watch.Reset();pulse.Stop();stage=Stage.Ready;SelectGame(game);
        }
        void FinishMatch() {
            if(stage!=Stage.Playing)return;
            watch.Stop();pulse.Stop();stage=Stage.Results;
            int pay=0;
            if(game==0&&hits>0)pay=Math.Min(18,2+score/34);
            if(game==1&&hits>0)pay=hits==8?Math.Min(18,12+(int)Remaining/9):hits;
            if(game==2&&hits>0)pay=Math.Min(18,2+score/35);
            if(game==3&&score>0)pay=Math.Min(18,2+score/54);
            bool best=score>records[game];
            if(best){records[game]=score;WriteScores();}
            result=(best?"新纪录！  ":game==1&&hits==8?"全部配对！  ":"挑战结束  ")+score+" 分";
            detail=pay>0?"获得 "+pay+" 枚金币":"下次再试一次吧";
            if(pay>0)dragon.Reward("小游戏",pay);
            Refresh();
        }

        void Keys(object sender,KeyEventArgs e) {
            if(Keyboard.Modifiers!=ModifierKeys.None)return;
            if(e.Key==Key.P || e.Key==Key.Space) {
                e.Handled=true;if(e.IsRepeat)return;
                if(stage!=Stage.Playing || e.Key==Key.P)Toggle();
                else if(game==3)Strike();
            } else if(game==2&&stage==Stage.Playing) {
                int k=(int)e.Key-(int)Key.D1;
                if(k<0||k>8)k=(int)e.Key-(int)Key.NumPad1;
                if(k>=0&&k<=8){e.Handled=true;if(!e.IsRepeat)Tap(k);}
            }
        }
        void Flash(double x,double y,string text,Brush ink) {
            sparks.Add(new Spark{x=x,y=y,born=TimeNow,text=text,ink=ink});
        }
        void Advance() {
            if(stage!=Stage.Playing)return;
            if(Remaining<=0){FinishMatch();return;}
            double now=TimeNow;
            double dt=Math.Min(.10,now-previous);previous=now;
            if(game==0) {
                int dir=(Keyboard.IsKeyDown(Key.Right)?1:0)-(Keyboard.IsKeyDown(Key.Left)?1:0);
                hero=Clamp(hero+dt*dir*435,41,533);
                if(now>=next) {
                    bool bad=now>2 && dice.Next(5)==0;
                    drops.Add(new SkyDrop{x=dice.Next(30,545),y=-15,dy=dice.Next(115,151)+now*3.9,thorn=bad});
                    next=now+.59-now*.009;
                }
                for(int i=drops.Count-1;i>=0;--i) {
                    var d=drops[i];d.y+=d.dy*dt;
                    if(d.y>235&&d.y<301&&Math.Abs(d.x-hero)<47) {
                        if(d.thorn) {
                            score=Math.Max(0,score-15);misses++;streak=0;Flash(d.x,233,"-15",Coral);
                        } else {
                            int add=10+Math.Min(10,streak/3*2);
                            hits++;streak++;score+=add;Flash(d.x,233,"+"+add,Gold);
                        }
                        drops.RemoveAt(i);
                    } else if(d.y>340){if(!d.thorn)streak=0;drops.RemoveAt(i);}
                }
            } else if(game==1) {
                if(second>=0&&now>=lockTime)first=second=-1;
            } else if(game==2) {
                if(active>=0&&now>=deadline){misses++;streak=0;active=-1;next=now+.14;}
                if(active<0&&now>=next) {
                    do {active=dice.Next(9);}while(active==oldActive);
                    oldActive=active;roundDuration=1.29-.026*now;deadline=now+roundDuration;
                }
            } else {
                cursor=287+241*Math.Sin((now-next)*(2.33+attempts*.157));
            }
            sparks.RemoveAll(s=>now-s.born>.57);
            Refresh();
        }
        void Flip(int index) {
            if(stage!=Stage.Playing||Remaining<=0||TimeNow<2||second>=0||matched[index]||first==index)return;
            if(first<0)first=index;
            else {
                attempts++;
                if(cards[first]==cards[index]) {
                    matched[first]=matched[index]=true;
                    hits++;first=-1;
                    score+=50;
                    if(hits==8) {
                        score+=(int)Remaining*5+Math.Max(0,16-attempts)*5;FinishMatch();return;
                    }
                } else { second=index;lockTime=TimeNow+.62; }
            }
            Refresh();
        }
        void Tap(int k) {
            double now=TimeNow;
            if(stage!=Stage.Playing||active<0||now>=deadline||Remaining<=0)return;
            bool good=k==active;
            int points=good?10+(int)((deadline-now)*10)+Math.Min(streak,10):-5;
            if(good){streak++;hits++;}else{streak=0;misses++;}
            score=Math.Max(0,score+points);
            Flash(151+136*(k%3),64+102*(k/3),good?"+"+points:"-5",good?Gold:Coral);
            active=-1;next=now+.24+dice.NextDouble()*.18;Refresh();
        }
        void SetTarget() {
            double n=TimeNow;
            next=n;lockTime=n+.20;cursor=287;
            target=287+(dice.Next(2)==0?-1:1)*dice.Next(60,196);
        }
        void Strike() {
            if(stage!=Stage.Playing||TimeNow<lockTime||Remaining<=0)return;
            double error=Math.Abs(cursor-target);
            int points=error<=10?100:error<=45-attempts*1.5?60:0;
            if(points==100)hits++;
            attempts++;score+=points;
            Flash(cursor,187,points==100?"完美 +100":points==60?"命中 +60":"偏了",points>0?Gold:Coral);
            if(attempts>=10)FinishMatch();else SetTarget();
            Refresh();
        }

        sealed class GameBoard : FrameworkElement {
            readonly DragonRoom a;
            readonly Typeface typeface = new Typeface(new FontFamily("Microsoft YaHei UI"),FontStyles.Normal,FontWeights.Bold,FontStretches.Normal);
            readonly Brush nightSky = new LinearGradientBrush(Color.FromRgb(40,35,76),Color.FromRgb(68,56,113),90);
            readonly Brush veil=Paint("#DF1E1936");
            readonly Brush[] hues={Gold,Cyan,Coral,Paint("#C5B6FF"),Paint("#FFE3ED"),Paint("#A0DBFF"),Paint("#A8F7A4"),Paint("#FFA981")};
            readonly string[] glyphs={"星","月","花","夜","雪","海","叶","火"};
            readonly Point[] sky=new Point[58];
            public GameBoard(DragonRoom room) {
                a=room;Width=574;Height=327;ClipToBounds=true;Focusable=true;
                var r=new Random(369);
                for(int i=0;i<sky.Length;i++)sky[i]=new Point(r.Next(6,568),r.Next(6,320));
                MouseMove+=(s,e)=>{if(a.stage==Stage.Playing&&a.game==0)a.hero=Clamp(e.GetPosition(this).X,41,533);};
                MouseLeftButtonDown+=ClickBoard;
            }
            void ClickBoard(object sender, MouseButtonEventArgs e) {
                Point p=e.GetPosition(this);e.Handled=true;
                if(a.stage!=Stage.Playing){if(e.ClickCount==1)a.Toggle();return;}
                if(a.game==1){
                    for(int k=0;k<16;k++)if(CardRect(k).Contains(p)){a.Flip(k);return;}
                } else if(a.game==2){
                    for(int k=0;k<9;k++)if(Pad(k).Contains(p)){a.Tap(k);return;}
                } else if(a.game==3)a.Strike();
            }
            void Text(DrawingContext c,string text,double x,double y,double size,Brush ink) {
                var t=new FormattedText(text,CultureInfo.CurrentCulture,FlowDirection.LeftToRight,typeface,size,ink,1.0);
                c.DrawText(t,new Point(x-t.Width*.5,y-t.Height*.5));
            }
            void Star(DrawingContext c,double x,double y,double radius,bool danger) {
                StreamGeometry g=new StreamGeometry();
                int n=danger?16:10;
                using(var h=g.Open()) {
                    h.BeginFigure(new Point(x,y-radius),true,true);
                    for(int i=1;i<n;i++){
                        double angle=i*2*Math.PI/n;
                        double s=i%2==0?radius:radius*.48;
                        h.LineTo(new Point(x+s*Math.Sin(angle),y-s*Math.Cos(angle)),true,false);
                    }
                }
                g.Freeze();
                c.DrawGeometry(danger?Coral:Gold,null,g);
                if(danger)Text(c,"!",x,y,14,Night);
            }
            static Rect CardRect(int k) {return new Rect(43+123*(k%4),10+78*(k/4),118,72);}
            static Rect Pad(int k) {return new Rect(86+136*(k%3),14+102*(k/3),130,96);}
            void DragonImage(DrawingContext c,int frame,double x,double y,double w){
                c.DrawImage(Sprite(frame),new Rect(x-w/2,y-w/2,w,w));
            }
            protected override void OnRender(DrawingContext c) {
                base.OnRender(c);
                c.DrawRoundedRectangle(nightSky,null,new Rect(0,0,574,327),13,13);
                for(int i=0;i<sky.Length;i++){
                    double r=i%8==0?2:.86;c.DrawEllipse(i%6==0?Gold:Purple,null,sky[i],r,r);
                }
                if(a.stage==Stage.Ready||a.stage==Stage.Results){
                    bool end=a.stage==Stage.Results;
                    for(int i=0;i<6;i++)Star(c,111+70*i,87+Math.Sin(i*9.12)*38,i%2==0?10:6,false);
                    DragonImage(c,end?99:0,287,99,154);
                    Text(c,end?a.result:titles[a.game],287,194,25,Snow);
                    Text(c,end?a.detail:duration[a.game]+" 秒挑战     ·     最高 18 金币",287,232,16,Gold);
                    c.DrawRoundedRectangle(Plum,null,new Rect(182,262,210,40),20,20);
                    Text(c,end?"点击画面再来一局":"点击画面开始",287,282,14,Cyan);
                    return;
                }
                int frame=(int)(a.TimeNow*15)%24;
                if(a.game==0) {
                    c.DrawRoundedRectangle(Purple,null,new Rect(a.hero-44,310,88,4),2,2);
                    DragonImage(c,48+frame,a.hero,270,105);
                    foreach(var d in a.drops)Star(c,d.x,d.y,15,d.thorn);
                } else if(a.game==1) {
                    for(int i=0;i<16;i++) {
                        var r=CardRect(i);var x=r.Left+59;var y=r.Top+36;
                        bool shown=i==a.first||i==a.second||a.matched[i]||a.TimeNow<2;
                        c.DrawRoundedRectangle(shown?hues[a.cards[i]]:Plum,null,r,11,11);
                        if(shown){
                            Text(c,glyphs[a.cards[i]],x,y,25,Night);
                            if(a.matched[i])Text(c,"✓",x+40,y-16,16,Grape);
                        }else Star(c,x,y,12,false);
                    }
                } else if(a.game==2) {
                    for(int i=0;i<9;i++) {
                        Rect r=Pad(i);
                        c.DrawRoundedRectangle(i==a.active?Purple:Plum,null,r,15,15);
                        if(i==a.active){
                            DragonImage(c,96+frame,r.Left+65,r.Top+45,96);
                            c.DrawRectangle(Gold,null,new Rect(r.Left+10,r.Bottom-7,110*Clamp((a.deadline-a.TimeNow)/a.roundDuration,0,1),3));
                        }
                        Text(c,(i+1).ToString(),r.Left+14,r.Top+15,13,Snow);
                    }
                } else {
                    DragonImage(c,frame,a.cursor,105,123);
                    c.DrawRoundedRectangle(Night,null,new Rect(30,193,514,38),19,19);
                    double w=45-a.attempts*1.5;
                    c.DrawRoundedRectangle(Cyan,null,new Rect(a.target-w,195,w*2,34),16,16);
                    c.DrawRoundedRectangle(Gold,null,new Rect(a.target-4,193,8,38),3,3);
                    c.DrawRoundedRectangle(Snow,null,new Rect(a.cursor-3,183,6,58),3,3);
                    for(int i=0;i<10;i++)c.DrawEllipse(i<a.attempts?Gold:Purple,null,new Point(179+24*i,275),6,6);
                }
                foreach(var s in a.sparks) Text(c,s.text,Clamp(s.x,57,517),s.y-55*(a.TimeNow-s.born),16,s.ink);
                if(a.stage==Stage.Paused){
                    c.DrawRoundedRectangle(veil,null,new Rect(0,0,574,327),13,13);
                    Text(c,"挑战暂停",287,139,24,Snow);Text(c,"按 P 或点击画面继续",287,187,15,Gold);
                }
            }
        }
    }
}

