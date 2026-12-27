using System;
using System.Globalization;
using System.Speech.Recognition;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
sealed partial class Talk {
 bool calling;
 int turn;
 GptClient phone;
 SpeechRecognitionEngine ear;
 readonly List<string> spoken=new List<string>();
 readonly DispatcherTimer playback=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(350)};
 TextBlock callState;
 Window phoneWindow;
 void StartCall(){
   if(ChatService.Offline||Clips.Muted||!Clips.Configured()){MessageBox.Show(this,"请连接对话服务并开启声音，确认已安装语音包。");return;}
   var w=phoneWindow=new Window{Title="爱莉 · 语音通话",Width=390,Height=350,Owner=this,Topmost=true,Background=Paint("#FFF7FA"),WindowStartupLocation=WindowStartupLocation.CenterScreen};
   var p=new StackPanel{Margin=new Thickness(20)};w.Content=p;
   p.Children.Add(Label("爱莉的语音电话",19,"#853D5C"));
   p.Children.Add(Label("接通后自动听写并逐句发送给 "+ChatService.Recipient+"，可能计费。仅本次通话内保留上下文，不写入信箱。建议戴耳机。",13,"#97516A"));
   callState=Label("等待接通",14,"#853D5C");
   p.Children.Add(new ScrollViewer{Height=103,Content=callState,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
   var bar=new WrapPanel();p.Children.Add(bar);
   Button start=null;
   start=JournalButton("接通",()=>{if(calling)return;calling=true;start.IsEnabled=false;StopOutput();Clips.Warm();ListenTurn();});
   bar.Children.Add(start);bar.Children.Add(JournalButton("打断重听",()=>{if(calling){StopTurn();ListenTurn();}}));
   bar.Children.Add(JournalButton("挂断",w.Close));
   Microsoft.Win32.SessionSwitchEventHandler lockHandler=(s,e)=>Dispatcher.BeginInvoke(new Action(()=>{if(phoneWindow==w)w.Close();}));
   Microsoft.Win32.PowerModeChangedEventHandler powerHandler=(s,e)=>{if(e.Mode==Microsoft.Win32.PowerModes.Suspend)Dispatcher.BeginInvoke(new Action(()=>{if(phoneWindow==w)w.Close();}));};
   Microsoft.Win32.SystemEvents.SessionSwitch+=lockHandler;
   Microsoft.Win32.SystemEvents.PowerModeChanged+=powerHandler;
   w.Closed+=delegate{
     Microsoft.Win32.SystemEvents.SessionSwitch-=lockHandler;
     Microsoft.Win32.SystemEvents.PowerModeChanged-=powerHandler;
     EndPhone();phoneWindow=null;
   };
   w.ShowDialog();
 }
 void StopTurn(){
   turn++;playback.Stop();if(phone!=null)phone.Cancel();phone=null;
   var r=ear;ear=null;if(r!=null)try{r.RecognizeAsyncCancel();r.Dispose();}catch{}
   Clips.Recording=false;StopOutput();
 }
 void EndPhone(){if(calling){calling=false;StopTurn();spoken.Clear();}}
 void ListenTurn(){
   if(!calling)return;
   int n=++turn;
   try{
     ear=new SpeechRecognitionEngine(new CultureInfo("zh-CN"));
     ear.LoadGrammar(new DictationGrammar());ear.InitialSilenceTimeout=TimeSpan.FromSeconds(18);
     ear.RecognizeCompleted+=(s,e)=>{
       string words=e.Error==null&&!e.Cancelled&&e.Result!=null?e.Result.Text:"";
       bool error=e.Error!=null;
       Dispatcher.BeginInvoke(new Action(()=>{
         if(n!=turn||!calling)return;
         StopTurn();
         if(error){callState.Text="听写失败，请挂断并检查麦克风。";return;}
         if(string.IsNullOrWhiteSpace(words))ListenTurn();else Answer(words);
       }));
     };
     ear.SetInputToDefaultAudioDevice();Clips.Recording=true;
     ear.RecognizeAsync(RecognizeMode.Single);callState.Text="正在听你说话…";
   }catch{StopTurn();callState.Text="无法听写。请检查 Windows 中文语音识别、麦克风和权限，然后点打断重听。";}
 }
 async void Answer(string words){
   int n=++turn;var client=phone=new GptClient();
   callState.Text="你说："+words+"\n爱莉正在想…";
   var text=new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(new{recent=spoken.ToArray(),question=words});
   try{
     var reply=await Task.Run(()=>client.Ask(text,"你是爱莉希雅，正在和用户打电话。只回答 question，用一两句自然、温柔的中文，recent 是之前的轮次。不要调用工具。"));
     if(n!=turn||!calling)return;
     spoken.Add("我："+words);spoken.Add("爱莉："+reply);
     if(spoken.Count>8)spoken.RemoveRange(0,2);
     callState.Text="你说："+words+"\n爱莉："+reply;
     Clips.ReadReply(reply,s=>{if(n==turn&&s.Contains("失败"))callState.Text=s;},words);
     playback.Start();
   }catch{if(n==turn)callState.Text="对话失败，请点打断重听或挂断检查服务。";}
 }
 void BeginCompanion(DockPanel row){
   var daily=JournalButton("日常",()=>{if(!temporary)Companion();else status.Text="请退出临时寄信";});
   daily.Margin=new Thickness(0,0,9,0);daily.Padding=new Thickness(9,2,9,2);
   DockPanel.SetDock(daily,Dock.Right);row.Children.Add(daily);
   daily.ToolTip="语音电话、共同看屏、经历手记与主动来信";
   LoadDays();
   pulse.Tick+=delegate{Pulse();};if(!test)pulse.Start();
   playback.Tick+=delegate{if(!Clips.Speaking){playback.Stop();ListenTurn();}};
   IsVisibleChanged+=delegate{if(IsVisible)ReadHello();else if(phoneWindow!=null)phoneWindow.Close();};
   Closed+=delegate{pulse.Stop();EndPhone();};
 }
}
