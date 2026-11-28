using System;
using System.Drawing;
using System.Linq;
using System.Diagnostics;
using System.Threading;
using System.Web.Script.Serialization;
using System.Collections.Generic;
namespace NEXA {
public sealed class ContextContentProvider:IContentProvider {
 readonly ContextDefinition definition;readonly Func<string,Bitmap> icon;readonly Action<ContextSnapshot,string,Action<ActionResult>> execute;
 public string Id{get{return "context:"+definition.Kind;}}public RingItem[] Items{get;private set;}public RingItem Center{get;private set;}
 public ContextContentProvider(ContextDefinition value,Func<string,Bitmap> artwork,Action<ContextSnapshot,string> dispatch):this(value,artwork,(target,id,done)=>{dispatch(target,id);if(done!=null)done(new ActionResult{Success=true});}){}
 public ContextContentProvider(ContextDefinition value,Func<string,Bitmap> artwork,Action<ContextSnapshot,string,Action<ActionResult>> dispatch){definition=value;icon=artwork;execute=dispatch;Items=new RingItem[0];}
 RingItem Item(ContextSnapshot target,string id){var info=definition.Find(id);return new RingItem{Id=Id+":"+id,Name=info.Name,ActionLabel=ActionArtwork.Label(id),Artwork=icon("action:"+id),CustomIcon=true,Action=new ContextRecordedAction(target,id,execute)};}
 public void Clear(){Center=null;Items=new RingItem[0];}
 public void Freeze(ContextSnapshot target,ContextOptions options,ContextMemory memory){Center=Item(target,ContextMemory.Resolve(definition,options,memory));string[] order;if(!options.Outer.TryGetValue(definition.Kind,out order))order=definition.Outer;Items=order.Select(id=>Item(target,id)).ToArray();}
}
public sealed class ContextServices:IDisposable {
 readonly ContextBroker broker=new ContextBroker();readonly Dictionary<string,Bitmap> icons=new Dictionary<string,Bitmap>();readonly List<ContextContentProvider> providers=new List<ContextContentProvider>();readonly Action<Action> publish;readonly Action<string,bool> feedback;ContextMemory memory=ContextMemory.SafeRead();Config config;bool paused;public void SetPaused(bool value){paused=value;broker.SetEnabled(config.Contexts.Enabled&&!paused);if(value)broker.Observe(null);}public bool Paused{get{return paused;}}volatile bool disposed;int refreshing;long memoryRevision;
 public ContextServices(ContentRegistry registry,Config settings,Action<Action> dispatcher,Action<string,bool> notify){config=settings;broker.SetEnabled(settings.Contexts.Enabled);publish=dispatcher;feedback=notify;foreach(var definition in ContextDefinitions.All){foreach(var action in definition.Actions.Where(a=>a.Available))Artwork("action:"+action.Id);var provider=new ContextContentProvider(definition,Artwork,Execute);providers.Add(provider);registry.Register(provider);}}
 Bitmap Artwork(string id){Bitmap value;if(icons.TryGetValue(id,out value))return value;value=id.StartsWith("action:")?ActionArtwork.Create(id.Substring(7)):IconCatalog.Load(id,128)??NativeArtwork.Placeholder(128);icons[id]=value;return value;}
 public void Configure(Config settings){config=settings;broker.SetEnabled(settings.Contexts.Enabled&&!paused);if(Interlocked.Exchange(ref refreshing,1)!=0)return;long revision=Interlocked.Read(ref memoryRevision);ThreadPool.QueueUserWorkItem(_=>{try{var next=ContextMemory.SafeRead();if(!disposed)publish(()=>{if(Interlocked.Read(ref memoryRevision)==revision)memory=next;});}finally{Interlocked.Exchange(ref refreshing,0);}});}
 public void Suspend(){broker.Suspend();}
 public void Observe(ContextQuery query){broker.Observe(config.Contexts.Enabled?query:null);}
 public ContextSnapshot Freeze(ContextQuery query){if(!config.Contexts.Enabled||paused)return null;var value=broker.Freeze(query);if(value==null)return null;var provider=providers.FirstOrDefault(p=>p.Id=="context:"+value.Kind);if(provider==null)return null;provider.Freeze(value,config.Contexts,memory);return value;}
 public ContextSnapshot FreezeFixture(ContextSnapshot value){var provider=providers.First(p=>p.Id=="context:"+value.Kind);provider.Freeze(value,config.Contexts,memory);return value;}
 void Execute(ContextSnapshot target,string id,Action<ActionResult> done){if(target.Kind=="text"&&id=="translate"){feedback("翻译尚未启用。本阶段不连接翻译服务，也不会发送选中文本。",false);if(done!=null)done(new ActionResult{Success=false});return;}var options=config.Contexts;ThreadPool.QueueUserWorkItem(_=>{ActionResult result;try{var json=new JavaScriptSerializer{MaxJsonLength=1024*1024};using(var process=Process.Start(new ProcessStartInfo(System.Windows.Forms.Application.ExecutablePath,"--context-action"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,StandardOutputEncoding=System.Text.Encoding.UTF8})){LocalTextProtocol.Send(process,json.Serialize(new ActionRequest{Context=target,Action=id}));process.StandardInput.Close();string response=process.StandardOutput.ReadToEnd();process.WaitForExit();if(process.ExitCode!=0)throw new Exception("动作进程异常退出，原文件未覆盖。");result=json.Deserialize<ActionResult>(response);if(result==null)throw new Exception("动作未返回结果。");}if(result.Success&&options.MemoryEnabled){try{ContextMemory.Update(value=>value.Record(target.Kind,id,options));Interlocked.Increment(ref memoryRevision);var next=ContextMemory.SafeRead();if(!disposed)publish(()=>memory=next);}catch(Exception ex){result.Message+="；动作已完成，但记忆保存失败："+ex.Message;}}}catch(Exception ex){result=new ActionResult{Success=false,Message=ex.Message};}var final=result;if(!disposed)publish(()=>{feedback(final.Message,final.Success);if(done!=null)done(final);});});}
 public void ClearFrozen(){foreach(var provider in providers)provider.Clear();}
 public string Report(){return broker.Report();}
 public void Dispose(){if(disposed)return;disposed=true;broker.Dispose();foreach(var image in icons.Values)image.Dispose();}
}
public static class ContextGeometry {
 // -2 cancel, -1 center, >=0 fixed outer slot.
 public static int Select(Point origin,Point cursor,double scale,int dead,int outer){double x=(cursor.X-origin.X)/scale,y=(cursor.Y-origin.Y)/scale,r=Math.Sqrt(x*x+y*y);if(r>outer)return -2;if(r<dead)return -1;return Geometry.Select(origin,cursor,scale,dead,outer,3);}
}
}
