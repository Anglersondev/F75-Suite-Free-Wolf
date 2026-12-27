using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace F75Studio {
public class KeySpec {public string name{get;set;} public int index{get;set;} public int code{get;set;} public int[] rect{get;set;}}
[Flags]
public enum KeyboardChanges {
 None=0, Lighting=1, Response=2, Sleep=4,
 Performance=Response|Sleep, All=Lighting|Performance
}
public enum PowerPlan { Custom, Balanced, Maximum }
// The lighting and sleep chosen before a power plan changed them. Without it, leaving the battery saver always
// came back as per-key colors, even when a firmware effect was running.
public sealed class PowerRestore {
 public int LightMode,Brightness,EffectBrightness,Sleep;
 public static PowerRestore From(Profile p){return new PowerRestore{LightMode=p.LightMode==2?0:p.LightMode,Brightness=p.Brightness,EffectBrightness=p.EffectBrightness,Sleep=p.Sleep};}
 public bool IsValid{get{return (LightMode==0 || LightMode==1) && Brightness>=0 && Brightness<=100 && EffectBrightness>=1 && EffectBrightness<=5 && Sleep>=1 && Sleep<=4;}}
}
// Local state that belongs to this computer and is not part of an exported profile.
public sealed class SessionState {
 public PowerRestore Restore;
 // Last level the keyboard reported, kept for when it is asleep or disconnected.
 public int? Battery; public DateTime BatteryAt;
 void Remember(Profile p){
  if(Restore==null || p.Plan==PowerPlan.Custom){
   int lights=p.LightMode==2 && Restore!=null?Restore.LightMode:p.LightMode;
   Restore=PowerRestore.From(p);
   if(lights!=2)Restore.LightMode=lights;
  }
  else if(p.LightMode!=2)Restore.LightMode=p.LightMode;
 }
 public KeyboardChanges Apply(Profile p,PowerPlan plan){
  if(plan==PowerPlan.Maximum){Remember(p);return p.BatterySaver();}
  if(plan==PowerPlan.Balanced){
   Remember(p);LightsOn(p);
   p.Sleep=1;p.Brightness=Math.Min(p.Brightness,Profile.BalancedBrightness);p.EffectBrightness=Math.Min(p.EffectBrightness,Profile.BalancedEffectBrightness);
   return KeyboardChanges.Lighting|KeyboardChanges.Sleep;
  }
  // Already on the user's own settings: send them again, never an older snapshot.
  if(p.Plan==PowerPlan.Custom)return KeyboardChanges.Lighting|KeyboardChanges.Sleep;
  if(Restore==null)LightsOn(p);
  else{p.LightMode=Restore.LightMode;p.Brightness=Restore.Brightness;p.EffectBrightness=Restore.EffectBrightness;p.Sleep=Restore.Sleep;Restore=null;}
  return KeyboardChanges.Lighting|KeyboardChanges.Sleep;
 }
 public KeyboardChanges LightsOff(Profile p){Remember(p);p.LightMode=2;return KeyboardChanges.Lighting;}
 public KeyboardChanges LightsOn(Profile p){if(p.LightMode==2)p.LightMode=Restore==null?0:Restore.LightMode;return KeyboardChanges.Lighting;}
}
public class Profile {
 public int Version{get;set;} public string Name{get;set;} public string Language{get;set;} public int[] Colors{get;set;}
 public int Brightness{get;set;} public int Response{get;set;} public int Sleep{get;set;}
 // true: × and — keep the app in the background (tray, UI released). false: closing sends pending changes and exits.
 public bool KeepInTray{get;set;}
 // Selected keyboard lighting: 0 per-key colors, 1 firmware effect, 2 key RGB off.
 public int LightMode{get;set;}
 public int EffectMode{get;set;} public int EffectBrightness{get;set;} public int EffectSpeed{get;set;} public int EffectDirection{get;set;} public int EffectPalette{get;set;}
 public List<byte[]> PacketsFor(KeyboardChanges changes){
  var packets=new List<byte[]>();
  if((changes & KeyboardChanges.Lighting)!=0){
   if(LightMode==1)packets.Add(Protocol.Effect(EffectMode,EffectBrightness,EffectSpeed,EffectDirection,EffectPalette));
   else packets.AddRange(Protocol.Custom(Colors,LightMode==2?0:Brightness));
  }
  if((changes & KeyboardChanges.Response)!=0)packets.Add(Protocol.ResponseTime(Response));
  if((changes & KeyboardChanges.Sleep)!=0)packets.Add(Protocol.Sleep(Sleep));
  return packets;
 }
 // Firmware sleep tiers: 1=2 min, 2=15 min, 3=30 min, 4=disabled.
 // Keep RGB colors and brightness so leaving battery saver can restore them.
 public KeyboardChanges BatterySaver(){Sleep=1;LightMode=2;return KeyboardChanges.Lighting|KeyboardChanges.Sleep;}
 // Lower, not zero: the keys stay readable while the LEDs draw less.
 public const int BalancedBrightness=35,BalancedEffectBrightness=2;
 public bool KeysLit{get{return LightMode==1 || (LightMode==0 && Brightness>0 && Colors.Any(c=>c!=0));}}
 public PowerPlan Plan{get{
  if(Sleep!=1)return PowerPlan.Custom;
  if(!KeysLit)return PowerPlan.Maximum;
  return (LightMode==1?EffectBrightness<=BalancedEffectBrightness:Brightness<=BalancedBrightness)?PowerPlan.Balanced:PowerPlan.Custom;
 }}
 public KeyboardChanges LowLatency(){Response=1;return KeyboardChanges.Response;}
 public Profile(){Version=1;Name="Meu F75";Language="pt-BR";Colors=new int[108];Brightness=80;Response=1;Sleep=1;EffectMode=7;EffectBrightness=5;EffectSpeed=4;}
 public void Validate(){if(!((EffectMode>=1 && EffectMode<=20) || EffectMode==22 || EffectMode==23) || EffectBrightness<1 || EffectBrightness>5 || EffectSpeed<1 || EffectSpeed>5 || EffectDirection<0 || EffectDirection>3 || EffectPalette<0 || EffectPalette>8)throw new InvalidDataException("Efeito inválido / Invalid effect");if(Version!=1 || Colors==null || Colors.Length!=108 || Colors.Any(c=>c<0 || c>0xffffff) || Brightness<0 || Brightness>100 || Response<1 || Response>3 || Sleep<1 || Sleep>4 || (Language!="pt-BR" && Language!="en") || String.IsNullOrWhiteSpace(Name) || Name.Length>80 || LightMode<0 || LightMode>2)throw new InvalidDataException("Perfil inválido / Invalid profile");}
}
}
