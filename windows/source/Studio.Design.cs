using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Shell;

namespace F75Studio {
// Window shell, shared controls and the two pages built around the keyboard drawing.
public partial class Studio {
 static readonly string[] PageIds={"overview","light","effects","performance","macros","profiles","device"};
 static readonly FontFamily Icons=new FontFamily("Segoe MDL2 Assets");
 TextBlock pendingText; Ellipse connectionDot; ScrollViewer pageScroll; Button maximizeButton; ContentControl batteryHost; string builtPage;

 // ---- Shared controls
 TextBlock Label(string text,double size,string color){var t=Text(text,size,color);t.Margin=new Thickness(0);return t;}
 TextBlock Glyph(string glyph,double size,string color){return new TextBlock{Text=glyph,FontFamily=Icons,FontSize=size,Foreground=B(color),VerticalAlignment=VerticalAlignment.Center};}
 Button Btn(string label,Action action,bool primary=false){
  var b=new Button{Content=label,Margin=new Thickness(0,0,10,10),Padding=new Thickness(18,10,18,10),FontWeight=FontWeights.SemiBold,FontSize=13};
  if(primary){b.Background=B(Accent);b.Foreground=B("#0B1420");b.BorderBrush=B(Accent);}
  b.Click+=(s,e)=>{try{action();}catch(Exception ex){ReportError(ex);}};
  return b;
 }
 Button Link(string title,Action action){var b=Btn(title,action);b.Background=Brushes.Transparent;b.BorderBrush=B("#3A4350");return b;}
 Border Surface(UIElement child,string fill=Panel){return new Border{Background=B(fill),BorderBrush=B(Line),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(14),Padding=new Thickness(22,20,22,14),Child=child};}
 StackPanel CardBody(string title,string desc){
  var stack=new StackPanel();
  if(title!=null){var t=Text(title,17);t.FontWeight=FontWeights.SemiBold;t.Margin=new Thickness(0,0,0,desc==null?14:4);stack.Children.Add(t);}
  if(desc!=null){var d=Text(desc,13,Muted);d.Margin=new Thickness(0,0,0,16);stack.Children.Add(d);}
  return stack;
 }
 StackPanel Card(string title,string desc=null){var stack=CardBody(title,desc);var border=Surface(stack);border.Margin=new Thickness(0,0,0,16);content.Children.Add(border);return stack;}
 void Row(StackPanel parent,params UIElement[] items){var w=new WrapPanel();foreach(var i in items)w.Children.Add(i);parent.Children.Add(w);}
 ComboBox Combo(IEnumerable<string> values,int index=0,int width=190){var c=new ComboBox{Width=width,Margin=new Thickness(0,0,12,12),Padding=new Thickness(12,9,10,9)};foreach(var x in values)c.Items.Add(x);c.SelectedIndex=index;return c;}
 StackPanel Field(string label,UIElement c){var p=new StackPanel{Margin=new Thickness(0,0,22,6)};var t=Text(label,12,Muted);t.Margin=new Thickness(0,0,0,7);p.Children.Add(t);var f=c as FrameworkElement;if(f!=null && !double.IsNaN(f.Width))f.HorizontalAlignment=HorizontalAlignment.Left;p.Children.Add(c);return p;}
 // One choice out of a few, all visible; replaces a drop-down followed by an Apply button.
 UIElement Segments(string name,string[] labels,int current,Action<int> pick){
  var row=new WrapPanel();var buttons=new List<Button>();
  Action<int> paint=chosen=>{for(int i=0;i<buttons.Count;i++){bool on=i==chosen;buttons[i].Background=on?B("#2A4668"):Brushes.Transparent;buttons[i].Foreground=B(on?"#D6E8FF":"#C1C9D4");AutomationProperties.SetItemStatus(buttons[i],on?T("Selecionado","Selected"):"");}};
  for(int i=0;i<labels.Length;i++){
   int index=i;var b=Btn(labels[i],()=>{paint(index);pick(index);});
   b.Margin=new Thickness(0);b.Padding=new Thickness(16,7,16,7);b.MinHeight=32;b.BorderThickness=new Thickness(0);AutomationProperties.SetName(b,name+": "+labels[i]);
   buttons.Add(b);row.Children.Add(b);
  }
  paint(current);
  return new Border{Background=B("#0F1318"),BorderBrush=B(Line),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(10),Padding=new Thickness(3),HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,0,0,12),Child=row};
 }
 // Equal columns that drop to fewer per row when the window is narrow.
 UniformGrid Tiles(double minimum,params UIElement[] items){
  var grid=new UniformGrid{Columns=items.Length,Margin=new Thickness(-5,0,-5,6)};
  foreach(FrameworkElement item in items){item.Margin=new Thickness(5,0,5,10);grid.Children.Add(item);}
  grid.SizeChanged+=(s,e)=>{int columns=Math.Max(1,Math.Min(items.Length,(int)(grid.ActualWidth/minimum)));if(grid.Columns!=columns)grid.Columns=columns;};
  return grid;
 }
 // Main panel with a side panel, stacked when there is no room for both.
 void Split(FrameworkElement main,FrameworkElement side,double sideWidth,double threshold){
  var grid=new Grid{Margin=new Thickness(0,0,0,16)};
  grid.ColumnDefinitions.Add(new ColumnDefinition());grid.ColumnDefinitions.Add(new ColumnDefinition());
  grid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});grid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
  grid.Children.Add(main);grid.Children.Add(side);
  Action<double> arrange=width=>{
   bool wide=width>=threshold;
   grid.ColumnDefinitions[1].Width=new GridLength(wide?sideWidth:0);
   Grid.SetColumn(side,wide?1:0);Grid.SetRow(side,wide?0:1);
   main.Margin=new Thickness(0,0,wide?16:0,wide?0:16);
  };
  arrange(Width-300);grid.SizeChanged+=(s,e)=>{if(e.WidthChanged)arrange(grid.ActualWidth);};
  content.Children.Add(grid);
 }

 // ---- Shell
 void Navigate(string id){if(page==id)return;SaveLocal();page=id;Build();}
 void UpdateMaximizeGlyph(){if(maximizeButton==null)return;bool max=WindowState==WindowState.Maximized;maximizeButton.Content=Glyph(max?"\uE923":"\uE922",10,Ink);string tip=max?T("Restaurar","Restore"):T("Maximizar","Maximize");maximizeButton.ToolTip=tip;AutomationProperties.SetName(maximizeButton,tip);}
 Button WindowButton(string glyph,string tip,Action action){
  var b=Btn("",action);b.Content=Glyph(glyph,10,Ink);b.Width=46;b.MinHeight=40;b.Margin=new Thickness(0);b.Padding=new Thickness(0);b.Background=Brushes.Transparent;b.BorderThickness=new Thickness(0);b.ToolTip=tip;
  AutomationProperties.SetName(b,tip);WindowChrome.SetIsHitTestVisibleInChrome(b,true);return b;
 }
 void Build(){
  // Rebuilding the same page (after a send or a language change) keeps the reader where they were.
  double offset=pageScroll!=null && builtPage==page?pageScroll.VerticalOffset:0;
  ReleaseControls();builtPage=page;
  root=new Grid{Background=B(Bg)};
  root.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(226)});root.ColumnDefinitions.Add(new ColumnDefinition());
  root.RowDefinitions.Add(new RowDefinition{Height=new GridLength(40)});root.RowDefinitions.Add(new RowDefinition());
  root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});Content=root;

  var sidebar=new Border{Background=B(Side),BorderBrush=B("#1D222A"),BorderThickness=new Thickness(0,0,1,0),Padding=new Thickness(14,20,14,16)};
  Grid.SetRowSpan(sidebar,4);root.Children.Add(sidebar);
  var sideGrid=new Grid();sideGrid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});sideGrid.RowDefinitions.Add(new RowDefinition());sideGrid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});sidebar.Child=sideGrid;
  nav=new StackPanel();sideGrid.Children.Add(nav);
  var brand=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(8,0,0,28)};
  var mark=Label("F75",15,"#0B1420");mark.FontWeight=FontWeights.Bold;
  brand.Children.Add(new Border{Background=B(Accent),CornerRadius=new CornerRadius(8),Padding=new Thickness(9,6,9,7),Child=mark});
  var name=Label("Studio",19,Ink);name.FontWeight=FontWeights.SemiBold;name.Margin=new Thickness(11,0,0,0);name.VerticalAlignment=VerticalAlignment.Center;brand.Children.Add(name);nav.Children.Add(brand);
  string[] labels={T("Visão geral","Overview"),T("Cores por tecla","Per-key colors"),T("Efeitos de luz","Light effects"),T("Bateria e resposta","Battery and response"),"Macros",T("Perfis","Profiles"),T("Dispositivo e app","Device and app")};
  string[] icons={"\uE80F","\uE790","\uE706","\uE945","\uE765","\uE8B7","\uE713"};
  for(int i=0;i<PageIds.Length;i++){
   string id=PageIds[i];bool here=page==id;var b=Btn("",()=>Navigate(id));b.HorizontalContentAlignment=HorizontalAlignment.Left;b.Margin=new Thickness(0,0,0,3);b.Padding=new Thickness(12,10,10,10);b.BorderThickness=new Thickness(0);
   b.Background=here?B("#1D2C40"):Brushes.Transparent;
   var item=new StackPanel{Orientation=Orientation.Horizontal};var icon=Glyph(icons[i],15,here?Accent:"#8D98A7");icon.Width=30;item.Children.Add(icon);
   var text=Label(labels[i],13.5,here?"#E3EFFF":"#C1C9D4");text.FontWeight=here?FontWeights.SemiBold:FontWeights.Normal;item.Children.Add(text);
   b.Content=item;AutomationProperties.SetName(b,labels[i]);nav.Children.Add(b);
  }
  var bottom=new StackPanel();Grid.SetRow(bottom,2);sideGrid.Children.Add(bottom);
  var link=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,0,5)};
  connectionDot=new Ellipse{Width=8,Height=8,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,1,8,0)};link.Children.Add(connectionDot);
  connectionText=Label("",12.5,Ink);connectionText.MaxWidth=145;link.Children.Add(connectionText);
  batteryText=Label("",12,Muted);
  var connection=new StackPanel();connection.Children.Add(link);connection.Children.Add(batteryText);
  bottom.Children.Add(new Border{Background=B(Panel),CornerRadius=new CornerRadius(10),Padding=new Thickness(13,11,10,12),Child=connection});
  var languages=Combo(new[]{"Português (Brasil)","English"},language=="en"?1:0,196);languages.Margin=new Thickness(0,10,0,0);languages.FontSize=12.5;AutomationProperties.SetName(languages,T("Idioma","Language"));
  languages.SelectionChanged+=(s,e)=>{language=languages.SelectedIndex==1?"en":"pt-BR";profile.Language=language;SaveLocal();SetStatus("");Build();};bottom.Children.Add(languages);

  var controls=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};Grid.SetColumn(controls,1);root.Children.Add(controls);
  controls.Children.Add(WindowButton("\uE921",T("Minimizar","Minimize"),MinimizeWindow));
  maximizeButton=WindowButton("\uE922","",()=>WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized);controls.Children.Add(maximizeButton);UpdateMaximizeGlyph();
  controls.Children.Add(WindowButton("\uE8BB",T("Fechar","Close"),()=>Close()));

  pageScroll=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Focusable=false};Grid.SetColumn(pageScroll,1);Grid.SetRow(pageScroll,1);root.Children.Add(pageScroll);
  content=new StackPanel{Margin=new Thickness(32,4,32,18),MaxWidth=1240};pageScroll.Content=content;
  int at=Array.IndexOf(PageIds,page);
  var heading=Text(labels[at],28);heading.FontWeight=FontWeights.SemiBold;heading.Margin=new Thickness(0,0,0,4);content.Children.Add(heading);
  string[] descriptions={T("Luz, bateria e conexão do seu teclado.","Your keyboard's light, battery and connection."),T("Escolha uma cor e clique nas teclas para pintar.","Pick a color and click keys to paint them."),T("Animações que rodam no próprio teclado.","Animations that run on the keyboard itself."),T("Quanto o teclado gasta e quão rápido ele responde.","How much the keyboard uses and how fast it responds."),T("Transforme uma sequência em um toque.","Turn a sequence into one keypress."),T("Guarde combinações e leve para outro computador.","Save setups and take them to another computer."),T("Conexão, diagnóstico e comportamento do aplicativo.","Connection, diagnostics and app behavior.")};
  var description=Text(descriptions[at],14,Muted);description.Margin=new Thickness(0,0,0,22);content.Children.Add(description);
  if(page=="overview")Overview();else if(page=="light")Lighting();else if(page=="effects")Effects();else if(page=="performance")Performance();else if(page=="macros")Macros();else if(page=="profiles")Profiles();else Device();

  if(page=="light"){
   var command=new Border{Background=B("#15202E"),BorderBrush=B("#26384D"),BorderThickness=new Thickness(0,1,0,0),Padding=new Thickness(32,12,32,12)};Grid.SetColumn(command,1);Grid.SetRow(command,2);root.Children.Add(command);
   var bar=new DockPanel();command.Child=bar;applyButton=Btn(T("Aplicar cores ao teclado","Apply colors to keyboard"),ApplyColors,true);applyButton.Margin=new Thickness(12,0,0,0);DockPanel.SetDock(applyButton,Dock.Right);bar.Children.Add(applyButton);
   applyLabel=Label("",13,"#CFE2FA");applyLabel.VerticalAlignment=VerticalAlignment.Center;bar.Children.Add(applyLabel);
  }
  var footer=new Border{BorderBrush=B("#1D222A"),BorderThickness=new Thickness(0,1,0,0),Padding=new Thickness(32,10,32,10),MinHeight=48};Grid.SetColumn(footer,1);Grid.SetRow(footer,3);root.Children.Add(footer);
  var foot=new DockPanel();footer.Child=foot;retryButton=Btn(T("Enviar agora","Send now"),()=>ApplySettings(pending),true);retryButton.Margin=new Thickness(12,0,0,0);DockPanel.SetDock(retryButton,Dock.Right);foot.Children.Add(retryButton);
  var messages=new StackPanel{VerticalAlignment=VerticalAlignment.Center};pendingText=Label("",12.5,Warn);messages.Children.Add(pendingText);
  status=Label(lastStatus==""?ConnectionGuidance():lastStatus,12.5,Muted);messages.Children.Add(status);foot.Children.Add(messages);
  AutomationProperties.SetLiveSetting(status,AutomationLiveSetting.Polite);
  sideGrid.IsEnabled=!busy;content.IsEnabled=!busy;if(applyButton!=null)applyButton.IsEnabled=!busy;
  UpdateDeviceLabels();UpdateApply();
  if(offset>0)pageScroll.ScrollToVerticalOffset(offset);
 }
 string When(DateTime utc){return utc.ToLocalTime().ToString(language=="en"?"MMM d, HH:mm":"dd/MM 'às' HH:mm",CultureInfo.InvariantCulture);}
 bool BatteryNow{get{return deviceSnapshot!=null && deviceSnapshot.Responding && deviceSnapshot.BatteryPercent.HasValue;}}
 void UpdateDeviceLabels(){
  string transport=T("Consultando…","Checking…"),battery,color=Muted;
  if(deviceSnapshot!=null){
   switch(deviceSnapshot.Transport){
    case "USB":transport=deviceSnapshot.Responding?T("Cabo USB conectado","USB cable connected"):T("USB sem resposta","USB not responding");color=deviceSnapshot.Responding?Good:Warn;break;
    case "2.4 GHz":transport=T("Sem fio 2,4 GHz","2.4 GHz wireless");color=Good;break;
    case "Receiver":transport=T("Receptor sem resposta","Receiver not responding");color=Warn;break;
    case "Bluetooth":transport="Bluetooth";color=Good;break;
    default:transport=T("F75 não detectado","F75 not detected");break;
   }
  }
  if(BatteryNow)battery=T("Bateria: ","Battery: ")+deviceSnapshot.BatteryPercent.Value+"%";
  else if(session.Battery.HasValue)battery=T("Última leitura: ","Last reading: ")+session.Battery.Value+"%";
  else battery=T("Bateria: sem leitura","Battery: no reading");
  if(connectionText!=null)connectionText.Text=transport;
  if(connectionDot!=null)connectionDot.Fill=B(color);
  if(batteryText!=null){batteryText.Text=battery;batteryText.ToolTip=deviceSnapshot==null?null:deviceSnapshot.Detail;}
  if(batteryHost!=null)batteryHost.Content=BatteryPanel(transport);
  if(deviceStatusText!=null){
   deviceStatusText.Text=transport+"\n"+battery+(deviceSnapshot==null?"":"\n"+T("Atualizado às ","Updated at ")+deviceSnapshot.CheckedAt.ToLocalTime().ToString("HH:mm:ss"));
  }
 }

 // ---- Overview
 UIElement Ring(int? percent,bool live){
  const double size=132,stroke=10;double radius=(size-stroke)/2,center=size/2;
  var grid=new Grid{Width=size,Height=size};
  grid.Children.Add(new Ellipse{Stroke=B(Raised),StrokeThickness=stroke});
  if(percent.HasValue && percent.Value>0){
   string color=percent.Value<=20?Warn:live?Good:"#5C8C78";
   if(percent.Value>=100)grid.Children.Add(new Ellipse{Stroke=B(color),StrokeThickness=stroke});
   else{
    double angle=percent.Value/100.0*2*Math.PI;var arc=new StreamGeometry();
    using(var g=arc.Open()){g.BeginFigure(new Point(center,stroke/2),false,false);g.ArcTo(new Point(center+radius*Math.Sin(angle),center-radius*Math.Cos(angle)),new Size(radius,radius),0,percent.Value>50,SweepDirection.Clockwise,true,false);}
    arc.Freeze();grid.Children.Add(new Path{Data=arc,Stroke=B(color),StrokeThickness=stroke,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round});
   }
  }
  var value=Label(percent.HasValue?percent.Value+"%":"?",30,percent.HasValue?Ink:Muted);value.FontWeight=FontWeights.SemiBold;value.HorizontalAlignment=HorizontalAlignment.Center;value.VerticalAlignment=VerticalAlignment.Center;grid.Children.Add(value);
  return grid;
 }
 UIElement BatteryPanel(string transport){
  bool live=BatteryNow;int? percent=live?deviceSnapshot.BatteryPercent:session.Battery;
  var stack=new StackPanel();var ring=(FrameworkElement)Ring(percent,live);ring.HorizontalAlignment=HorizontalAlignment.Center;ring.Margin=new Thickness(0,2,0,14);stack.Children.Add(ring);
  string line=live?transport:percent.HasValue?T("Lida em ","Read on ")+When(session.BatteryAt):T("Ainda sem leitura","No reading yet");
  string note=live?(percent.Value<=20 && deviceSnapshot.Transport!="USB"?T("Carga baixa. Conecte o cabo quando puder.","Low charge. Connect the cable when you can."):T("Informada pelo teclado agora.","Reported by the keyboard just now."))
   :T("Conecte o cabo ou o receptor 2,4 GHz e atualize.","Connect the cable or the 2.4 GHz receiver and refresh.");
  foreach(var t in new[]{Label(line,13,Ink),Label(note,12,Muted)}){t.TextAlignment=TextAlignment.Center;t.Margin=new Thickness(0,0,0,4);stack.Children.Add(t);}
  return stack;
 }
 void Overview(){
  var hero=CardBody(LightingLabel(),null);
  hero.Children.Add(KeyboardPreview(false));Row(hero,Btn(T("Mudar cores","Change colors"),()=>Navigate("light"),true),Link(T("Ver efeitos","See effects"),()=>Navigate("effects")));
  var battery=CardBody(T("Bateria","Battery"),null);batteryHost=new ContentControl{Focusable=false};battery.Children.Add(batteryHost);
  var refresh=Link(T("Atualizar leitura","Refresh reading"),RefreshStatus);refresh.HorizontalAlignment=HorizontalAlignment.Center;refresh.Margin=new Thickness(0,12,0,10);battery.Children.Add(refresh);
  Split(Surface(hero),Surface(battery),272,760);
  var idle=Card(IdleHeadline(),IdleDetail());idle.Children.Add(IdleChecks());
  if(profile.Plan==PowerPlan.Maximum)Row(idle,Link(T("Voltar ao meu ajuste","Back to my settings"),()=>ApplyPlan(PowerPlan.Custom)),Link(T("Opções de bateria","Battery options"),()=>Navigate("performance")));
  else Row(idle,Btn(T("Economia máxima","Maximum saving"),()=>ApplyPlan(PowerPlan.Maximum),true),Link(T("Opções de bateria","Battery options"),()=>Navigate("performance")));
 }
 string LightingLabel(){
  if(profile.LightMode==2)return T("Luz das teclas desligada","Key lights off");
  if(profile.LightMode==1)return T("Efeito: ","Effect: ")+EffectNames()[Array.IndexOf(EffectModes,profile.EffectMode)];
  return profile.KeysLit?T("Suas cores por tecla","Your per-key colors"):T("Teclas sem cor","Keys without color");
 }

 // ---- Keyboard drawing
 static readonly int[] PaletteColors={0,0xFF4B4B,0xFF9340,0xFFD84A,0x4FDD7B,0x45DDE8,0x4F8DFF,0xA66BFF,0xF4F7FC};
 static int Hue(double t){double h=(t%1)*6,x=1-Math.Abs(h%2-1);double[] c=h<1?new[]{1,x,0}:h<2?new[]{x,1,0}:h<3?new[]{0,1,x}:h<4?new[]{0,x,1}:h<5?new[]{x,0,1}:new[]{1,0,x};return ((int)(70+185*c[0])<<16)|((int)(70+185*c[1])<<8)|(int)(70+185*c[2]);}
 // What the keyboard shows for the selected mode, not always the per-key drawing.
 int ShownColor(KeySpec k,bool editable){
  if(editable)return Scale(profile.Colors[k.index],profile.Brightness);
  if(profile.LightMode==2)return 0;
  if(profile.LightMode==1)return Scale(profile.EffectPalette==0?Hue(k.rect[0]/640.0):PaletteColors[profile.EffectPalette],40+profile.EffectBrightness*12);
  return Scale(profile.Colors[k.index],profile.Brightness);
 }
 static int Scale(int c,int percent){return ((((c>>16)&255)*percent/100)<<16)|((((c>>8)&255)*percent/100)<<8)|((c&255)*percent/100);}
 void PaintKey(Button key,int color,bool marked){
  bool off=color==0;int r=(color>>16)&255,g=(color>>8)&255,b=color&255;
  key.Background=off?B("#232932"):Rgb((byte)r,(byte)g,(byte)b);
  key.Foreground=B(off || (r*299+g*587+b*114)/1000<145?"#DCE3EC":"#10161F");
  key.BorderBrush=marked?B("#FFFFFF"):off?B("#333B46"):Brushes.Transparent;key.BorderThickness=new Thickness(marked?3:1);
 }
 UIElement KeyboardPreview(bool editable){
  var canvas=new Canvas{Width=600,Height=267};
  if(editable){keyboard=canvas;keyButtons.Clear();}
  foreach(var k in keys){
   var button=new Button{Content=k.name,Width=k.rect[2],Height=k.rect[3],FontSize=k.name.Length>5?7:9,MinHeight=0,Padding=new Thickness(0),Margin=new Thickness(0),Focusable=editable,IsHitTestVisible=editable};
   if(editable)button.ToolTip=k.name;
   PaintKey(button,ShownColor(k,editable),false);
   Canvas.SetLeft(button,k.rect[0]);Canvas.SetTop(button,k.rect[1]);canvas.Children.Add(button);
   if(editable){keyButtons[k.index]=button;button.Click+=(s,e)=>{if((Keyboard.Modifiers&ModifierKeys.Control)!=0){if(!selected.Add(k.index))selected.Remove(k.index);Repaint();return;}int color;if(!TryColor(out color))return;RememberColors();profile.Colors[k.index]=color;selected.Clear();Changed();};}
  }
  var knob=new Border{Width=39,Height=39,CornerRadius=new CornerRadius(22),Background=B("#2B323C"),BorderBrush=B("#4A5462"),BorderThickness=new Thickness(3)};Canvas.SetLeft(knob,539);Canvas.SetTop(knob,20);canvas.Children.Add(knob);
  var bar=new Border{Width=5,Height=125,CornerRadius=new CornerRadius(3),Background=B("#3C4552"),ToolTip=T("Barra lateral: o comando dela ainda não é conhecido","Side light: its command is still unknown")};Canvas.SetLeft(bar,531);Canvas.SetTop(bar,70);canvas.Children.Add(bar);
  var frame=new Border{Background=B("#0D1015"),BorderBrush=B("#232A34"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(16),Padding=new Thickness(18,14,18,14),Child=canvas};
  return new Viewbox{Stretch=Stretch.Uniform,Child=frame,MaxHeight=editable?330:250,Margin=new Thickness(0,0,0,18)};
 }
 void Repaint(){
  if(keyboard!=null)foreach(var k in keys){Button b;if(keyButtons.TryGetValue(k.index,out b))PaintKey(b,ShownColor(k,true),selected.Contains(k.index));}
  if(selection!=null)selection.Text=selected.Count>0?selected.Count+T(" tecla(s) marcadas. Use Pintar seleção."," key(s) selected. Use Paint selected."):T("Ctrl + clique marca várias teclas para pintar juntas.","Ctrl + click marks several keys to paint together.");
  UpdateApply();
 }
 void Lighting(){
  var preview=CardBody(null,null);preview.Children.Add(KeyboardPreview(true));selection=Text("",12.5,Muted);preview.Children.Add(selection);
  Row(preview,Btn(T("Pintar seleção","Paint selected"),()=>Paint(false),true),Link(T("Pintar todas","Paint all"),()=>Paint(true)),Link(T("Marcar todas","Select all"),()=>{foreach(var k in keys)selected.Add(k.index);Repaint();}),Link(T("Desfazer","Undo"),UndoColors),Link(T("Limpar","Clear"),()=>{RememberColors();foreach(var k in keys)profile.Colors[k.index]=0;selected.Clear();Changed();}));
  var paint=CardBody(T("Cor","Color"),null);
  var swatches=new WrapPanel{Margin=new Thickness(0,0,0,6)};foreach(int c in new[]{0x79B7FF,0x89F0CE,0x5BC8FF,0x8878F8,0xFF77AB,0xFF985C,0xFFD46A,0xF8FBFF,0x000000}){int color=c;var swatch=new Button{Width=36,Height=36,Background=Rgb((byte)(color>>16),(byte)(color>>8),(byte)color),Margin=new Thickness(0,0,9,10),Padding=new Thickness(0),ToolTip="#"+color.ToString("X6")};AutomationProperties.SetName(swatch,(string)swatch.ToolTip);swatch.Click+=(s,e)=>ChooseColor(color);swatches.Children.Add(swatch);swatchButtons[color]=swatch;}paint.Children.Add(swatches);
  hex=new TextBox{Text="#"+activeColor.ToString("X6"),Width=108,Margin=new Thickness(0,0,10,10),Padding=new Thickness(10,9,10,9),FontFamily=new FontFamily("Consolas"),MaxLength=7};AutomationProperties.SetName(hex,T("Cor hexadecimal","Hex color"));hex.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){int color;if(TryColor(out color)){ChooseColor(color);Keyboard.ClearFocus();}e.Handled=true;}};hex.LostKeyboardFocus+=(s,e)=>{int color;if(TryColor(out color))ChooseColor(color);};
  Row(paint,hex,Link(T("Mais cores…","More colors…"),()=>{int picked=ColorPicker.Pick(new WindowInteropHelper(this).Handle,activeColor);if(picked>=0)ChooseColor(picked);}));
  brushLabel=Text("",12,Muted);brushLabel.Margin=new Thickness(0,0,0,18);paint.Children.Add(brushLabel);UpdateBrush();
  var head=new DockPanel{Margin=new Thickness(0,0,0,8)};var value=Label(profile.Brightness+"%",13,Accent);DockPanel.SetDock(value,Dock.Right);head.Children.Add(value);head.Children.Add(Label(T("Brilho","Brightness"),13,Ink));paint.Children.Add(head);
  brightness=new Slider{Minimum=0,Maximum=100,Value=profile.Brightness,TickFrequency=1,IsSnapToTickEnabled=true,Margin=new Thickness(0,0,0,8)};AutomationProperties.SetName(brightness,T("Brilho das teclas","Key brightness"));
  brightness.ValueChanged+=(s,e)=>{if(profile.Brightness==(int)brightness.Value)return;profile.Brightness=(int)brightness.Value;value.Text=profile.Brightness+"%";Changed();};paint.Children.Add(brightness);
  paint.Children.Add(Text(T("Menos brilho gasta menos bateria.","Lower brightness uses less battery."),12,Muted));
  Split(Surface(preview),Surface(paint),272,760);
  var presets=Card(T("Combinações prontas","Ready-made looks"));Row(presets,Link("Mint",()=>Preset(0)),Link("Sunset",()=>Preset(1)),Link("Aurora",()=>Preset(2)),Link("WASD",()=>Preset(3)));Repaint();
 }
}
}
