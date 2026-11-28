using System;using System.IO;using System.Linq;using System.Drawing;using System.Threading;using System.Diagnostics;using System.Windows.Forms;using System.Runtime.InteropServices;
namespace NEXA {
public interface IWorkflowEnvironment {void Execute(WorkflowStep step,CancellationToken token);}
public static class WorkflowPlayer {
 public static void Run(WorkflowDefinition flow,IWorkflowEnvironment environment,CancellationToken token,Action<int,string> progress){flow.Validate();for(int i=0;i<flow.Steps.Length;i++){token.ThrowIfCancellationRequested();var step=flow.Steps[i];if(step.DelayMilliseconds>0&&token.WaitHandle.WaitOne(step.DelayMilliseconds))throw new OperationCanceledException();token.ThrowIfCancellationRequested();progress(i,step.Label);environment.Execute(step,token);}}
}
public sealed class DesktopWorkflowEnvironment:IWorkflowEnvironment,IDisposable {
 readonly WindowProvider windows=new WindowProvider();
 public static string ForegroundExecutable(){return ForegroundPolicy.Evaluate(new Config()).ExecutablePath;}
 public void Execute(WorkflowStep step,CancellationToken token){token.ThrowIfCancellationRequested();if(step.Type=="context-file"){var result=ContextActionWorker.Execute(new ActionRequest{Context=new ContextSnapshot{Kind=step.ContextKind,Path=step.ContextPath},Action=step.ContextAction});if(!result.Success)throw new Exception(result.Message);return;}var entry=step.Entry;if(entry.ActionType=="hotkey"){WorkflowRules.SendBoundHotkey(step,ForegroundExecutable,Hotkeys.Send);return;}windows.Refresh(update=>update());var action=ActionFactory.Create(entry,windows,id=>{if(id=="record-workflow"||id=="stop-recording"||id=="apps-ring"||id=="windows-ring")return;BuiltinFunctions.Execute(id,_=>{});});action.Execute();}
 public void Dispose(){windows.Dispose();}
}
public sealed class WorkflowRunForm:Form {
 readonly WorkflowDefinition flow;readonly CancellationTokenSource cancel=new CancellationTokenSource();readonly Label status=new Label{Dock=DockStyle.Fill,Padding=new Padding(14)};Thread worker;bool finished;
 protected override bool ShowWithoutActivation{get{return true;}}protected override CreateParams CreateParams{get{var value=base.CreateParams;value.ExStyle|=0x08000000;return value;}}
 public WorkflowRunForm(WorkflowDefinition definition){flow=definition;Text="NEXA · 工作流回放";Icon=Brand.AppIcon;ClientSize=new Size(480,150);StartPosition=FormStartPosition.CenterScreen;TopMost=true;Controls.Add(status);var stop=new Button{Text="停止（完成当前同步步骤后）",Dock=DockStyle.Bottom,Height=36};stop.Click+=(s,e)=>{cancel.Cancel();status.Text="已请求停止，不会开始下一步。";};Controls.Add(stop);FormClosing+=(s,e)=>{if(!finished){cancel.Cancel();e.Cancel=true;status.Text="正在停止，不会开始下一步。";}};Shown+=(s,e)=>Start();}
 void Start(){worker=new Thread(()=>{string error=null;try{using(var environment=new DesktopWorkflowEnvironment())WorkflowPlayer.Run(flow,environment,cancel.Token,(index,label)=>BeginInvoke(new Action(()=>status.Text=(index+1)+" / "+flow.Steps.Length+"  "+label)));}catch(OperationCanceledException){error="已停止。已执行步骤不会自动撤销。";}catch(Exception ex){error="已停止："+ex.Message;}BeginInvoke(new Action(()=>{finished=true;if(error!=null){status.Text=error;var close=new Button{Text="关闭",Dock=DockStyle.Bottom,Height=32};close.Click+=(s,e)=>Close();Controls.Add(close);close.BringToFront();}else{Close();}}));}){IsBackground=true,Name="NEXA workflow playback"};worker.SetApartmentState(ApartmentState.STA);worker.Start();}
 public static void Open(string id){var flow=WorkflowStore.Read(id);if(!flow.OneClick){string steps=String.Join("\n",flow.Steps.Select((step,i)=>(i+1)+". "+WorkflowLabels.Detail(step)));if(MessageBox.Show("将依次执行：\n"+steps+"\n\n快捷键按录制时的应用匹配，不识别具体文档或控件；请先确认目标文档。已执行步骤无法自动撤销。继续？",flow.Name,MessageBoxButtons.OKCancel,MessageBoxIcon.Question)!=DialogResult.OK)return;}Application.Run(new WorkflowRunForm(flow));}
}
}
