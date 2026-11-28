using System;using System.Threading;using System.Windows.Automation;
namespace NEXA {
public sealed class ContextObservation:IDisposable {
 readonly Action invalidated;AutomationElement current;string kind;int generation,posted;long scope;public long Revision;public bool Active{get;private set;}
 public ContextObservation(Action signal){invalidated=signal;}
 public void SetScope(long value){if(scope==value)return;Clear();scope=value;}public void Clear(){if(current!=null||Active)DisposeHandlers();}
 public void ResetPulse(){Interlocked.Exchange(ref posted,0);}
 void Fire(int token){if(token!=Volatile.Read(ref generation))return;Interlocked.Increment(ref Revision);if(Interlocked.Exchange(ref posted,1)==0)invalidated();}
 public void Observe(object source,string category){var element=source as AutomationElement;if(element==null)return;try{if(current!=null&&kind==category&&Automation.Compare(current,element))return;}catch{}DisposeHandlers();current=element;kind=category;int token=Volatile.Read(ref generation);AutomationEventHandler changed=(s,e)=>Fire(token);try{if(category=="text"){Automation.AddAutomationEventHandler(TextPattern.TextSelectionChangedEvent,element,TreeScope.Subtree,changed);Automation.AddAutomationEventHandler(TextPattern.TextChangedEvent,element,TreeScope.Subtree,changed);}else{Automation.AddAutomationEventHandler(SelectionItemPattern.ElementSelectedEvent,element,TreeScope.Subtree,changed);Automation.AddAutomationEventHandler(SelectionItemPattern.ElementRemovedFromSelectionEvent,element,TreeScope.Subtree,changed);Automation.AddStructureChangedEventHandler(element,TreeScope.Subtree,(s,e)=>Fire(token));}Active=true;}catch{DisposeHandlers();}}
 void DisposeHandlers(){Interlocked.Increment(ref generation);try{Automation.RemoveAllEventHandlers();}catch{}current=null;kind=null;Active=false;}
 public void Dispose(){DisposeHandlers();}
}
public static class LocalTextProtocol {static bool ready;public static void Send(System.Diagnostics.Process process,string text){byte[] bytes=System.Text.Encoding.UTF8.GetBytes(text+"\n");var stream=process.StandardInput.BaseStream;stream.Write(bytes,0,bytes.Length);stream.Flush();}
 public static void Configure(){if(ready)return;ready=true;try{Console.SetIn(new System.IO.StreamReader(Console.OpenStandardInput(),System.Text.Encoding.UTF8,true,4096));Console.SetOut(new System.IO.StreamWriter(Console.OpenStandardOutput(),new System.Text.UTF8Encoding(false),4096){AutoFlush=true});}catch{}}}
}
