using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;

namespace F75Studio {
public partial class Studio {
 TextBlock summarySleep,summaryLighting,pendingText;
 ProgressBar batteryMeter;
 static readonly string[] PageIds={"overview","light","effects","performance","macros","profiles","device"};

 void Navigate(string id){if(page==id)return;SaveLocal();page=id;Build();}
 TextBlock Label(string text,double size,string color){var t=Text(text,size,color);t.Margin=new Thickness(0);return t;}
 Border Surface(UIElement child,string fill=Panel){return new Border{Background=B(fill),BorderBrush=B("#303238"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(14),Padding=new Thickness(20),Child=child};}
 Button Link(string title,Action action){var b=Btn(title,action);b.Background=Brushes.Transparent;b.BorderBrush=B("#41454C");return b;}
 void Build(){
  ReleaseControls();summarySleep=null;summaryLighting=null;pendingText=null;batteryMeter=null;
  root=new Grid{Background=B(Bg)};
  root.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(230)});root.ColumnDefinitions.Add(new ColumnDefinition());
  root.RowDefinitions.Add(new RowDefinition{Height=new GridLength(44)});root.RowDefinitions.Add(new RowDefinition());
  root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});Content=root;
  var titlebar=new DockPanel{Background=B(Bg),LastChildFill=true};Grid.SetColumnSpan(titlebar,2);root.Children.Add(titlebar);
  var controls=new StackPanel{Orientation=Orientation.Horizontal};DockPanel.SetDock(controls,Dock.Right);titlebar.Children.Add(controls);
  var min=Btn("—",MinimizeWindow);var max=Btn("□",()=>WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized);var close=Btn("×",()=>Close());
  string[] windowLabels={T("Minimizar","Minimize"),T("Maximizar ou restaurar","Maximize or restore"),T("Fechar","Close")};int wi=0;
  foreach(var b in new[]{min,max,close}){b.Width=46;b.Margin=new Thickness(0);b.Padding=new Thickness(0);b.Background=Brushes.Transparent;b.BorderThickness=new Thickness(0);b.ToolTip=windowLabels[wi++];AutomationProperties.SetName(b,(string)b.ToolTip);WindowChrome.SetIsHitTestVisibleInChrome(b,true);controls.Children.Add(b);}
  var caption=Label("F75 STUDIO    /    1.0 FINAL",10,Muted);caption.Margin=new Thickness(22,0,0,0);caption.VerticalAlignment=VerticalAlignment.Center;titlebar.Children.Add(caption);

  var sidebar=new Border{Background=B("#151619"),BorderBrush=B("#2B2D32"),BorderThickness=new Thickness(0,0,1,0),Padding=new Thickness(18,18,18,16)};
  Grid.SetRow(sidebar,1);Grid.SetRowSpan(sidebar,3);root.Children.Add(sidebar);
  var sideGrid=new Grid();sideGrid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});sideGrid.RowDefinitions.Add(new RowDefinition());sideGrid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});sidebar.Child=sideGrid;
  nav=new StackPanel();sideGrid.Children.Add(nav);
  var brand=new StackPanel{Margin=new Thickness(8,0,0,26)};
  var logo=Label("F75",34,Accent);logo.FontWeight=FontWeights.Bold;brand.Children.Add(logo);brand.Children.Add(Text("S T U D I O",10,Muted));nav.Children.Add(brand);
  nav.Children.Add(Text(T("SEU TECLADO","YOUR KEYBOARD"),10,Muted));
  string[] labels={T("Visão geral","Overview"),T("Cores por tecla","Per-key colors"),T("Efeitos RGB","RGB effects"),T("Energia e resposta","Power and response"),"Macros",T("Perfis","Profiles"),T("Dispositivo e app","Device and app")};
  string[] icons={"\uE80F","\uE790","\uE7C1","\uE945","\uE768","\uE8B7","\uE713"};
  for(int i=0;i<PageIds.Length;i++){
   string id=PageIds[i];var b=Btn(labels[i],()=>Navigate(id));b.HorizontalContentAlignment=HorizontalAlignment.Stretch;b.Margin=new Thickness(0,0,0,5);b.Padding=new Thickness(13,12,10,12);b.BorderThickness=new Thickness(0);
   b.Background=B(page==id?"#22344D":"#151619");b.Foreground=B(page==id?Accent:"#BDC1C9");
   var item=new StackPanel{Orientation=Orientation.Horizontal};item.Children.Add(new TextBlock{Text=icons[i],FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=16,Width=29,VerticalAlignment=VerticalAlignment.Center});item.Children.Add(Label(labels[i],13,page==id?Accent:"#BDC1C9"));b.Content=item;AutomationProperties.SetName(b,labels[i]);nav.Children.Add(b);
  }
  var bottom=new StackPanel();Grid.SetRow(bottom,2);sideGrid.Children.Add(bottom);
  connectionText=Text("",12,Accent);batteryText=Text("",12,Muted);
  var connection=new StackPanel();connection.Children.Add(Text("FREE WOLF F75",12));connection.Children.Add(connectionText);connection.Children.Add(batteryText);
  batteryMeter=new ProgressBar{Minimum=0,Maximum=100,Height=4,Foreground=B(Accent),Background=B("#36383D"),BorderThickness=new Thickness(0)};connection.Children.Add(batteryMeter);bottom.Children.Add(Surface(connection,"#1C1E22"));
  var languages=Combo(new[]{"Português (Brasil)","English"},language=="en"?1:0,190);languages.Margin=new Thickness(0,16,0,10);AutomationProperties.SetName(languages,T("Idioma","Language"));languages.SelectionChanged+=(s,e)=>{language=languages.SelectedIndex==1?"en":"pt-BR";profile.Language=language;SaveLocal();Build();};bottom.Children.Add(languages);bottom.Children.Add(Label("1.0 Final  ·  Windows",11,Muted));

  var scroll=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};Grid.SetColumn(scroll,1);Grid.SetRow(scroll,1);root.Children.Add(scroll);
  content=new StackPanel{Margin=new Thickness(30,20,30,18)};scroll.Content=content;
  content.Children.Add(Text("FREE WOLF  /  F75",10,Accent));
  var heading=Text(labels[Array.IndexOf(PageIds,page)],30);heading.FontWeight=FontWeights.SemiBold;content.Children.Add(heading);
  string[] descriptions={T("Seu teclado, suas preferências. Tudo em um só lugar.","Your keyboard, your preferences. All in one place."),T("Escolha uma cor. Crie um teclado que é só seu.","Pick a color. Make this keyboard yours."),T("Dê movimento às suas cores.","Put your colors in motion."),T("Mais autonomia, com a resposta que você precisa.","More battery life, with the response you need."),T("Transforme sequências em um toque.","Turn sequences into a single keypress."),T("Guarde suas combinações e leve para outro computador.","Save your setups and take them to another computer."),T("Conexão, diagnóstico e preferências do Studio.","Connection, diagnostics and Studio preferences.")};
  var description=Text(descriptions[Array.IndexOf(PageIds,page)],14,Muted);description.Margin=new Thickness(0,0,0,24);content.Children.Add(description);
  if(page=="overview")Overview();else if(page=="light")Lighting();else if(page=="effects")Effects();else if(page=="performance")Performance();else if(page=="macros")Macros();else if(page=="profiles")Profiles();else Device();

  var command=new Border{Background=B("#18283B"),BorderBrush=B("#385776"),BorderThickness=new Thickness(0,1,0,0),Padding=new Thickness(30,14,30,14),Visibility=page=="light"?Visibility.Visible:Visibility.Collapsed};Grid.SetColumn(command,1);Grid.SetRow(command,2);root.Children.Add(command);
  var cg=new DockPanel();command.Child=cg;applyButton=Btn(T("Aplicar cores ao teclado","Apply colors to keyboard"),ApplyColors,true);applyButton.Margin=new Thickness(12,0,0,0);DockPanel.SetDock(applyButton,Dock.Right);cg.Children.Add(applyButton);applyLabel=Label("",13,"#D5E7FF");applyLabel.VerticalAlignment=VerticalAlignment.Center;cg.Children.Add(applyLabel);
  var footer=new Border{Background=B("#151619"),BorderBrush=B("#2B2D32"),BorderThickness=new Thickness(0,1,0,0),Padding=new Thickness(24,12,24,12)};Grid.SetColumn(footer,1);Grid.SetRow(footer,3);root.Children.Add(footer);
  var fg=new DockPanel();footer.Child=fg;retryButton=Btn(T("Enviar pendências","Send pending settings"),()=>ApplySettings(pending),true);retryButton.Margin=new Thickness(12,0,0,0);DockPanel.SetDock(retryButton,Dock.Right);fg.Children.Add(retryButton);
  var messages=new StackPanel{VerticalAlignment=VerticalAlignment.Center};pendingText=Text("",11,Accent);messages.Children.Add(pendingText);status=Label(lastStatus==""?ConnectionGuidance():lastStatus,12,Muted);messages.Children.Add(status);fg.Children.Add(messages);
  sideGrid.IsEnabled=!busy;content.IsEnabled=!busy;applyButton.IsEnabled=!busy;UpdateDeviceLabels();UpdateApply();
 }

 void Overview(){
  var hero=Card(T("Seu F75. Do seu jeito.","Your F75. Your way."),T("81 teclas para criar. Ajustes enviados por USB e guardados no perfil local.","81 keys to make your own. Settings sent over USB and saved in your local profile."));
  hero.Children.Add(KeyboardPreview(false));Row(hero,Btn(T("Personalizar cores","Customize colors"),()=>Navigate("light"),true),Link(T("Explorar efeitos","Explore effects"),()=>Navigate("effects")));
  var metrics=new Grid{Margin=new Thickness(0,0,0,16)};metrics.ColumnDefinitions.Add(new ColumnDefinition());metrics.ColumnDefinitions.Add(new ColumnDefinition());content.Children.Add(metrics);
  var energy=new StackPanel();energy.Children.Add(Text(T("SUSPENSÃO SELECIONADA","SELECTED SLEEP"),10,Muted));summarySleep=Text("",22,Accent);energy.Children.Add(summarySleep);energy.Children.Add(Label(T("Tempo sem usar o teclado","Keyboard inactivity timeout"),12,Muted));var es=Surface(energy);es.Margin=new Thickness(0,0,8,0);metrics.Children.Add(es);
  var light=new StackPanel();light.Children.Add(Text(T("ILUMINAÇÃO SELECIONADA","SELECTED LIGHTING"),10,Muted));summaryLighting=Text("",22);light.Children.Add(summaryLighting);light.Children.Add(Label(T("Salva no seu perfil","Saved in your profile"),12,Muted));var ls=Surface(light);ls.Margin=new Thickness(8,0,0,0);Grid.SetColumn(ls,1);metrics.Children.Add(ls);
  var power=Card(T("Menos recargas. Mais tempo com você.","Less charging. More time with you."),T("Economia de bateria: suspender após 2 minutos e apagar o RGB das teclas. Suas cores ficam salvas para restaurar depois.","Battery saver: sleep after 2 minutes and turn key RGB off. Your colors stay saved for later."));
  Row(power,Btn(T("Economizar bateria","Save battery"),EnableBatterySaver,true),Link(T("Ajustar energia","Power settings"),()=>Navigate("performance")));
  power.Children.Add(Text(T("Conecte o cabo USB para enviar. Depois, confira a suspensão usando o receptor 2,4 GHz com o app fechado.","Connect USB to send. Then check sleep over the 2.4 GHz receiver with the app closed."),12,Muted));
 }

 UIElement KeyboardPreview(bool editable){
  var canvas=new Canvas{Width=600,Height=267,Background=B("#111215")};
  if(editable){keyboard=canvas;keyButtons.Clear();}
  foreach(var k in keys){
   int value=profile.Colors[k.index];int percent=profile.LightMode==2?0:profile.Brightness;
   byte r=(byte)(((value>>16)&255)*percent/100),g=(byte)(((value>>8)&255)*percent/100),bl=(byte)((value&255)*percent/100);
   bool off=percent==0||value==0;var button=new Button{Content=k.name,Width=k.rect[2],Height=k.rect[3],FontSize=k.name.Length>5?7:9,MinHeight=0,Padding=new Thickness(0),Margin=new Thickness(0),ToolTip=k.name,Background=off?B("#292C31"):Rgb(r,g,bl),Foreground=B(off || (r*299+g*587+bl*114)/1000<145?"#F3F7FC":"#172017"),BorderBrush=B("#50545A"),Focusable=editable,IsHitTestVisible=editable};
   Canvas.SetLeft(button,k.rect[0]);Canvas.SetTop(button,k.rect[1]);canvas.Children.Add(button);
   if(editable){keyButtons[k.index]=button;button.Click+=(s,e)=>{if((Keyboard.Modifiers&ModifierKeys.Control)!=0){if(!selected.Add(k.index))selected.Remove(k.index);Repaint();return;}int color;if(!TryColor(out color))return;RememberColors();profile.Colors[k.index]=color;selected.Clear();Changed();};}
  }
  var knob=new Border{Width=39,Height=39,CornerRadius=new CornerRadius(22),Background=B("#393D42"),BorderBrush=B("#666B72"),BorderThickness=new Thickness(3)};Canvas.SetLeft(knob,539);Canvas.SetTop(knob,20);canvas.Children.Add(knob);
  var bar=new Border{Width=5,Height=125,CornerRadius=new CornerRadius(3),Background=B("#656B73"),ToolTip=T("Barra lateral: controle separado indisponível","Side light: separate control unavailable")};Canvas.SetLeft(bar,531);Canvas.SetTop(bar,70);canvas.Children.Add(bar);
  var frame=new Border{Background=B("#111215"),CornerRadius=new CornerRadius(16),Padding=new Thickness(22,18,22,18),Child=canvas};
  return new Viewbox{Stretch=Stretch.Uniform,Child=frame,MaxHeight=page=="overview"?205:255,Margin=new Thickness(0,12,0,20)};
 }

 void Lighting(){
  var preview=Card(T("Sua composição","Your composition"),T("Clique para pintar. Ctrl + clique para selecionar várias teclas.","Click to paint. Ctrl + click to select multiple keys."));preview.Children.Add(KeyboardPreview(true));selection=Text("",12,Muted);preview.Children.Add(selection);
  Row(preview,Btn(T("Pintar seleção","Paint selected"),()=>Paint(false),true),Link(T("Selecionar todas","Select all"),()=>{foreach(var k in keys)selected.Add(k.index);Repaint();}),Link(T("Desfazer","Undo"),UndoColors),Link(T("Limpar","Clear"),()=>{RememberColors();foreach(var k in keys)profile.Colors[k.index]=0;selected.Clear();Changed();}));
  var paletteCard=Card(T("Cor e brilho","Color and brightness"));
  var swatches=new WrapPanel();foreach(int color in new[]{0x79B7FF,0x89F0CE,0x5BC8FF,0x8878F8,0xFF77AB,0xFF985C,0xFFD46A,0xF8FBFF,0x000000}){var swatch=new Button{Width=36,Height=36,Background=Rgb((byte)(color>>16),(byte)(color>>8),(byte)color),BorderBrush=B("#50545A"),Margin=new Thickness(0,0,10,14),Padding=new Thickness(0),ToolTip="#"+color.ToString("X6")};AutomationProperties.SetName(swatch,(string)swatch.ToolTip);swatch.Click+=(s,e)=>ChooseColor(color);swatches.Children.Add(swatch);swatchButtons[color]=swatch;}paletteCard.Children.Add(swatches);
  hex=new TextBox{Text="#"+activeColor.ToString("X6"),Width=126,Margin=new Thickness(0,0,10,10),Padding=new Thickness(12),FontFamily=new FontFamily("Consolas"),MaxLength=7};AutomationProperties.SetName(hex,T("Cor hexadecimal","Hex color"));hex.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){int color;if(TryColor(out color)){ChooseColor(color);Keyboard.ClearFocus();}e.Handled=true;}};hex.LostKeyboardFocus+=(s,e)=>{int color;if(TryColor(out color))ChooseColor(color);};
  brushLabel=Text("",12,Muted);Row(paletteCard,hex,Link(T("Mais cores…","More colors…"),()=>{int picked=ColorPicker.Pick(new WindowInteropHelper(this).Handle,activeColor);if(picked>=0)ChooseColor(picked);}),brushLabel);UpdateBrush();
  brightness=new Slider{Minimum=0,Maximum=100,Value=profile.Brightness,TickFrequency=1,IsSnapToTickEnabled=true,Width=195,Margin=new Thickness(0,5,12,12)};AutomationProperties.SetName(brightness,T("Brilho RGB","RGB brightness"));var brightnessValue=Text(profile.Brightness+"%",16,Accent);brightness.ValueChanged+=(s,e)=>{if(profile.Brightness==(int)brightness.Value)return;profile.Brightness=(int)brightness.Value;brightnessValue.Text=profile.Brightness+"%";Changed();};Row(paletteCard,Field(T("Brilho das teclas","Key brightness"),brightness),brightnessValue);
  // Keep the color inspector beside the keyboard on wide windows, below it on compact ones.
  var previewBorder=(Border)preview.Parent;var paletteBorder=(Border)paletteCard.Parent;
  content.Children.Remove(previewBorder);content.Children.Remove(paletteBorder);
  var editor=new Grid();editor.ColumnDefinitions.Add(new ColumnDefinition());editor.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(280)});editor.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});editor.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});editor.Children.Add(previewBorder);editor.Children.Add(paletteBorder);content.Children.Add(editor);
  Action arrange=()=>{bool wide=ActualWidth>=1160;editor.ColumnDefinitions[1].Width=new GridLength(wide?280:0);Grid.SetColumn(paletteBorder,wide?1:0);Grid.SetRow(paletteBorder,wide?0:1);previewBorder.Margin=new Thickness(0,0,wide?16:0,16);};arrange();root.SizeChanged+=(s,e)=>arrange();
  var presets=Card(T("Um ponto de partida","A place to start"));Row(presets,Link("Mint",()=>Preset(0)),Link("Sunset",()=>Preset(1)),Link("Aurora",()=>Preset(2)),Link("WASD",()=>Preset(3)),Link(T("Pintar todas","Paint all"),()=>Paint(true)));Repaint();
 }

 string SleepLabel(){return new[]{T("2 minutos","2 minutes"),T("15 minutos","15 minutes"),T("30 minutos","30 minutes"),T("Desativada","Disabled")}[profile.Sleep-1];}
 void UpdateSummary(){
  if(summarySleep!=null)summarySleep.Text=SleepLabel();
  if(summaryLighting!=null)summaryLighting.Text=profile.LightMode==2?T("RGB desligado","RGB off"):profile.LightMode==1?T("Efeito RGB","RGB effect"):T("Cores por tecla","Per-key colors");
  if(pendingText!=null){pendingText.Text=pending==KeyboardChanges.None?T("SEM AJUSTES PENDENTES","NO PENDING SETTINGS"):T("ALTERAÇÕES PENDENTES NO TECLADO","CHANGES PENDING ON KEYBOARD");pendingText.Margin=new Thickness(0,0,0,4);}
  if(batteryMeter!=null){bool known=deviceSnapshot!=null && deviceSnapshot.BatteryPercent.HasValue;batteryMeter.Visibility=known?Visibility.Visible:Visibility.Collapsed;if(known){batteryMeter.Value=deviceSnapshot.BatteryPercent.Value;batteryMeter.Foreground=B(batteryMeter.Value<=20?"#FFBD7A":Accent);}}
 }
 void EnableBatterySaver(){ApplySettings(profile.BatterySaver());UpdateSummary();}
 void Performance(){
  var saver=Card(T("Economia de bateria","Battery saver"),T("Suspensão em 2 minutos + RGB das teclas desligado. As cores do perfil e a resposta das teclas são preservadas.","Sleep after 2 minutes + key RGB off. Profile colors and key response are preserved."));
  Row(saver,Btn(T("Ativar economia de bateria","Enable battery saver"),()=>{var changes=profile.BatterySaver();sleep.SelectedIndex=0;ApplySettings(changes);},true),Link(T("Restaurar minhas cores","Restore my colors"),()=>ToggleRgb(false)));
  var c=Card(T("Suspender quando não estiver usando","Sleep when idle"),T("O teclado controla a suspensão. O Studio pode ficar fechado depois do envio.","The keyboard controls sleep. Studio can stay closed after sending."));
  sleep=Combo(new[]{T("2 minutos · recomendado","2 minutes · recommended"),T("15 minutos","15 minutes"),T("30 minutos","30 minutes"),T("Não suspender","Never sleep")},profile.Sleep-1,270);AutomationProperties.SetName(sleep,T("Tempo até suspender","Sleep timeout"));
  Row(c,sleep,Btn(T("Aplicar suspensão","Apply sleep"),()=>{profile.Sleep=sleep.SelectedIndex+1;ApplySettings(KeyboardChanges.Sleep);},true));
  c.Children.Add(Text(T("1 minuto não está disponível no protocolo conhecido. O menor tempo é 2 minutos. O envio USB não confirma a retenção após desligar o teclado.","1 minute is unavailable in the known protocol. The minimum is 2 minutes. USB sending does not confirm retention after powering off the keyboard."),12,Muted));
  c.Children.Add(Text(T("Para usar no 2,4 GHz: envie pelo cabo USB, feche o app, volte para o receptor e deixe o teclado parado por pelo menos 2 minutos. Confira se dorme e acorda ao pressionar uma tecla.","For 2.4 GHz: send over USB, close the app, switch to the receiver and leave the keyboard idle for at least 2 minutes. Check that it sleeps and wakes on a keypress."),13,Muted));
  var response=Card(T("Resposta das teclas","Key response"),T("Baixa latência agora mantém sua escolha de suspensão. Se houver toques duplicados, experimente um nível maior.","Low latency now keeps your sleep choice. If you see duplicate presses, try a higher level."));
  latency=Combo(new[]{T("1 · Menor atraso","1 · Lowest delay"),T("2 · Equilibrado","2 · Balanced"),T("3 · Mais filtragem","3 · More filtering")},profile.Response-1,230);AutomationProperties.SetName(latency,T("Nível de resposta","Response level"));Row(response,latency,Btn(T("Aplicar resposta","Apply response"),()=>{profile.Response=latency.SelectedIndex+1;ApplySettings(KeyboardChanges.Response);}),Link(T("Baixa latência","Low latency"),()=>{latency.SelectedIndex=0;ApplySettings(profile.LowLatency());}));
  var test=Card(T("Experimente a digitação","Try typing"),T("Digite aqui para conferir a resposta após ajustar.","Type here to check the response after adjusting."));test.Children.Add(new TextBox{Height=85,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,Padding=new Thickness(12)});
 }
}
}
