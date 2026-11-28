using System;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace NEXA {
public sealed class HotkeyPlan {public ushort[] Modifiers;public ushort Key;}
public static class Hotkeys {
 [StructLayout(LayoutKind.Sequential)]public struct Keyboard {public ushort Key,Scan;public uint Flags,Time;public UIntPtr Extra;}
 [StructLayout(LayoutKind.Explicit)]public struct Payload {[FieldOffset(0)]public Keyboard Keyboard;[FieldOffset(0)]public N.MI Mouse;}
 [StructLayout(LayoutKind.Sequential)]public struct Input {public uint Type;public Payload Data;}
 [DllImport("user32.dll",EntryPoint="SendInput",SetLastError=true)]static extern uint SendInput(uint count,Input[] input,int size);
 [DllImport("user32.dll")]static extern short GetAsyncKeyState(int key);
 static ushort Modifier(string s){switch(s.Trim().ToLowerInvariant()){case "ctrl":case "control":return 0x11;case "shift":return 0x10;case "alt":return 0x12;case "win":case "windows":return 0x5b;default:return 0;}}
 public static HotkeyPlan Parse(string text){var parts=(text??"").Split('+').Select(p=>p.Trim()).ToArray();if(parts.Length==0||parts.Any(p=>p.Length==0))throw new Exception("快捷键格式无效，例如 Ctrl+Shift+S。");var modifiers=new List<ushort>();for(int i=0;i<parts.Length-1;i++){ushort code=Modifier(parts[i]);if(code==0)throw new Exception("快捷键只能包含修饰键和一个主键。");if(!modifiers.Contains(code))modifiers.Add(code);}string key=parts.Last().ToUpperInvariant();ushort main=0;int function;if(key.Length==1&&((key[0]>='A'&&key[0]<='Z')||(key[0]>='0'&&key[0]<='9')))main=key[0];else if(key.StartsWith("F")&&Int32.TryParse(key.Substring(1),out function)&&function>=1&&function<=24)main=(ushort)(0x70+function-1);else switch(key){case "ENTER":case "RETURN":main=13;break;case "ESC":case "ESCAPE":main=27;break;case "TAB":main=9;break;case "SPACE":main=32;break;case "DELETE":case "DEL":main=46;break;case "BACKSPACE":main=8;break;case "INSERT":main=45;break;case "HOME":main=36;break;case "END":main=35;break;case "PAGEUP":main=33;break;case "PAGEDOWN":main=34;break;case "LEFT":main=37;break;case "UP":main=38;break;case "RIGHT":main=39;break;case "DOWN":main=40;break;case "PRINTSCREEN":main=44;break;case "PERIOD":main=0xbe;break;case "VOLUMEMUTE":main=0xad;break;case "VOLUMEDOWN":main=0xae;break;case "VOLUMEUP":main=0xaf;break;case "MEDIAPLAYPAUSE":main=0xb3;break;}if(main==0)throw new Exception("不支持此主键，请使用字母、数字、F1–F24 或 Enter、Tab、Space 等。");return new HotkeyPlan{Modifiers=modifiers.ToArray(),Key=main};}
 static Input Event(ushort key,bool up){return new Input{Type=1,Data=new Payload{Keyboard=new Keyboard{Key=key,Flags=(up?2u:0u)|((key==0x5b||key==0x5c||(key>=0x21&&key<=0x28)||key==0x2c||key==0x2d||key==0x2e||(key>=0xad&&key<=0xb3))?1u:0u)}}};}
 public static Input[] Build(HotkeyPlan plan,Func<ushort,bool> alreadyDown){var added=plan.Modifiers.Where(k=>!alreadyDown(k)).ToArray();var result=new List<Input>();foreach(ushort key in added)result.Add(Event(key,false));result.Add(Event(plan.Key,false));result.Add(Event(plan.Key,true));for(int i=added.Length-1;i>=0;i--)result.Add(Event(added[i],true));return result.ToArray();}
 public static void Send(string text){var plan=Parse(text);var input=Build(plan,k=>(GetAsyncKeyState(k)&0x8000)!=0);uint sent=SendInput((uint)input.Length,input,Marshal.SizeOf(typeof(Input)));if(sent!=input.Length){int error=Marshal.GetLastWin32Error();var cleanup=input.Where(i=>(i.Data.Keyboard.Flags&2)!=0).ToArray();SendInput((uint)cleanup.Length,cleanup,Marshal.SizeOf(typeof(Input)));throw new Win32Exception(error,"快捷键发送失败，前台可能有更高权限或系统限制。");}}
}
}

