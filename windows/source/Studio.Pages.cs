using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;

namespace F75Studio {
// Effects, battery, macros, profiles and device pages.
public partial class Studio {
 // ---- Battery
 void ApplyPlan(PowerPlan plan){if(busy || closeRequested)return;ApplySettings(session.Apply(profile,plan));}
 void ToggleRgb(bool off){if(busy || closeRequested)return;ApplySettings(off?session.LightsOff(profile):session.LightsOn(profile));}
 void RefreshStatus(){Run(async()=>{await Query();SetStatus(ConnectionGuidance());},false);}
 string SleepLabel(int tier){return new[]{T("2 minutos","2 minutes"),T("15 minutos","15 minutes"),T("30 minutos","30 minutes"),T("Nunca","Never")}[tier-1];}
 bool PowerPending{get{return (pending&(KeyboardChanges.Lighting|KeyboardChanges.Sleep))!=0;}}
 string IdleHeadline(){
  if(profile.Sleep==4)return T("Parado, o teclado continua gastando","The keyboard keeps draining when idle");
  if(PowerPending)return T("Falta enviar a economia ao teclado","Your battery settings are not on the keyboard yet");
  if(profile.Plan==PowerPlan.Maximum)return T("Economia máxima escolhida","Maximum saving selected");
  return profile.Sleep==1?T("Dorme rápido quando você para","Goes to sleep soon after you stop"):T("Dá para gastar menos com o teclado parado","The keyboard could use less when idle");
 }
 string IdleDetail(){
  if(PowerPending)return T("Conecte o cabo USB. O teclado só recebe ajustes por ele.","Connect the USB cable. The keyboard only takes settings through it.");
  if(profile.Sleep==4)return T("A suspensão está desligada, então ele nunca dorme.","Sleep is turned off, so it never rests.");
  return T("O próprio teclado cuida disso, mesmo com o Studio fechado.","The keyboard handles this itself, even with Studio closed.");
 }
 UIElement Check(string glyph,string title,string value,string note,bool good){
  var stack=new StackPanel();
  var top=new DockPanel{Margin=new Thickness(0,0,0,9)};var state=Glyph(good?"\uE73E":"\uE7BA",13,good?Good:Warn);AutomationProperties.SetName(state,good?T("Econômico","Efficient"):T("Gasta mais","Uses more"));DockPanel.SetDock(state,Dock.Right);top.Children.Add(state);
  var icon=Glyph(glyph,14,Muted);icon.Margin=new Thickness(0,0,8,0);top.Children.Add(icon);top.Children.Add(Label(title,12.5,Muted));stack.Children.Add(top);
  var v=Label(value,16,Ink);v.FontWeight=FontWeights.SemiBold;v.Margin=new Thickness(0,0,0,3);stack.Children.Add(v);stack.Children.Add(Label(note,12,Muted));
  return new Border{Background=B("#10141A"),CornerRadius=new CornerRadius(10),Padding=new Thickness(15,13,15,14),Child=stack};
 }
 UIElement IdleChecks(){
  bool lit=profile.KeysLit,dim=lit && (profile.LightMode==1?profile.EffectBrightness<=Profile.BalancedEffectBrightness:profile.Brightness<=Profile.BalancedBrightness);
  return Tiles(185,
   Check("\uE706",T("Luz das teclas","Key lights"),!lit?T("Desligada","Off"):dim?T("Reduzida","Dimmed"):T("Acesa","On"),!lit?T("Não gasta com luz de tecla.","No power spent on key lights."):T("Gasta enquanto ele está acordado.","Uses power while it is awake."),!lit || dim),
   Check("\uE708",T("Dorme depois de","Sleeps after"),SleepLabel(profile.Sleep),profile.Sleep==1?T("O menor tempo que ele aceita.","The shortest time it accepts."):profile.Sleep==4?T("É o que mais gasta parado.","This drains the most when idle."):T("Fica acordado todo esse tempo.","It stays awake for all that time."),profile.Sleep==1),
   Check("\uE88E",T("No teclado","On the keyboard"),PowerPending?T("Falta enviar","Not sent yet"):T("Nada pendente","Nothing pending"),PowerPending?T("Precisa do cabo USB.","Needs the USB cable."):T("Pode usar sem fio.","Ready for wireless use."),!PowerPending));
 }
 Button PlanTile(PowerPlan plan,string glyph,string title,string detail){
  bool on=profile.Plan==plan;var stack=new StackPanel();
  var top=new DockPanel{Margin=new Thickness(0,0,0,12)};if(on){var check=Glyph("\uE73E",14,Accent);DockPanel.SetDock(check,Dock.Right);top.Children.Add(check);}var icon=Glyph(glyph,20,on?Accent:"#A9B4C2");icon.HorizontalAlignment=HorizontalAlignment.Left;top.Children.Add(icon);stack.Children.Add(top);
  var t=Label(title,15,Ink);t.FontWeight=FontWeights.SemiBold;t.Margin=new Thickness(0,0,0,4);stack.Children.Add(t);var d=Label(detail,12.5,Muted);d.FontWeight=FontWeights.Normal;stack.Children.Add(d);
  var b=Btn("",()=>ApplyPlan(plan));b.Content=stack;b.HorizontalContentAlignment=HorizontalAlignment.Stretch;b.VerticalContentAlignment=VerticalAlignment.Top;b.Padding=new Thickness(16,15,16,16);b.Background=B(on?"#1A2839":Raised);b.BorderBrush=B(on?"#4F86C2":"#2C3440");
  AutomationProperties.SetName(b,title+". "+detail);AutomationProperties.SetItemStatus(b,on?T("Selecionado","Selected"):"");
  return b;
 }
 string OwnSettings(){
  var r=session.Restore!=null && profile.Plan!=PowerPlan.Custom?session.Restore:PowerRestore.From(profile);
  string light=profile.Plan==PowerPlan.Custom && profile.LightMode==2?T("Luz desligada","Lights off"):r.LightMode==1?T("Efeito, brilho ","Effect, brightness ")+r.EffectBrightness+T(" de 5"," of 5"):T("Suas cores, brilho ","Your colors, brightness ")+r.Brightness+"%";
  return light+". "+(r.Sleep==4?T("Nunca dorme.","Never sleeps."):T("Dorme em ","Sleeps in ")+SleepLabel(r.Sleep)+".");
 }
 void Performance(){
  var plans=Card(T("Modo de bateria","Battery mode"),T("Um clique envia luz e suspensão ao teclado. Suas cores ficam guardadas.","One click sends lighting and sleep to the keyboard. Your colors are kept."));
  plans.Children.Add(Tiles(185,
   PlanTile(PowerPlan.Maximum,"\uE708",T("Economia máxima","Maximum saving"),T("Teclas apagadas. Dorme em 2 minutos.","Keys off. Sleeps in 2 minutes.")),
   PlanTile(PowerPlan.Balanced,"\uE706",T("Equilíbrio","Balanced"),T("Luz reduzida. Dorme em 2 minutos.","Dimmed light. Sleeps in 2 minutes.")),
   PlanTile(PowerPlan.Custom,"\uE771",T("Meu ajuste","My settings"),OwnSettings())));
  var idle=Card(IdleHeadline(),IdleDetail());idle.Children.Add(IdleChecks());
  idle.Children.Add(Text(T("Dormindo, ele ainda usa um pouco de energia para acordar com um toque. Para gasto zero, desligue o teclado na chave. A barra lateral pode continuar acesa: o comando dela ainda não é conhecido.","While asleep it still uses a little power so a keypress can wake it. For zero use, turn the keyboard off at its switch. The side light may stay on: its command is still unknown."),12.5,Muted));
  var c=Card(T("Dormir depois de","Sleep after"),T("Tempo sem tocar no teclado. 2 minutos é o menor que ele aceita.","Time without touching the keyboard. 2 minutes is the shortest it accepts."));
  c.Children.Add(Segments(T("Dormir depois de","Sleep after"),Enumerable.Range(1,4).Select(SleepLabel).ToArray(),profile.Sleep-1,i=>{profile.Sleep=i+1;ApplySettings(KeyboardChanges.Sleep);}));
  var response=Card(T("Resposta das teclas","Key response"),T("Se aparecerem letras repetidas, use mais filtragem.","If letters repeat, use more filtering."));
  response.Children.Add(Segments(T("Resposta das teclas","Key response"),new[]{T("Mais rápida","Fastest"),T("Equilibrada","Balanced"),T("Mais filtragem","More filtering")},profile.Response-1,i=>{profile.Response=i+1;ApplySettings(KeyboardChanges.Response);}));
  var typing=new TextBox{Height=74,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,Padding=new Thickness(12),Margin=new Thickness(0,0,0,8),VerticalContentAlignment=VerticalAlignment.Top};AutomationProperties.SetName(typing,T("Teste de digitação","Typing test"));
  response.Children.Add(Field(T("Digite para testar","Type to test"),typing));
 }

