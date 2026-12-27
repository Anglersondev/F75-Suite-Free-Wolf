using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using System.Windows.Shell;
using Microsoft.Win32;

[assembly: AssemblyTitle("F75 Studio")]
[assembly: AssemblyProduct("F75 Studio")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.3.0")]
[assembly: AssemblyInformationalVersion("1.0")]

namespace F75Studio {
public partial class Studio : Window {
 const string AppVersion="1.0",Bg="#0C0E12",Side="#101318",Panel="#161A21",Raised="#1F252E",Line="#29303B",Ink="#F1F4F9",Muted="#9BA6B5",Accent="#79B7FF",Good="#6FDDA8",Warn="#FFBD7A";
 Profile profile=new Profile(); List<KeySpec> keys; string page="overview",language="pt-BR";
 Grid root; StackPanel nav; StackPanel content; TextBlock status,selection,brushLabel,applyLabel; Canvas keyboard; Dictionary<int,Button> keyButtons=new Dictionary<int,Button>(); Button applyButton;
 HashSet<int> selected=new HashSet<int>(); Dictionary<int,Button> swatchButtons=new Dictionary<int,Button>(); TextBox hex; Slider brightness; 
 DeviceStatusSnapshot deviceSnapshot;
 TextBlock connectionText,batteryText,deviceStatusText;
 readonly SemaphoreSlim deviceGate=new SemaphoreSlim(1,1);
 System.Windows.Threading.DispatcherTimer saveTimer,deviceChangeTimer;
 KeyboardChanges pending,requested;
 SessionState session=new SessionState();
 string deviceSignature;
 Button retryButton;
 bool refreshing,busy,suppressSave,closeRequested,canClose,exitRequested,awaitingUsb;
 int connectionRevision;
 string lastStatus="",lastSavedSession,macroDraft="[]"; List<MacroEvent> events=new List<MacroEvent>(); ComboBox trigger; TextBox macroText,macroCapture; bool macroRecording=false; Stopwatch macroClock=new Stopwatch(); HashSet<Key> macroHeld=new HashSet<Key>(); Stack<int[]> colorUndo=new Stack<int[]>(); int activeColor=0x70AFFF; TrayIcon tray;
 // Portable build: a portable.txt next to the exe keeps the profile in a Dados folder beside it instead of %LOCALAPPDATA%.
 static string DataDir=File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"portable.txt"))?Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Dados"):Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"F75Studio");
 static string StatePath=Path.Combine(DataDir,"session.json");
 [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr window,int attribute,ref int value,int size);
 public static string ReadResource(string name){using(var r=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(name)))return r.ReadToEnd();}
 string T(string pt,string en){return language=="en"?en:pt;}
 // Frozen and shared: the UI used to allocate a new brush on every call (hundreds per page build and per repaint).
 static readonly Dictionary<string,SolidColorBrush> brushes=new Dictionary<string,SolidColorBrush>();
 static readonly Dictionary<int,SolidColorBrush> rgbBrushes=new Dictionary<int,SolidColorBrush>();
 static SolidColorBrush B(string hex){SolidColorBrush b;if(!brushes.TryGetValue(hex,out b)){b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));b.Freeze();brushes[hex]=b;}return b;}
 static SolidColorBrush Rgb(byte r,byte g,byte bl){int key=(r<<16)|(g<<8)|bl;SolidColorBrush b;if(!rgbBrushes.TryGetValue(key,out b)){if(rgbBrushes.Count>512)rgbBrushes.Clear();b=new SolidColorBrush(Color.FromRgb(r,g,bl));b.Freeze();rgbBrushes[key]=b;}return b;}
 public Studio(){
  Title="F75 Studio";
  // On small or scaled screens 880 units do not fit, and the title bar used to open above the top edge.
  var area=SystemParameters.WorkArea;MinWidth=Math.Min(900,area.Width);MinHeight=Math.Min(660,area.Height);Width=Math.Max(MinWidth,Math.Min(1260,area.Width-24));Height=Math.Max(MinHeight,Math.Min(880,area.Height-24));
  WindowStartupLocation=WindowStartupLocation.CenterScreen;WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.CanResize;Background=B(Bg);Foreground=B(Ink);FontFamily=new FontFamily("Segoe UI");FontSize=14;UseLayoutRounding=true;
  Resources=(ResourceDictionary)XamlReader.Parse(ReadResource("Theme.xaml"));
  WindowChrome.SetWindowChrome(this,new WindowChrome{CaptionHeight=44,ResizeBorderThickness=new Thickness(6),CornerRadius=new CornerRadius(12),GlassFrameThickness=new Thickness(0),UseAeroCaptionButtons=false});
  Icon=BitmapFrame.Create(Assembly.GetExecutingAssembly().GetManifestResourceStream("f75.ico"));
  SourceInitialized+=(s,e)=>{try{int rounded=2;DwmSetWindowAttribute(new WindowInteropHelper(this).Handle,33,ref rounded,4);}catch{}var src=HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);if(src!=null)src.AddHook(DeviceHook);if(profile.KeepInTray && !suppressSave)SetupTray();};
  keys=Layout.Keys();
  foreach(var k in keys)profile.Colors[k.index]=0x70AFFF;
  // First start follows Windows; a saved profile keeps the language chosen in the app.
  language=CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="pt"?"pt-BR":"en";profile.Language=language;
  LoadLocal();
  deviceChangeTimer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(500)};
  deviceChangeTimer.Tick+=async(s,e)=>{deviceChangeTimer.Stop();if(UiVisible && await KeyboardChanged())await Refresh();};
  Build();
  Loaded+=async(s,e)=>{if(!suppressSave)await Refresh();};
  Closing+=OnClosing;
  StateChanged+=async(s,e)=>{
   UpdateMaximizeGlyph();
   if(suppressSave)return;
   if(WindowState==WindowState.Minimized){
    if(tray!=null && tray.IsAvailable)HideToTray();
    else{SaveLocal();ReleaseUi();}
   }else if(root==null){
    Build();
    if(UiVisible)await Refresh();
   }
  };
 }
 void LoadLocal(){
  foreach(string path in new[]{StatePath,StatePath+".bak"}){
   if(!File.Exists(path))continue;
   try{
    KeyboardChanges loadedPending;SessionState loadedState;
    var loaded=Json.ParseSession(File.ReadAllText(path),out loadedPending,out loadedState);
    loaded.Validate();
    profile=loaded;
    language=loaded.Language;
    pending=loadedPending;
    session=loadedState;
    if(path==StatePath)lastSavedSession=Json.SerializeSession(profile,pending,session);
    else lastStatus=T("Cópia de segurança do perfil carregada.","Loaded the backup profile.");
    return;
   }catch(Exception ex){
    lastStatus=T("Não foi possível ler o perfil local. ","Could not read the local profile. ")+ex.Message;
   }
  }
 }
 bool UiVisible{get{return IsVisible && WindowState!=WindowState.Minimized;}}
 IntPtr DeviceHook(IntPtr hwnd,int msg,IntPtr w,IntPtr l,ref bool handled){
  // WM_DEVICECHANGE (DBT_DEVNODES_CHANGED, arrival, removal) is broadcast to top-level windows; bursts are debounced.
  if(msg==0x219){
   int code=(int)(long)w;
   if(!suppressSave && (code==7 || code==0x8000 || code==0x8004)){
    KeyboardDevice.ForgetCachedPath();
    connectionRevision++;
    if(UiVisible){deviceChangeTimer.Stop();deviceChangeTimer.Start();}
   }
  }
  else if(msg==0x24)WorkArea.Maximize(hwnd,l);
  else if(msg==RunningInstance.ShowMessage && msg!=0 && !suppressSave && !closeRequested && !canClose){RestoreWindow();handled=true;}
  return IntPtr.Zero;
 }
 // Windows announces every USB device. Only a change in the keyboard or its receiver is worth a new query; asking over
 // 2.4 GHz for a flash drive would just make the keyboard's radio work.
 async Task<bool> KeyboardChanged(){
  int revision=connectionRevision;
  if(deviceSnapshot==null || deviceSignature==null || (deviceSnapshot.Transport=="USB" && !deviceSnapshot.Responding))return true;
  string found;
  try{found=await Task.Run(()=>KeyboardDevice.ConnectedSignature());}catch(System.ComponentModel.Win32Exception){return true;}
  if(found!=deviceSignature)return true;
  if(revision==connectionRevision)statusRevision=revision;
  return false;
 }
 // Drop controls before rebuilding a page or releasing the window.
 void ReleaseControls(){
  if(macroRecording)StopMacroRecording(false);
  root=null;nav=null;content=null;keyboard=null;status=null;selection=null;brushLabel=null;applyLabel=null;applyButton=null;retryButton=null;hex=null;brightness=null;
  connectionText=null;batteryText=null;deviceStatusText=null;macroText=null;macroCapture=null;trigger=null;pageScroll=null;maximizeButton=null;batteryHost=null;
  keyButtons.Clear();swatchButtons.Clear();pendingText=null;
 }
 void ReleaseUi(){
  deviceChangeTimer.Stop();
  if(root==null)return;
  ReleaseControls();
  Content=null;
  rgbBrushes.Clear();
  Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle,new Action(()=>{if(root==null)Memory.Trim();}));
 }
 void SetupTray(){
  if(tray!=null)return;
  var handle=new WindowInteropHelper(this).Handle;
  if(handle==IntPtr.Zero)return;
  tray=new TrayIcon(handle,"F75 Studio");
  tray.DoubleClick+=RestoreWindow;
  tray.MenuItems=()=>new List<KeyValuePair<string,Action>>{
   new KeyValuePair<string,Action>(T("Abrir F75 Studio","Open F75 Studio"),RestoreWindow),
   new KeyValuePair<string,Action>(null,null),
   new KeyValuePair<string,Action>(T("Economia máxima de bateria","Maximum battery saving"),()=>ApplyPlan(PowerPlan.Maximum)),
   new KeyValuePair<string,Action>(T("Voltar ao meu ajuste","Back to my settings"),()=>ApplyPlan(PowerPlan.Custom)),
   new KeyValuePair<string,Action>(null,null),
   new KeyValuePair<string,Action>(T("Desligar luz das teclas","Turn key lights off"),()=>ToggleRgb(true)),
   new KeyValuePair<string,Action>(T("Ligar luz das teclas","Turn key lights on"),()=>ToggleRgb(false)),
   new KeyValuePair<string,Action>(null,null),
   new KeyValuePair<string,Action>(T("Sair do F75 Studio","Quit F75 Studio"),()=>{exitRequested=true;Close();})};
 }
 void RemoveTray(){if(tray!=null){tray.Dispose();tray=null;}}
 void HideToTray(){
  SaveLocal();
  Hide();
  ReleaseUi();
 }
 void MinimizeWindow(){
  if(tray!=null && tray.IsAvailable)HideToTray();
  else WindowState=WindowState.Minimized;
 }
 void RestoreWindow(){
  bool needsRefresh=UiVisible;
  if(!IsVisible)Show();
  if(WindowState==WindowState.Minimized)WindowState=WindowState.Normal;
  if(root==null){Build();needsRefresh=true;}
  Activate();
  if(needsRefresh){var ignored=Refresh();}
 }
 async void OnClosing(object sender,System.ComponentModel.CancelEventArgs e){
  if(canClose || suppressSave){deviceChangeTimer.Stop();if(!suppressSave)SaveLocal();RemoveTray();return;}
  if(busy || closeRequested){
   e.Cancel=true;
   exitRequested=false;
   SetStatus(T("Aguarde a operação USB terminar.","Wait for the USB operation to finish."));
   return;
  }
  if(profile.KeepInTray && tray!=null && tray.IsAvailable && !exitRequested){
   e.Cancel=true;
   HideToTray();
   return;
  }
  e.Cancel=true;
  closeRequested=true;
  exitRequested=false;
  bool saved=SaveLocal();
  if(saved && pending!=KeyboardChanges.None){
   await Execute(()=>SendPending(pending),false);
   saved=SaveLocal();
  }
  if(!saved || pending!=KeyboardChanges.None){
   string prompt=saved
    ? T("As alterações ficaram pendentes neste computador. Sair agora?","Changes are pending on this PC. Quit now?")
    : T("O perfil local não pôde ser salvo. Sair mesmo assim?","The local profile could not be saved. Quit anyway?");
   if(MessageBox.Show(lastStatus+"\n\n"+prompt,"F75 Studio",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes){
    closeRequested=false;
    RestoreWindow();
    return;
   }
  }
  // A close with no USB operation can finish before WPF returns from the Closing event.
  var closing=Dispatcher.BeginInvoke(new Action(()=>{canClose=true;Close();}));
 }
 TextBlock Text(string text,double size=14,string color=null){return new TextBlock {Text=text,FontSize=size,Foreground=B(color??Ink),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,10)};}
 void UpdateApply(){
  if(pendingText!=null){
   pendingText.Visibility=pending==KeyboardChanges.None?Visibility.Collapsed:Visibility.Visible;
   pendingText.Text=T("Há ajustes que ainda não chegaram ao teclado","Some settings have not reached the keyboard yet");
  }
  if(retryButton!=null){
   retryButton.Visibility=pending==KeyboardChanges.None?Visibility.Collapsed:Visibility.Visible;
   retryButton.IsEnabled=!busy;
  }
  if(applyLabel==null)return;
  applyLabel.Text=(pending & KeyboardChanges.Lighting)!=0
   ? T("Iluminação pendente no teclado.","Lighting pending on the keyboard.")
   : profile.LightMode==2?T("RGB das teclas desligado.","Key RGB off.")
   : profile.LightMode==1?T("Modo de efeito selecionado.","Effect mode selected."):T("Prévia local · envie suas cores ao teclado.","Local preview · send your colors to the keyboard.");
 }
 void UpdateBrush(){if(brushLabel!=null)brushLabel.Text=T("Pincel ativo: ","Active brush: ")+"#"+activeColor.ToString("X6");foreach(var pair in swatchButtons){bool active=pair.Key==activeColor;pair.Value.BorderBrush=B(active?"#FFFFFF":"#405064");pair.Value.BorderThickness=new Thickness(active?4:2);}}
 void ChooseColor(int color){activeColor=color;if(hex!=null)hex.Text="#"+color.ToString("X6");UpdateBrush();}
 bool TryColor(out int color){color=0;if(hex==null)return false;string s=hex.Text.Trim().TrimStart('#');if(s.Length==6 && Int32.TryParse(s,NumberStyles.HexNumber,CultureInfo.InvariantCulture,out color)){activeColor=color;UpdateBrush();return true;}SetStatus(T("Cor inválida. Use #RRGGBB.","Invalid color. Use #RRGGBB."));return false;}
 void RememberColors(){colorUndo.Push((int[])profile.Colors.Clone());if(colorUndo.Count>30){var recent=colorUndo.ToArray().Take(30).Reverse().ToArray();colorUndo=new Stack<int[]>(recent);}}
 void UndoColors(){if(colorUndo.Count==0){SetStatus(T("Nada para desfazer.","Nothing to undo."));return;}profile.Colors=colorUndo.Pop();Changed();}
 void Changed(){
  profile.LightMode=0;
  pending|=KeyboardChanges.Lighting;
  Repaint();
  ScheduleSave();
 }
 void Paint(bool all){int color;if(!TryColor(out color))return;if(!all && selected.Count==0){SetStatus(T("Marque teclas com Ctrl + clique.","Select keys with Ctrl + click."));return;}RememberColors();foreach(int i in all?keys.Select(k=>k.index):selected)profile.Colors[i]=color;selected.Clear();Changed();}
 void Preset(int p){RememberColors();foreach(var k in keys){double t=Math.Max(0,Math.Min(1,k.rect[0]/580.0));int a=p==1?0xff785c:p==2?0x64efcf:0x89f0ce,b=p==1?0x985cf9:p==2?0x8f70ff:0x89f0ce;int r=(int)(((a>>16)&255)*(1-t)+((b>>16)&255)*t),g=(int)(((a>>8)&255)*(1-t)+((b>>8)&255)*t),bl=(int)((a&255)*(1-t)+(b&255)*t);profile.Colors[k.index]=p==3?(new[]{"W","A","S","D"}.Contains(k.name)?0x89f0ce:0x232b38):(r<<16)|(g<<8)|bl;}Changed();}
 void ApplyColors(){
  profile.LightMode=0;
  ApplySettings(KeyboardChanges.Lighting);
 }
 static int HidUsage(Key key){int vk=KeyInterop.VirtualKeyFromKey(key);if(vk>=0x41&&vk<=0x5a)return 4+vk-0x41;if(vk>=0x31&&vk<=0x39)return 30+vk-0x31;if(vk==0x30)return 39;switch(key){case Key.Return:return 40;case Key.Escape:return 41;case Key.Back:return 42;case Key.Tab:return 43;case Key.Space:return 44;case Key.OemMinus:return 45;case Key.OemPlus:return 46;case Key.OemOpenBrackets:return 47;case Key.OemCloseBrackets:return 48;case Key.Oem5:return 49;case Key.Oem1:return 51;case Key.OemQuotes:return 52;case Key.Oem3:return 53;case Key.OemComma:return 54;case Key.OemPeriod:return 55;case Key.OemQuestion:return 56;case Key.CapsLock:return 57;case Key.F1:return 58;case Key.F2:return 59;case Key.F3:return 60;case Key.F4:return 61;case Key.F5:return 62;case Key.F6:return 63;case Key.F7:return 64;case Key.F8:return 65;case Key.F9:return 66;case Key.F10:return 67;case Key.F11:return 68;case Key.F12:return 69;case Key.PrintScreen:return 70;case Key.Scroll:return 71;case Key.Pause:return 72;case Key.Insert:return 73;case Key.Home:return 74;case Key.PageUp:return 75;case Key.Delete:return 76;case Key.End:return 77;case Key.PageDown:return 78;case Key.Right:return 79;case Key.Left:return 80;case Key.Down:return 81;case Key.Up:return 82;case Key.NumLock:return 83;case Key.Divide:return 84;case Key.Multiply:return 85;case Key.Subtract:return 86;case Key.Add:return 87;case Key.NumPad1:return 89;case Key.NumPad2:return 90;case Key.NumPad3:return 91;case Key.NumPad4:return 92;case Key.NumPad5:return 93;case Key.NumPad6:return 94;case Key.NumPad7:return 95;case Key.NumPad8:return 96;case Key.NumPad9:return 97;case Key.NumPad0:return 98;case Key.Decimal:return 99;case Key.Oem102:return 100;case Key.Apps:return 101;case Key.AbntC1:return 135;case Key.LeftCtrl:return 224;case Key.LeftShift:return 225;case Key.LeftAlt:return 226;case Key.LWin:return 227;case Key.RightCtrl:return 228;case Key.RightShift:return 229;case Key.RightAlt:return 230;case Key.RWin:return 231;default:return 0;}}
 void SetStatus(string s){lastStatus=s;if(status!=null)status.Text=s;}
 // Slider drags and key clicks used to rewrite session.json (+ .bak) on every step; coalesce them.
 void ScheduleSave(){if(suppressSave)return;if(saveTimer==null){saveTimer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(800)};saveTimer.Tick+=(s,e)=>SaveLocal();}saveTimer.Stop();saveTimer.Start();}
 bool SaveLocal(){
  if(saveTimer!=null)saveTimer.Stop();
  if(suppressSave)return true;
  string tmp=StatePath+".tmp";
  try{
   profile.Language=language;
   profile.Validate();
   string data=Json.SerializeSession(profile,pending,session);
   if(data==lastSavedSession)return true;
   Directory.CreateDirectory(DataDir);
   File.WriteAllText(tmp,data,Encoding.UTF8);
   if(File.Exists(StatePath))File.Replace(tmp,StatePath,StatePath+".bak");
   else File.Move(tmp,StatePath);
   lastSavedSession=data;
   return true;
  }catch(Exception ex){
   try{if(File.Exists(tmp))File.Delete(tmp);}catch{}
   SetStatus(T("Não foi possível salvar o perfil local. ","Could not save the local profile. ")+ex.Message);
   return false;
  }
 }
 void ReportError(Exception ex){SetStatus(T("Não foi possível concluir: ","Could not complete: ")+ex.Message);try{Directory.CreateDirectory(DataDir);string log=Path.Combine(DataDir,"errors.log");if(File.Exists(log) && new FileInfo(log).Length>524288)File.WriteAllText(log,"");File.AppendAllText(log,DateTime.UtcNow.ToString("O")+" "+ex+Environment.NewLine);}catch{}}
 void ApplySettings(KeyboardChanges changes){
  if(busy || closeRequested || changes==KeyboardChanges.None)return;
  pending|=changes;requested|=changes;
  SaveLocal();
  Run(()=>SendPending(changes),false);
 }
 async Task SendPending(KeyboardChanges changes){
  await SendPackets(profile.PacketsFor(changes));
  awaitingUsb=false;
  pending&=~changes;requested&=~changes;
  if(SaveLocal())SetStatus(T("Ajustes enviados ao teclado por USB.","Settings sent to the keyboard over USB."));
 }
 async Task SendPackets(IEnumerable<byte[]> packets){
  await deviceGate.WaitAsync();
  try{
   await Task.Run(()=>{
    using(var keyboard=KeyboardDevice.Open()){
     keyboard.Status();
     foreach(var packet in packets)keyboard.Send(packet);
    }
   });
  }finally{deviceGate.Release();}
 }
 int statusRevision=-1;
 async Task Query(){
  await deviceGate.WaitAsync();
  try{
   int revision=connectionRevision;
   deviceSnapshot=await Task.Run(()=>{deviceSignature=KeyboardDevice.ConnectedSignature();return KeyboardDevice.ReadStatusSnapshot();});
   statusRevision=revision;
   if(BatteryNow){session.Battery=deviceSnapshot.BatteryPercent;session.BatteryAt=deviceSnapshot.CheckedAt.ToUniversalTime();ScheduleSave();}
   UpdateDeviceLabels();
   if(lastStatus=="" && status!=null)status.Text=ConnectionGuidance();
  }finally{deviceGate.Release();}
 }
 async Task ExportDiagnostics(string filename){await Query();var d=deviceSnapshot;File.WriteAllText(filename,"F75 Studio "+AppVersion+"\r\nHID: 1A2C:A073 FF02:0002 (USB)\r\nUTC: "+DateTime.UtcNow.ToString("O")+"\r\nTransport: "+d.Transport+"\r\nResponding: "+d.Responding+"\r\nReported battery: "+(d.BatteryPercent.HasValue?d.BatteryPercent.Value+"%":"unavailable")+"\r\nDetail: "+d.Detail+"\r\nRaw: "+(d.Raw==null?"unavailable":BitConverter.ToString(d.Raw))+"\r\n",Encoding.UTF8);}
 string ConnectionGuidance(){
  if(deviceSnapshot==null)return T("Consultando conexão…","Checking connection…");
  if(deviceSnapshot.Transport=="USB"){
   return deviceSnapshot.Responding
    ? T("USB pronto para enviar ajustes.","USB ready to send settings.")
    : T("USB sem resposta. Feche o software original e reconecte o cabo.","USB did not respond. Close the vendor software and reconnect the cable.");
  }
  return T("Conecte o F75 por um cabo USB de dados para enviar ajustes.","Connect the F75 with a USB data cable to send settings.");
 }
 async Task Refresh(){
  if(busy || refreshing || closeRequested || !UiVisible)return;
  refreshing=true;
  try{await Query();}
  catch(Exception ex){statusRevision=connectionRevision;deviceSnapshot=null;UpdateDeviceLabels();ReportError(ex);}
  finally{refreshing=false;ScheduleStatusRefresh();}
  SendRequested();
 }
 // A setting the user already asked to apply goes out as soon as the cable is ready, without a second click.
 // Anything only previewed or imported still waits for an explicit send.
 void SendRequested(){
  if(!awaitingUsb || busy || closeRequested || deviceSnapshot==null || deviceSnapshot.Transport!="USB" || !deviceSnapshot.Responding)return;
  awaitingUsb=false;
  var changes=requested & pending;
  if(changes!=KeyboardChanges.None)ApplySettings(changes);
  else SetStatus(ConnectionGuidance());
 }
 void ScheduleStatusRefresh(){
  if(!suppressSave && UiVisible && !closeRequested && statusRevision!=connectionRevision && !deviceChangeTimer.IsEnabled)deviceChangeTimer.Start();
 }
 void Run(Func<Task> action,bool sent=true){
  if(!busy && !closeRequested){var ignored=Execute(action,sent);}
 }
 async Task Execute(Func<Task> action,bool sent){
  busy=true;
  if(content!=null)content.IsEnabled=false;
  if(nav!=null)((UIElement)nav.Parent).IsEnabled=false;
  if(applyButton!=null)applyButton.IsEnabled=false;
  UpdateApply();
  SetStatus(T("Comunicando com o F75…","Communicating with F75…"));
  try{
   await action();
   if(sent)SetStatus(T("Comando enviado ao teclado por USB.","Command sent to the keyboard over USB."));
  }catch(KeyboardUnavailableException ex){
   awaitingUsb=true;
   SetStatus(ex.Detected
    ? T("Feche o software original do teclado e reconecte o cabo.","Close the vendor software and reconnect the cable.")
    : requested!=KeyboardChanges.None?T("Ajuste guardado. Conecte o cabo USB com o Studio aberto e ele envia sozinho.","Setting saved. Connect the USB cable with Studio open and it is sent automatically.")
    : T("Conecte o F75 por um cabo USB de dados.","Connect the F75 with a USB data cable."));
  }catch(KeyboardNoResponseException){
   awaitingUsb=true;
   SetStatus(T("O F75 não respondeu pelo USB. Feche o software original e reconecte o cabo.","The F75 did not respond over USB. Close the vendor software and reconnect the cable."));
  }catch(Exception ex){ReportError(ex);}
  finally{
   busy=false;
   if(content!=null)content.IsEnabled=true;
   if(nav!=null)((UIElement)nav.Parent).IsEnabled=true;
   if(applyButton!=null)applyButton.IsEnabled=true;
   UpdateApply();
   ScheduleStatusRefresh();
   if((page=="overview" || page=="performance") && root!=null)Build();
   if(!UiVisible && tray!=null && !closeRequested && !suppressSave)tray.Notify("F75 Studio",lastStatus);
  }
 }
 // Laid out at a fixed size, so captures do not depend on the screen of the computer that makes them.
 public void Capture(string file,int width=1260,int height=880){
  // A canvas never squeezes or clips its child, and the page keeps the window styles.
  var sheet=new Canvas();Content=null;root.Width=width;root.Height=height;sheet.Children.Add(root);Content=sheet;
  // Pages rearrange themselves after they learn their width.
  for(int i=0;i<3;i++)UpdateLayout();
  var bmp=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);bmp.Render(root);var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));using(var f=File.Create(file))enc.Save(f);}
 [STAThread] public static int Main(string[] args){
  try {
   if(args.Contains("--self-test")){SelfTest.Run();return 0;}
   if(args.Contains("--diagnose")){using(var h=KeyboardDevice.Open()){Console.WriteLine("USB 1A2C:A073 FF02:0002 "+h.InputLength+"/"+h.OutputLength);Console.WriteLine(BitConverter.ToString(h.Status()));}return 0;}
   if(args.Length==2 && args[0]=="--sleep-minutes"){
    int minutes;if(!Int32.TryParse(args[1],out minutes) || (minutes!=2 && minutes!=15 && minutes!=30))throw new ArgumentException("Supported sleep timeouts: 2, 15 or 30 minutes.");
    int tier=minutes==2?1:minutes==15?2:3;
    bool acquired;using(var guard=new Mutex(true,"Local\\F75Studio.Native",out acquired)){
     if(!acquired)throw new InvalidOperationException("Close F75 Studio before applying a sleep timeout from the command line.");
     Profile local=null;KeyboardChanges queued=KeyboardChanges.None;SessionState state=null;
     if(File.Exists(StatePath)){local=Json.ParseSession(File.ReadAllText(StatePath),out queued,out state);local.Validate();}
     using(var h=KeyboardDevice.Open()){h.Status();h.Send(Protocol.Sleep(tier));Console.WriteLine("Sleep command sent over USB: "+minutes+" minutes. Verify idle sleep and retention on the keyboard.");}
     if(local!=null){local.Sleep=tier;string tmp=StatePath+".tmp";File.WriteAllText(tmp,Json.SerializeSession(local,queued & ~KeyboardChanges.Sleep,state),Encoding.UTF8);File.Replace(tmp,StatePath,StatePath+".bak");}
    }
    return 0;
   }
   if(args.Contains("--low-latency")){using(var h=KeyboardDevice.Open()){h.Status();h.Send(Protocol.ResponseTime(1));Console.WriteLine("Response tier 1 packet sent; physical latency not measured.");}return 0;}
   bool created;using(var mutex=new Mutex(true,(args.Contains("--capture") || args.Contains("--measure") || args.Contains("--preview")?"Local\\F75Studio.Preview":"Local\\F75Studio.Native"),out created)){
    if(!created){if(!RunningInstance.Show())MessageBox.Show("F75 Studio já está aberto / already open.");return 0;}
    // Software rendering avoids creating a Direct3D device for this static UI; --gpu restores hardware rendering for A/B tests.
    if(!args.Contains("--gpu"))RenderOptions.ProcessRenderMode=RenderMode.SoftwareOnly;
    var app=new Application();var window=new Studio();if(args.Contains("--preview"))window.suppressSave=true;
    if(args.Contains("--capture") || args.Contains("--measure")){window.ShowActivated=false;window.ShowInTaskbar=false;window.WindowStartupLocation=WindowStartupLocation.Manual;window.Left=-20000;window.Top=-20000;}
    // Logoff/shutdown must never be held by background mode or by a keyboard write.
    app.SessionEnding+=(s,e)=>{window.canClose=true;};
    if(args.Length==2 && args[0]=="--capture"){
     window.suppressSave=true;
     window.profile=new Profile();foreach(var k in window.keys)window.profile.Colors[k.index]=0x70AFFF;
     window.pending=KeyboardChanges.None;window.session=new SessionState{Battery=64,BatteryAt=new DateTime(2026,1,2,15,30,0,DateTimeKind.Utc)};window.language="pt-BR";window.lastStatus="";
     bool capturing=false;
     window.ContentRendered+=async(s,e)=>{
      if(capturing)return;capturing=true;
      try{
       while(window.busy)await Task.Delay(50);
       Directory.CreateDirectory(args[1]);
       foreach(string lang in new[]{"pt-BR","en"})foreach(string pg in new[]{"overview","light","effects","performance","macros","profiles","device"}){
        window.language=lang;window.page=pg;window.Build();window.UpdateLayout();
        await Task.Delay(30);window.Capture(Path.Combine(args[1],pg+"-"+lang+".png"));
       }
       foreach(string pg in new[]{"effects","light","effects","device","effects"}){window.page=pg;window.Build();window.UpdateLayout();}
       foreach(string pg in new[]{"overview","light","performance"}){window.page=pg;window.Build();await Task.Delay(30);window.Capture(Path.Combine(args[1],"compact-"+pg+".png"),900,660);}
       window.language="pt-BR";window.session.Apply(window.profile,PowerPlan.Maximum);
       foreach(string pg in new[]{"overview","performance"}){window.page=pg;window.Build();await Task.Delay(30);window.Capture(Path.Combine(args[1],"saver-"+pg+".png"));}
       Console.WriteLine("UI rendered: 7 pages x 2 languages + 3 compact + 2 battery saver. Working set MiB: "+(Process.GetCurrentProcess().WorkingSet64/1048576));
      }catch(Exception ex){Console.Error.WriteLine(ex);Environment.ExitCode=1;}finally{window.Close();}
     };
    }
    if(args.Contains("--measure")){
     window.suppressSave=true;bool measuring=false;
     window.ContentRendered+=async(s,e)=>{if(measuring)return;measuring=true;while(window.busy)await Task.Delay(50);await Task.Delay(3000);var proc=Process.GetCurrentProcess();TimeSpan before=proc.TotalProcessorTime;await Task.Delay(5000);proc.Refresh();Console.WriteLine("Idle 5 seconds after 3-second warm-up: CPU ms="+(proc.TotalProcessorTime-before).TotalMilliseconds+"; working set MiB="+(proc.WorkingSet64/1048576)+"; private MiB="+(proc.PrivateMemorySize64/1048576));
      window.Hide();window.ReleaseUi();await Task.Delay(5000);proc.Refresh();before=proc.TotalProcessorTime;await Task.Delay(10000);proc.Refresh();Console.WriteLine("Hidden (UI released), idle 10 seconds: CPU ms="+(proc.TotalProcessorTime-before).TotalMilliseconds+"; working set MiB="+(proc.WorkingSet64/1048576)+"; private MiB="+(proc.PrivateMemorySize64/1048576));window.Close();};
    }
    app.Run(window);
   }return Environment.ExitCode;
  }catch(Exception ex){if(args.Length>0)Console.Error.WriteLine(ex);else MessageBox.Show(ex.Message,"F75 Studio");return 1;}
 }
}
}
