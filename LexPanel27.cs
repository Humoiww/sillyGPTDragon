using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

partial class Dragon {
 Window lexWindow27;
 bool lexApplying27,lexExit27;

 // Defer a close requested during a dictionary rebuild until apply or rollback
 // finishes. Raise the normal Dragon.Closing handlers only on actual exit.
 protected override void OnClosing(System.ComponentModel.CancelEventArgs e){
  if(lexApplying27){
   lexExit27=true;e.Cancel=true;
   if(lexWindow27!=null)lexWindow27.Close();
   return;
  }
  base.OnClosing(e);
 }

 static ControlTemplate LexRowTemplate27(){
  var frame=new FrameworkElementFactory(typeof(Border));
  frame.Name="card";
  frame.SetValue(Border.CornerRadiusProperty,new CornerRadius(12));
  frame.SetValue(Border.BorderThicknessProperty,new Thickness(1));
  frame.SetValue(Border.PaddingProperty,new Thickness(14,11,14,11));
  frame.SetValue(Border.BorderBrushProperty,new TemplateBindingExtension(Control.BorderBrushProperty));
  frame.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));
  var body=new FrameworkElementFactory(typeof(ContentPresenter));
  body.SetValue(ContentPresenter.ContentProperty,new TemplateBindingExtension(ContentControl.ContentProperty));
  frame.AppendChild(body);
  var t=new ControlTemplate(typeof(ToggleButton)){VisualTree=frame};
  foreach(var prop in new[]{UIElement.IsKeyboardFocusedProperty,UIElement.IsMouseOverProperty}){
   var trigger=new Trigger{Property=prop,Value=true};
   trigger.Setters.Add(new Setter(Border.BorderBrushProperty,Paint("#8262BF"),"card"));
   t.Triggers.Add(trigger);
  }
  return t;
 }

 void LexPanel27(){
  if(lexWindow27!=null){lexWindow27.WindowState=WindowState.Normal;lexWindow27.Activate();return;}
  var screen=SystemParameters.WorkArea;
  var win=new Window{Owner=this,Title="阿巴龙  ·  龙窝拼音词库",Width=Math.Min(screen.Width-12,665),Height=Math.Min(screen.Height-20,736),
   MinWidth=Math.Min(490,screen.Width-12),MinHeight=Math.Min(430,screen.Height-20),FontFamily=new FontFamily("Microsoft YaHei UI"),
   Background=Paint("#F7F5FC"),ShowInTaskbar=false,WindowStartupLocation=WindowStartupLocation.CenterScreen};
  lexWindow27=win;
  var root=new DockPanel{Margin=new Thickness(20,16,20,16)};win.Content=root;
  var header=new StackPanel();DockPanel.SetDock(header,Dock.Top);root.Children.Add(header);
  var head=new DockPanel{Margin=new Thickness(0,0,0,10)};
  head.Children.Add(new Image{Source=pic.Source,Width=68,Height=68,Margin=new Thickness(0,0,10,0)});
  var title=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
  title.Children.Add(HText("龙窝拼音词库",22,"#34214E",true));
  var overview=HText("正在读取词库…",13,"#7854AD",true);overview.Margin=new Thickness(0,4,0,0);title.Children.Add(overview);
  head.Children.Add(title);header.Children.Add(head);
  var note=HText("基础词库始终开启。应用时小狼毫会短暂重新部署，保留你的个人学习记录。",12,"#625779");
  note.Margin=new Thickness(0,0,0,13);header.Children.Add(note);

  var tools=new DockPanel{Margin=new Thickness(0,0,0,11)};header.Children.Add(tools);
  var bar=new StackPanel{Orientation=Orientation.Horizontal};DockPanel.SetDock(bar,Dock.Right);tools.Children.Add(bar);
  var searchBox=new Grid();
  var search=new TextBox{Padding=new Thickness(9,6,8,6),FontSize=13,BorderBrush=Paint("#DBD2EB"),
   Foreground=Paint("#352749"),Background=Brushes.White,VerticalContentAlignment=VerticalAlignment.Center};
  AutomationProperties.SetName(search,"搜索词库名称或说明");
  var placeholder=HText("搜索词库名称或说明",13,"#887D9D");placeholder.Margin=new Thickness(11,0,0,0);placeholder.IsHitTestVisible=false;
  searchBox.Children.Add(search);searchBox.Children.Add(placeholder);tools.Children.Add(searchBox);

  var footer=new StackPanel{Margin=new Thickness(0,10,0,0)};DockPanel.SetDock(footer,Dock.Bottom);root.Children.Add(footer);
  var progress=new ProgressBar{Height=4,IsIndeterminate=true,Visibility=Visibility.Collapsed,Foreground=Paint("#9161CD"),Margin=new Thickness(0,0,0,8)};
  footer.Children.Add(progress);
  var status=HText("",13,"#615277");status.Margin=new Thickness(0,0,0,10);
  footer.Children.Add(new ScrollViewer{Content=status,MaxHeight=70,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});
  var controls=new DockPanel();footer.Children.Add(controls);
  var apply=Btn("应用词库",delegate{},true);apply.Background=Paint("#7047AC");apply.Foreground=Brushes.White;
  apply.FontWeight=FontWeights.SemiBold;apply.MinWidth=110;
  DockPanel.SetDock(apply,Dock.Right);controls.Children.Add(apply);
  var close=Btn("关闭",win.Close);DockPanel.SetDock(close,Dock.Right);controls.Children.Add(close);
  var list=new StackPanel();
  var scroll=new ScrollViewer{Content=list,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
  root.Children.Add(scroll);
  var rows=new List<ToggleButton>();var draws=new List<Action>();
  LexGroup27[] groups=new LexGroup27[0];
  bool loading=false,closeAfter=false;
  Action changed=delegate{
   long count=0;int active=0,dirty=0;
   for(int i=0;i<rows.Count;i++){
    bool selected=rows[i].IsChecked==true;
    if(selected){active++;count+=groups[i].Count;}
    if(selected!=groups[i].Enabled)dirty++;
    draws[i]();
   }
   overview.Text="已选 "+active+" / "+groups.Length+" 组    ·    "+count.ToString("N0")+" 条扩展词";
   status.Foreground=Paint("#625779");
   status.Text=dirty==0?"正在使用当前配置。":(active==0?"应用后仅保留基础词库和个人学习记录。":"已修改 "+dirty+" 组，点击「应用词库」后生效。");
   apply.IsEnabled=dirty!=0&&!lexApplying27;
  };
  Action<Func<LexGroup27,bool>> setAll=choose=>{
   for(int i=0;i<rows.Count;i++)rows[i].IsChecked=choose(groups[i]);
   changed();
  };
  bar.Children.Add(Btn("全开",delegate{setAll(g=>true);}));
  bar.Children.Add(Btn("全关",delegate{setAll(g=>false);}));
  bar.Children.Add(Btn("推荐",delegate{setAll(g=>g.Recommended);}));
  var restore=Btn("还原当前配置",delegate{setAll(g=>g.Enabled);});
  restore.HorizontalAlignment=HorizontalAlignment.Left;restore.Margin=new Thickness(0);controls.Children.Add(restore);
  var empty=HText("没有符合的词库。清空搜索后可查看全部。",14,"#665875");
  empty.Margin=new Thickness(12,18,12,18);
  Action searchNow=delegate{
   string q=search.Text.Trim();
   placeholder.Visibility=search.Text.Length==0?Visibility.Visible:Visibility.Collapsed;
   bool any=false;
   for(int i=0;i<rows.Count;i++){
    var g=groups[i];bool show=(g.Name+" "+g.Detail+" "+g.Id).IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0;
    rows[i].Visibility=show?Visibility.Visible:Visibility.Collapsed;
    any|=show;
   }
   empty.Visibility=any?Visibility.Collapsed:Visibility.Visible;
   scroll.ScrollToHome();
  };
  search.TextChanged+=delegate{searchNow();};
  var template=LexRowTemplate27();
  Action render=delegate{
   rows.Clear();draws.Clear();list.Children.Clear();
   foreach(var item in groups){
    var g=item;
    var row=new ToggleButton{Template=template,Cursor=Cursors.Hand,IsChecked=g.Enabled,Margin=new Thickness(1,1,6,7)};
    AutomationProperties.SetName(row,g.Name+"，"+g.Count.ToString("N0")+" 条，"+g.Detail);
    var dock=new DockPanel();row.Content=dock;
    var knob=new Border{Background=Brushes.White,Width=16,Height=16,CornerRadius=new CornerRadius(8)};
    var track=new Border{Child=knob,Padding=new Thickness(3),CornerRadius=new CornerRadius(11),Width=40,Height=22,VerticalAlignment=VerticalAlignment.Center};
    var state=HText("",12,"#674795",true);state.Margin=new Thickness(14,0,7,0);
    DockPanel.SetDock(track,Dock.Right);dock.Children.Add(track);DockPanel.SetDock(state,Dock.Right);dock.Children.Add(state);
    var words=new StackPanel();
    var line=new DockPanel();
    var sizeLabel=HText(g.Count.ToString("N0")+" 条",12,"#685887");sizeLabel.Margin=new Thickness(7,0,0,0);
    DockPanel.SetDock(sizeLabel,Dock.Right);line.Children.Add(sizeLabel);
    line.Children.Add(HText(g.Name,15,"#332149",true));words.Children.Add(line);
    var detail=HText(g.Detail,12,"#665A78");detail.Margin=new Thickness(0,4,0,1);words.Children.Add(detail);dock.Children.Add(words);
    draws.Add(delegate{
     bool on=row.IsChecked==true;
     state.Text=on?"开启":"关闭";
     state.Foreground=Paint(on?"#66439B":"#746C80");
     knob.HorizontalAlignment=on?HorizontalAlignment.Right:HorizontalAlignment.Left;
     track.Background=Paint(on?"#7951B7":"#ACA6B9");
     row.Background=Paint(on?"#F1EAFF":"#FFFFFF");
     row.BorderBrush=Paint(on!=g.Enabled?"#A575E0":on?"#DFD0F9":"#E8E4EF");
    });
    row.Click+=delegate{changed();};
    rows.Add(row);list.Children.Add(row);
   }
   list.Children.Add(empty);searchNow();changed();
  };
  Action<bool> wait=working=>{
   tools.IsEnabled=scroll.IsEnabled=restore.IsEnabled=!working;
   progress.Visibility=working?Visibility.Visible:Visibility.Collapsed;
   if(working)apply.IsEnabled=false;
  };
  Action load=async delegate{
   if(loading)return;
   loading=true;wait(true);status.Text="读取本地词库配置…";
   try{
    var data=await Task.Run(()=>ReadLex27());
    if(lexWindow27!=win)return;
    if(data==null||data.Length==0)throw new InvalidOperationException("没有找到扩展词库。");
    groups=data;render();wait(false);
   }catch(Exception ex){
    if(lexWindow27!=win)return;
    groups=new LexGroup27[0];overview.Text="未能加载扩展词库";
    status.Foreground=Paint("#A33050");status.Text=ex.Message;
    progress.Visibility=Visibility.Collapsed;apply.Content="重试";apply.IsEnabled=true;
   }finally{loading=false;}
  };
  apply.Click+=async delegate{
   if(lexApplying27||loading)return;
   apply.Content="应用词库";
   if(groups.Length==0){load();return;}
   var selected=groups.Where((g,i)=>rows[i].IsChecked==true).Select(g=>g.Id).ToArray();
   lexApplying27=true;wait(true);status.Foreground=Paint("#634295");
   status.Text="小狼毫正在重新部署，完成后自动生效…";
   bool ok=false;
   try{
    await Task.Run(()=>ApplyLex27(selected));
    ok=true;
   }catch(Exception ex){status.Foreground=Paint("#A33050");status.Text=ex.Message;}
   finally{lexApplying27=false;wait(false);}
   if(ok){
    foreach(var g in groups)g.Enabled=selected.Contains(g.Id);
    changed();status.Foreground=Paint("#16755D");status.Text="已应用 "+selected.Length+" 组扩展词库。可以继续打字了。";
   }else apply.IsEnabled=true;
   if(lexExit27){lexExit27=false;Close();}
   else if(closeAfter&&ok)win.Close();
   else closeAfter=false;
  };
  win.PreviewKeyDown+=delegate(object sender,KeyEventArgs e){
   if(e.Key==Key.Escape){e.Handled=true;if(search.Text.Length!=0&&!lexApplying27)search.Clear();else win.Close();}
  };
  win.Closing+=delegate(object sender,System.ComponentModel.CancelEventArgs e){
   if(!lexApplying27)return;
   e.Cancel=true;closeAfter=true;
   status.Text=lexExit27?"部署完成后将退出阿巴龙。":"部署完成后将自动关闭。";
  };
  win.Closed+=delegate{lexWindow27=null;};
  win.Show();win.Dispatcher.BeginInvoke(load);
 }
}