 // ---- Effects
 static readonly int[] EffectModes=Enumerable.Range(1,20).Concat(new[]{22,23}).ToArray();
 string[] EffectNames(){
  return language=="en"
   ?new[]{"Horizontal ripples","Stars","Vertical ripples","Double expansion","Spectrum cycle","Kaleidoscope","Static","Breathing","Crossing","Aurora","Per-key breathing","Panorama","Snake","Tornado","Top / bottom three","Rain","Windmill","Sine wave","Gallop","Crisscross","Music rhythm (test)","Screen rhythm (test)"}
   :new[]{"Ondas horizontais","Estrelas","Ondas verticais","Expansão dupla","Ciclo de cores","Caleidoscópio","Estático","Respiração","Cruzamento","Aurora","Respiração por tecla","Panorama","Serpente","Tornado","Três acima / abaixo","Chuva","Catavento","Senoidal","Cavalgada","Entrelaçado","Ritmo de música (teste)","Ritmo de tela (teste)"};
 }
 void Effects(){
  int mode=profile.EffectMode,light=profile.EffectBrightness,pace=profile.EffectSpeed,way=profile.EffectDirection,tone=profile.EffectPalette;
  var card=Card(T("Animação","Animation"));
  var grid=new WrapPanel{Margin=new Thickness(0,0,0,6)};var choices=new Dictionary<int,Button>();string[] names=EffectNames();
  Action paint=()=>{foreach(var pair in choices){bool on=pair.Key==mode;pair.Value.Background=B(on?"#2A4668":Raised);pair.Value.BorderBrush=B(on?"#5C97D8":"#2C3440");pair.Value.Foreground=B(on?"#E3EFFF":"#C1C9D4");AutomationProperties.SetItemStatus(pair.Value,on?T("Selecionado","Selected"):"");}};
  for(int i=0;i<EffectModes.Length;i++){int id=EffectModes[i];var b=Btn(names[i],()=>{mode=id;paint();});b.FontWeight=FontWeights.Normal;b.Margin=new Thickness(0,0,8,8);b.Padding=new Thickness(14,8,14,8);choices[id]=b;grid.Children.Add(b);}
  paint();card.Children.Add(grid);
  card.Children.Add(Text(T("Os dois modos em teste podem depender do programa original. Alguns efeitos usam cor ou direção própria.","The two test modes may depend on the original software. Some effects use their own color or direction."),12,Muted));
  var tune=Card(T("Cor e movimento","Color and motion"));
  string[] tones=language=="en"?new[]{"Rainbow","Red","Orange","Yellow","Green","Cyan","Blue","Purple","White"}:new[]{"Arco-íris","Vermelho","Laranja","Amarelo","Verde","Ciano","Azul","Roxo","Branco"};
  var swatches=new WrapPanel();var toneButtons=new List<Button>();
  Action paintTone=()=>{for(int i=0;i<toneButtons.Count;i++){toneButtons[i].BorderBrush=B(i==tone?"#FFFFFF":"#3A4350");toneButtons[i].BorderThickness=new Thickness(i==tone?3:1);AutomationProperties.SetItemStatus(toneButtons[i],i==tone?T("Selecionado","Selected"):"");}};
  for(int i=0;i<tones.Length;i++){
   int id=i;var b=Btn("",()=>{tone=id;paintTone();});b.Width=36;b.Height=36;b.Padding=new Thickness(0);b.Margin=new Thickness(0,0,9,8);b.ToolTip=tones[i];AutomationProperties.SetName(b,tones[i]);
   if(i==0){var g=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(1,1)};for(int s=0;s<=5;s++){int c=Hue(s/6.0);g.GradientStops.Add(new GradientStop(Color.FromRgb((byte)(c>>16),(byte)(c>>8),(byte)c),s/5.0));}g.Freeze();b.Background=g;}
   else{int c=PaletteColors[i];b.Background=Rgb((byte)(c>>16),(byte)(c>>8),(byte)c);}
   toneButtons.Add(b);swatches.Children.Add(b);
  }
  paintTone();tune.Children.Add(Field(T("Cor","Color"),swatches));
  string[] five={"1","2","3","4","5"};
  Row(tune,Field(T("Brilho","Brightness"),Segments(T("Brilho","Brightness"),five,light-1,i=>light=i+1)),Field(T("Velocidade","Speed"),Segments(T("Velocidade","Speed"),five,pace-1,i=>pace=i+1)),Field(T("Direção","Direction"),Segments(T("Direção","Direction"),new[]{"1","2","3","4"},way,i=>way=i)));
  Row(tune,Btn(T("Aplicar efeito","Apply effect"),()=>{
   profile.EffectMode=mode;profile.EffectBrightness=light;profile.EffectSpeed=pace;profile.EffectDirection=way;profile.EffectPalette=tone;profile.LightMode=1;
   ApplySettings(KeyboardChanges.Lighting);
  },true),Link(T("Desligar luz das teclas","Turn key lights off"),()=>ToggleRgb(true)),Link(T("Ligar luz das teclas","Turn key lights on"),()=>ToggleRgb(false)));
  var side=Card(T("Barra de luz lateral","Side light bar"));
  side.Children.Add(Text(T("O Studio ainda não controla essa barra: não foi encontrado um comando para ela. Em outras versões do F75, Fn + Shift esquerdo muda o efeito da barra. Se não funcionar no seu, não use combinações de reset.","Studio does not control this bar yet: no command was found for it. On other F75 versions, Fn + Left Shift changes the bar effect. If it does nothing on yours, do not try reset combinations."),13,Muted));
 }

