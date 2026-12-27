using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

partial class Dragon {
    WeatherRoom weatherRoom;
    void WeatherPanel(){
        if(weatherRoom==null){
            weatherRoom=new WeatherRoom(this);
            weatherRoom.Closed+=delegate{weatherRoom=null;};
            weatherRoom.Show();
        }else{weatherRoom.WindowState=WindowState.Normal;weatherRoom.Activate();}
    }
    void EndWeather(){if(weatherRoom!=null)weatherRoom.Close();}
    string WeatherSummary(){return WeatherRoom.Summary();}

    sealed class WeatherRoom : Window {
        static readonly string file=System.IO.Path.Combine(home,"aba-weather.json");
        static JavaScriptSerializer Json(){return new JavaScriptSerializer{MaxJsonLength=200000,RecursionLimit=20};}
        static readonly CultureInfo inv=CultureInfo.InvariantCulture;
        public sealed class Place {
            public string name{get;set;} public string country{get;set;} public string admin1{get;set;}
            public string admin2{get;set;} public double? latitude{get;set;} public double? longitude{get;set;}
            public override string ToString(){
                var parts=new List<string>();
                foreach(string s in new[]{name,admin2,admin1,country})if(!String.IsNullOrWhiteSpace(s)&&!parts.Contains(s))parts.Add(s);
                return String.Join(" · ",parts)+"   ("+latitude.Value.ToString("0.00",inv)+", "+longitude.Value.ToString("0.00",inv)+")";
            }
        }
        public sealed class Matches {public Place[] results{get;set;}}
        public sealed class Now {
            public string time{get;set;}
            public double? temperature_2m{get;set;} public double? apparent_temperature{get;set;}
            public int? weather_code{get;set;} public int? relative_humidity_2m{get;set;}
            public double? wind_speed_10m{get;set;} public int? is_day{get;set;}
        }
        public sealed class Days {
            public string[] time{get;set;} public int?[] weather_code{get;set;}
            public double?[] temperature_2m_min{get;set;} public double?[] temperature_2m_max{get;set;}
            public int?[] precipitation_probability_max{get;set;}
        }
        public sealed class Forecast {
            public Now current{get;set;} public Days daily{get;set;} public string timezone{get;set;}
            public string city{get;set;} public string region{get;set;} public string saved{get;set;}
        }
        static bool Good(Forecast f){
            if(f==null||f.current==null||String.IsNullOrWhiteSpace(f.city)||f.current.temperature_2m==null||
                f.current.time==null||f.current.time.Length<16||f.daily==null)return false;
            Days d=f.daily;
            foreach(Array a in new Array[]{d.time,d.weather_code,d.temperature_2m_min,d.temperature_2m_max,d.precipitation_probability_max})
                if(a==null||a.Length<5)return false;
            foreach(string day in d.time)if(day==null||day.Length<10)return false;
            return true;
        }
        static Forecast Cached(){
            try{if(!File.Exists(file))return null;var f=Json().Deserialize<Forecast>(File.ReadAllText(file));return Good(f)?f:null;}catch{return null;}
        }
        static string Temp(double? d){return d.HasValue?d.Value.ToString("0.#",inv)+"°":"—";}
        static string Wmo(int? id){
            switch(id){
                case 0:return "晴";case 1:return "晴间多云";case 2:return "多云";case 3:return "阴";
                case 45:case 48:return "有雾";case 51:case 53:case 55:return "毛毛雨";
                case 56:case 57:case 66:case 67:return "冻雨";case 61:return "小雨";case 63:return "中雨";
                case 65:return "大雨";case 71:case 73:case 75:case 77:return "降雪";case 80:case 81:case 82:return "阵雨";
                case 85:case 86:return "阵雪";case 95:return "雷雨";case 96:case 99:return "雷雨冰雹";default:return "未知";
            }
        }
        public static string Summary(){
            var data=Cached();if(data==null)return "气象台 · 暂无预报";
            return data.city+"  "+Temp(data.current.temperature_2m)+" "+Wmo(data.current.weather_code)+" · 缓存 "+data.current.time.Substring(5,11).Replace("T"," ");
        }
        static string Suggest(Forecast f){
            var t=f.current.apparent_temperature??f.current.temperature_2m.Value;
            var rain=f.daily.precipitation_probability_max[0];
            string clothing=t>=28?"透气短袖，记得带水。":t>=22?"轻薄上衣，空调房备件衬衫。":t>=16?"长袖配薄外套。":t>=9?"针织衫加外套。":t>=1?"厚外套和围巾。":"保暖内层加羽绒服，别忘手套。";
            if(f.daily.temperature_2m_max[0]-f.daily.temperature_2m_min[0]>=10)clothing+=" 温差大，分层穿更方便。";
            if(rain>=45||f.current.weather_code>=51)clothing+=" 带好雨具。";
            else if(f.current.wind_speed_10m>=25)clothing+=" 风大，选防风外套。";
            return clothing;
        }
        readonly HttpClient net=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false,SslProtocols=System.Security.Authentication.SslProtocols.Tls12}){Timeout=TimeSpan.FromSeconds(12),MaxResponseContentBufferSize=200000};
        readonly TextBox input=new TextBox{FontSize=16,Padding=new Thickness(9,7,9,7),MaxLength=64,VerticalContentAlignment=VerticalAlignment.Center};
        readonly ComboBox places=new ComboBox{FontSize=13,Padding=new Thickness(7),VerticalContentAlignment=VerticalAlignment.Center};
        readonly Button search,fetch;
        readonly StackPanel body=new StackPanel();
        readonly TextBlock notice=Txt("",13,"#605084");
        Forecast last;
        bool closed,waiting;
        static TextBlock Txt(string value,double font,string color,bool bold=false){
            return new TextBlock{Text=value,FontSize=font,Foreground=Paint(color),TextWrapping=TextWrapping.Wrap,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center};
        }
        static Border Card(UIElement child,Brush background,int pad){
            return new Border{Child=child,Padding=new Thickness(pad),CornerRadius=new CornerRadius(15),Background=background,Margin=new Thickness(0,4,0,4)};
        }
        static DockPanel Pair(UIElement field,Button button){
            var row=new DockPanel{Margin=new Thickness(0,0,0,7)};
            button.MinWidth=94;DockPanel.SetDock(button,Dock.Right);row.Children.Add(button);row.Children.Add(field);return row;
        }
        void Enable(bool on){
            waiting=!on;search.IsEnabled=places.IsEnabled=input.IsEnabled=on;
            fetch.IsEnabled=on&&places.SelectedItem!=null;
        }
        async void Query(bool forecast){
            if(waiting||closed)return;
            string q=input.Text.Trim();var p=places.SelectedItem as Place;
            if(!forecast&&q.Length<2){notice.Text="请填至少两个字，例如 香港、上海 或 London。";return;}
            if(forecast&&p==null){notice.Text="先搜索并选择城市。";return;}
            Enable(false);notice.Text=forecast?"正在查询所选城市的预报…":"正在查找同名城市…";
            try{
                if(!forecast){
                    places.Items.Clear();
                    string url="https://geocoding-api.open-meteo.com/v1/search?count=15&language=zh&format=json&name="+Uri.EscapeDataString(q);
                    var matches=Json().Deserialize<Matches>(await net.GetStringAsync(url));if(closed)return;
                    if(matches!=null&&matches.results!=null)foreach(var c in matches.results){
                        if(c!=null&&!String.IsNullOrWhiteSpace(c.name)&&c.latitude>=-90&&c.latitude<=90&&c.longitude>=-180&&c.longitude<=180)places.Items.Add(c);
                    }
                    if(places.Items.Count==0){notice.Text="没找到该城市，请换用英文名，或添加国家名。";return;}
                    places.SelectedIndex=0;
                    notice.Text="找到 "+places.Items.Count+" 个地点，请核对地区后点「查天气」。";
                    return;
                }
                string url2="https://api.open-meteo.com/v1/forecast?latitude="+p.latitude.Value.ToString("0.####",inv)+"&longitude="+p.longitude.Value.ToString("0.####",inv)
                    +"&current=temperature_2m,apparent_temperature,relative_humidity_2m,wind_speed_10m,weather_code,is_day"
                    +"&daily=weather_code,temperature_2m_min,temperature_2m_max,precipitation_probability_max&timezone=auto&forecast_days=5";
                var f=Json().Deserialize<Forecast>(await net.GetStringAsync(url2));if(closed)return;
                f.city=p.name;f.region=p.ToString();f.saved=DateTime.Now.ToString("yyyy-MM-dd HH:mm",inv);
                if(!Good(f))throw new FormatException();
                last=f;ShowReport(false);
                notice.Text="已更新。下方时间按所选城市当地时区显示。";
                try{File.WriteAllText(file,Json().Serialize(last));}catch{notice.Text="预报已更新，但本次未能写入本地缓存。";}
            }catch(Exception ex){
                if(closed)return;
                notice.Text=(ex is TaskCanceledException?"请求超时。":ex is HttpRequestException?"Open-Meteo 暂不可用，请检查网络。":"预报数据不完整，请稍后重试。")+(last==null?"":" 下方仍是上次结果。");
                ShowReport(true);
            }finally{if(!closed)Enable(true);}
        }

        void ShowReport(bool old){
            body.Children.Clear();
            bool day=last==null?DateTime.Now.Hour>=7&&DateTime.Now.Hour<18:last.current.is_day==1;
            var sky=new LinearGradientBrush((Color)ColorConverter.ConvertFromString(day?"#265B95":"#211D46"),(Color)ColorConverter.ConvertFromString(day?"#5679C0":"#674D90"),45);
            var hero=new DockPanel();
            var scene=new Canvas{Width=108,Height=123,VerticalAlignment=VerticalAlignment.Center};
            DockPanel.SetDock(scene,Dock.Right);hero.Children.Add(scene);
            var sun=new Ellipse{Width=43,Height=43,Fill=Paint(day?"#FFE199":"#FFF1C9")};Canvas.SetLeft(sun,54);scene.Children.Add(sun);
            if(!day){
                var shadow=new Ellipse{Width=37,Height=37,Fill=Paint("#574383")};Canvas.SetLeft(shadow,67);Canvas.SetTop(shadow,-2);scene.Children.Add(shadow);
                var stars=Txt("✧   ·  ✦",14,"#E9D8FF");Canvas.SetLeft(stars,5);Canvas.SetTop(stars,7);scene.Children.Add(stars);
            }
            var dragon=new Image{Source=Sprite(day?99:80),Width=114,Height=114};Canvas.SetTop(dragon,19);scene.Children.Add(dragon);
            var left=new StackPanel{VerticalAlignment=VerticalAlignment.Center};hero.Children.Add(left);
            body.Children.Add(Card(hero,sky,16));
            if(last==null){
                left.Children.Add(Txt("阿巴气象台",23,"#FFFFFF",true));
                left.Children.Add(Txt("想看哪里的天空？\n输入城市，查找地点，再选查天气。",14,"#EFF0FF"));
                body.Children.Add(Card(Txt("未查询时不联网，不做 IP 定位。\n查城市只发地名，查天气只发选中地点的经纬度。仅在程序目录缓存最近一次成功的预报。",13,"#554469"),Brushes.White,15));
                return;
            }
            var c=last.current;var d=last.daily;
            left.Children.Add(Txt((old?"上次查询  ·  ":"")+last.city,17,"#FFFFFF",true));
            left.Children.Add(Txt(Temp(c.temperature_2m)+"   "+Wmo(c.weather_code),27,"#FFFFFF",true));
            left.Children.Add(Txt("体感 "+Temp(c.apparent_temperature)+"    湿度 "+(c.relative_humidity_2m.HasValue?c.relative_humidity_2m+"%":"—")+"    风速 "+(c.wind_speed_10m.HasValue?c.wind_speed_10m.Value.ToString("0.#",inv)+" km/h":"—"),13,"#F6F1FF"));
            left.Children.Add(Txt(c.time.Substring(0,16).Replace("T"," ")+"   "+last.timezone,12,"#E4E5FF"));
            var location=Txt(last.region,12,"#76678E");location.Margin=new Thickness(4,3,4,4);body.Children.Add(location);
            body.Children.Add(Card(Txt("穿衣建议    "+Suggest(last),14,"#4D396D"),Paint("#EBE4FC"),13));
            var list=new StackPanel();
            list.Children.Add(Txt("五日预报    ·    低温 / 高温    ·    最高降水概率",13,"#66557F",true));
            for(int j=0;j<5;j++){
                var row=new Grid{Margin=new Thickness(0,11,0,1)};
                string[] cols={d.time[j].Substring(5,5),Wmo(d.weather_code[j]),Temp(d.temperature_2m_min[j])+" / "+Temp(d.temperature_2m_max[j]),d.precipitation_probability_max[j].HasValue?d.precipitation_probability_max[j]+"%":"—"};
                for(int k=0;k<4;k++){
                    row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(new[]{.85,1,1.5,.7}[k],GridUnitType.Star)});
                    var txt=Txt(cols[k],14,k==3?"#286190":"#3C3251",k==0);if(k==3)txt.TextAlignment=TextAlignment.Right;
                    Grid.SetColumn(txt,k);row.Children.Add(txt);
                }
                list.Children.Add(row);
            }
            body.Children.Add(Card(list,Brushes.White,15));
        }
        public WeatherRoom(Dragon parent){
            Owner=parent;Title="阿巴龙 · 气象台";ShowInTaskbar=false;Background=Paint("#F6F4FB");FontFamily=new FontFamily("Microsoft YaHei UI");
            var area=SystemParameters.WorkArea;Width=Math.Min(area.Width,515);Height=Math.Min(area.Height,785);MinWidth=394;MinHeight=410;WindowStartupLocation=WindowStartupLocation.CenterScreen;
            var root=new DockPanel{Margin=new Thickness(18)};
            var head=new StackPanel();DockPanel.SetDock(head,Dock.Top);root.Children.Add(head);
            var title=Txt("城市天气",21,"#30264A",true);title.Margin=new Thickness(0,0,0,10);head.Children.Add(title);
            search=Btn("查城市",delegate{Query(false);},true);fetch=Btn("查天气",delegate{Query(true);},true);fetch.IsEnabled=false;
            input.ToolTip="输入城市名，例如 香港 或 Paris, France";
            System.Windows.Automation.AutomationProperties.SetName(input,"城市名");
            System.Windows.Automation.AutomationProperties.SetName(places,"同名地点列表");
            input.TextChanged+=delegate{places.Items.Clear();fetch.IsEnabled=false;};
            places.SelectionChanged+=delegate{fetch.IsEnabled=!waiting&&places.SelectedItem!=null;};
            head.Children.Add(Pair(input,search));head.Children.Add(Pair(places,fetch));
            notice.Margin=new Thickness(1,0,1,6);head.Children.Add(notice);
            var footer=Txt("天气数据  Open-Meteo.com  ·  地名  GeoNames  ·  CC BY 4.0\n只按按钮查询，不定位。仅在应用目录保存最近一次预报。",12,"#645776");
            footer.Margin=new Thickness(3,7,3,0);DockPanel.SetDock(footer,Dock.Bottom);root.Children.Add(footer);
            root.Children.Add(new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});
            Content=root;last=Cached();if(last!=null)input.Text=last.city;
            notice.Text=last==null?"输入地名，例如 香港、深圳 或 London。":"缓存于本机时间 "+last.saved+"。请重新查询以更新天气。";
            ShowReport(true);Closed+=delegate{closed=true;net.Dispose();};
        }
    }
}