 // ---- Macros
 void Macros(){
  var c=Card(T("Sequência no teclado (em teste)","On-keyboard sequence (in testing)"),T("O envio de macros ainda não foi confirmado neste teclado. Comece por uma tecla que você usa pouco. Até 60 eventos.","Macro sending is not confirmed on this keyboard yet. Start with a key you rarely use. Up to 60 events."));
  var targets=keys.Where(k=>k.name!="Fn").ToList();trigger=Combo(targets.Select(k=>k.name+" · "+k.index),targets.FindIndex(k=>k.name=="End"),250);c.Children.Add(Field(T("Tecla de acionamento · camada principal","Trigger key · main layer"),trigger));
  var preset=Combo(new[]{T("Copiar (Ctrl+C)","Copy (Ctrl+C)"),T("Colar (Ctrl+V)","Paste (Ctrl+V)"),T("Salvar (Ctrl+S)","Save (Ctrl+S)"),T("Desfazer (Ctrl+Z)","Undo (Ctrl+Z)")},0,250);
  Row(c,preset,Link(T("Carregar sequência","Load sequence"),()=>{int[] codes={6,25,22,29};events=new List<MacroEvent>{new MacroEvent{Code=224,Delay=10},new MacroEvent{Code=codes[preset.SelectedIndex],Delay=20},new MacroEvent{Code=codes[preset.SelectedIndex],Release=true,Delay=10},new MacroEvent{Code=224,Release=true,Delay=10}};macroText.Text=Json.Serialize(events);}));
  c.Children.Add(Text(T("Gravar uma sequência","Record a sequence"),15));
  macroCapture=new TextBox{Text=T("Clique em Iniciar gravação e digite aqui…","Click Start recording and type here…"),Height=55,IsReadOnly=true,Focusable=true,Padding=new Thickness(14),Margin=new Thickness(0,0,0,10),BorderBrush=B("#3A4350")};
  macroCapture.PreviewKeyDown+=(s,e)=>{if(!macroRecording)return;Key k=e.Key==Key.System?e.SystemKey:e.Key;int code=HidUsage(k);if(code>0 && !macroHeld.Contains(k) && events.Count+macroHeld.Count+2<=60){macroHeld.Add(k);events.Add(new MacroEvent{Code=code,Delay=(int)Math.Max(10,Math.Min(31000,macroClock.ElapsedMilliseconds))});macroClock.Restart();macroText.Text=Json.Serialize(events);}e.Handled=true;};
  macroCapture.PreviewKeyUp+=(s,e)=>{if(!macroRecording)return;Key k=e.Key==Key.System?e.SystemKey:e.Key;int code=HidUsage(k);if(code>0 && macroHeld.Remove(k) && events.Count<60){events.Add(new MacroEvent{Code=code,Release=true,Delay=(int)Math.Max(10,Math.Min(31000,macroClock.ElapsedMilliseconds))});macroClock.Restart();macroText.Text=Json.Serialize(events);}e.Handled=true;};
  Row(c,Btn(T("Iniciar gravação","Start recording"),StartMacroRecording,true),Link(T("Parar gravação","Stop recording"),()=>StopMacroRecording(true)));
  c.Children.Add(macroCapture);
  c.Children.Add(Text(T("Editor de eventos: Code = uso USB HID; Release = soltar; Delay = intervalo em ms (quantizado pelo firmware).","Event editor: Code = USB HID usage; Release = key up; Delay = interval in ms (quantized by firmware)."),13,Muted));
  macroText=new TextBox{Text=macroDraft,Height=160,AcceptsReturn=true,VerticalContentAlignment=VerticalAlignment.Top,Margin=new Thickness(0,0,0,14),TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Padding=new Thickness(12),FontFamily=new FontFamily("Consolas")};
  macroText.TextChanged+=(s,e)=>macroDraft=((TextBox)s).Text;
  macroCapture.LostKeyboardFocus+=(s,e)=>StopMacroRecording(true);
  c.Children.Add(macroText);
  c.Children.Add(Text(T("Enviar substitui a função da tecla escolhida na camada principal. Restaure a função padrão no botão abaixo.","Sending replaces the selected key's main-layer function. Restore its default function using the button below."),13,Muted));
  Row(c,Btn(T("Enviar macro","Send macro"),()=>{try{events=Json.ParseMacro(macroText.Text);if(events==null)throw new InvalidDataException();var packets=Protocol.Macro(targets[trigger.SelectedIndex].index,events);Run(()=>SendPackets(packets));}catch(Exception ex){SetStatus(T("Macro inválida: ","Invalid macro: ")+ex.Message);}}),Link(T("Restaurar esta tecla","Restore this key"),()=>{var packet=Protocol.Packet(4,1,(byte)targets[trigger.SelectedIndex].index,0);Run(()=>SendPackets(new[]{packet}));}));
 }
 void StartMacroRecording(){events.Clear();macroHeld.Clear();macroText.Text="[]";macroRecording=true;macroClock.Restart();if(macroCapture!=null){macroCapture.Text=T("GRAVANDO — pressione e solte as teclas nesta área","RECORDING — press and release keys in this area");macroCapture.Focus();}SetStatus(T("Gravando até 60 eventos. As teclas são capturadas somente nesta caixa.","Recording up to 60 events. Keys are captured only in this box."));}
 void StopMacroRecording(bool report){if(!macroRecording)return;macroRecording=false;foreach(Key k in macroHeld.ToArray()){int code=HidUsage(k);if(code>0 && events.Count<60)events.Add(new MacroEvent{Code=code,Release=true,Delay=10});}macroHeld.Clear();if(macroClock.IsRunning)macroClock.Stop();if(macroText!=null)macroText.Text=events.Count==0?"[]":Json.Serialize(events);if(macroCapture!=null)macroCapture.Text=T("Gravação parada · ","Recording stopped · ")+events.Count+T(" eventos"," events");if(report)SetStatus(T("Sequência gravada. Confira os eventos e envie para testar.","Sequence recorded. Review the events and send it to test."));}

 // ---- Profiles
 void Profiles(){
  var c=Card(T("Perfil atual","Current profile"),T("Cores, luz, suspensão e resposta em um arquivo. Importar não envia nada ao teclado.","Colors, lighting, sleep and response in one file. Importing sends nothing to the keyboard."));
  var name=new TextBox{Text=profile.Name,MaxLength=80,Padding=new Thickness(12,10,12,10),MaxWidth=420,HorizontalAlignment=HorizontalAlignment.Left,Width=420};AutomationProperties.SetName(name,T("Nome do perfil","Profile name"));
  name.TextChanged+=(s,e)=>{if(!String.IsNullOrWhiteSpace(name.Text)){profile.Name=name.Text;ScheduleSave();}};
  // An empty name was silently ignored and left the box showing something that was never saved.
  name.LostKeyboardFocus+=(s,e)=>{if(String.IsNullOrWhiteSpace(name.Text))name.Text=profile.Name;};
  var field=Field(T("Nome","Name"),name);field.Margin=new Thickness(0,0,0,16);c.Children.Add(field);
  Row(c,Btn(T("Enviar perfil ao teclado","Send profile to keyboard"),()=>ApplySettings(KeyboardChanges.All),true),Link(T("Exportar","Export"),ExportProfile),Link(T("Importar","Import"),ImportProfile));
 }
 void ExportProfile(){
  var d=new SaveFileDialog{Filter="F75 profile (*.json)|*.json",FileName="F75-profile.json"};
  if(d.ShowDialog()!=true)return;
  try{profile.Validate();File.WriteAllText(d.FileName,Json.Serialize(profile),Encoding.UTF8);SetStatus(T("Perfil exportado.","Profile exported."));}catch(Exception ex){SetStatus(ex.Message);}
 }
 void ImportProfile(){
  var d=new OpenFileDialog{Filter="F75 profile (*.json)|*.json"};
  if(d.ShowDialog()!=true)return;
  try{
   if(new FileInfo(d.FileName).Length>Json.MaxLength)throw new InvalidDataException("File too large");
   var p=Json.ParseProfile(File.ReadAllText(d.FileName));p.Validate();p.KeepInTray=profile.KeepInTray;
   profile=p;language=p.Language;pending=KeyboardChanges.All;requested=KeyboardChanges.None;session.Restore=null;colorUndo.Clear();selected.Clear();Build();
   if(SaveLocal())SetStatus(T("Perfil importado. Envie os ajustes pelo cabo USB.","Profile imported. Send the settings over USB."));
  }catch(Exception ex){SetStatus(T("Não foi possível importar: ","Could not import: ")+ex.Message);}
 }

 // ---- Device and app
 void Device(){
  var c=Card(T("Conexão","Connection"));
  deviceStatusText=Text("",14);deviceStatusText.LineHeight=23;c.Children.Add(deviceStatusText);
  Row(c,Btn(T("Atualizar","Refresh"),RefreshStatus,true));
  var a=Card(T("Ao fechar a janela","When closing the window"));
  var close=new RadioButton{GroupName="closeMode",Content=T("Enviar o que falta e encerrar","Send what is pending and quit"),IsChecked=!profile.KeepInTray,Margin=new Thickness(0,0,0,12)};
  var background=new RadioButton{GroupName="closeMode",Content=T("Ficar ao lado do relógio","Stay next to the clock"),IsChecked=profile.KeepInTray,Margin=new Thickness(0,0,0,12)};
  close.Checked+=(s,e)=>{profile.KeepInTray=false;RemoveTray();SaveLocal();};
  background.Checked+=(s,e)=>{profile.KeepInTray=true;SetupTray();SaveLocal();};
  a.Children.Add(close);a.Children.Add(background);
  a.Children.Add(Text(T("Ao lado do relógio, a janela sai da memória e o Studio não consulta o teclado.","Next to the clock, the window leaves memory and Studio does not query the keyboard."),12.5,Muted));
  var memory=Card(T("Conferir se o teclado guardou","Check that the keyboard kept it"),T("Depois de enviar, feche o Studio, desligue e ligue o teclado e veja se luz e suspensão continuam iguais. O envio pelo cabo, sozinho, não garante isso.","After sending, close Studio, turn the keyboard off and on, and see whether lighting and sleep stay the same. Sending over the cable does not guarantee it by itself."));
  Row(memory,Link(T("Enviar tudo de novo","Send everything again"),()=>ApplySettings(KeyboardChanges.All)));
  var support=Card(T("Diagnóstico","Diagnostics"),T("Um arquivo de texto com a conexão e a resposta do teclado.","A text file with the connection and the keyboard's reply."));
  Row(support,Link(T("Exportar diagnóstico","Export diagnostics"),()=>{
   var d=new SaveFileDialog{Filter="Text (*.txt)|*.txt",FileName="F75-diagnostics.txt"};
   if(d.ShowDialog()==true)Run(async()=>{await ExportDiagnostics(d.FileName);SetStatus(T("Diagnóstico exportado.","Diagnostics exported."));},false);
  }));
  content.Children.Add(Text("F75 Studio "+AppVersion+" · "+T("projeto independente, sem vínculo com a FREE WOLF","independent project, not affiliated with FREE WOLF"),12,Muted));
 }
}
}
