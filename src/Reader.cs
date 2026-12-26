using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows.Media;
static partial class Clips {
 static readonly string Kit=Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"VoiceKit"));
 static readonly string Ref=Path.Combine(Kit,"Reference");
 static string currentFile;
 static readonly string UseBaseFlag=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ElysiaBuddy.Open","original-voice.flag");
 public static bool CanTune{get{return File.Exists(Path.Combine(Kit,"sherpa-onnx-zipvoice-distill-fp32-zh-en-emilia","elysia.onnx"));}}
 public static bool Tuned{get{return CanTune&&!File.Exists(UseBaseFlag);}}
 public static void SetTuned(bool value){
   try{
     Directory.CreateDirectory(Path.GetDirectoryName(UseBaseFlag));
     if(value)File.Delete(UseBaseFlag);else File.WriteAllText(UseBaseFlag,"original");
     Stop();ReleaseEngine();
   }catch{System.Windows.MessageBox.Show("无法保存语音设置，请检查本机文件权限。","爱莉的信箱");}
 }
 static Process synth;
 static Process engine;
 static bool engineGpu,engineTuned;
 static DateTime retryGpu;
 static readonly string CpuFlag=Path.Combine(Path.GetDirectoryName(UseBaseFlag),"voice-cpu.flag");
 public static bool Accelerated{get{return !File.Exists(CpuFlag);}}
 public static void SetAcceleration(bool value){
   try{
     Directory.CreateDirectory(Path.GetDirectoryName(CpuFlag));
     if(value)File.Delete(CpuFlag);else File.WriteAllText(CpuFlag,"cpu");
     retryGpu=DateTime.MinValue;Stop();ReleaseEngine();
     if(value)Warm();
   }catch{System.Windows.MessageBox.Show("无法保存加速设置。","爱莉的信箱");}
 }
 static System.Windows.Threading.DispatcherTimer idle;
 static void ResetIdle(){
   if(idle==null){
     idle=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMinutes(5)};
     idle.Tick+=delegate{if(synth==null)ReleaseEngine();};
   }
   idle.Stop();idle.Start();
 }
 public static void ReleaseEngine(){
   if(idle!=null)idle.Stop();
   var p=engine;engine=null;
   if(p==null)return;
   try{if(!p.HasExited)p.Kill();}catch{}
   p.Dispose();
 }
 static Process PrepareEngine(){
   var tuned=Tuned;
   var gpu=Accelerated&&DateTime.UtcNow>=retryGpu;
   if(engine!=null&&engine.HasExited){
     if(engineGpu){retryGpu=DateTime.UtcNow.AddMinutes(5);gpu=false;}
     ReleaseEngine();
   }
   if(engine!=null&&(tuned!=engineTuned||gpu!=engineGpu))ReleaseEngine();
   if(engine==null){
     var py=Path.Combine(Kit,".venv","Scripts","python.exe");
     var start=new ProcessStartInfo(py,"-I speak.py serve "+(gpu?"gpu":"cpu")){WorkingDirectory=Kit,UseShellExecute=false,RedirectStandardInput=true,RedirectStandardError=true,RedirectStandardOutput=true,CreateNoWindow=true,StandardOutputEncoding=Encoding.ASCII};
     start.EnvironmentVariables["ELYSIA_DECODER"]=tuned?"elysia":"original";
     engine=Process.Start(start);engineGpu=gpu;engineTuned=tuned;
     engine.BeginErrorReadLine();
   }
   ResetIdle();
   return engine;
 }
 public static void Warm(){
   if(Muted||Recording||synth!=null||!HasReference())return;
   try{PrepareEngine();}catch{ReleaseEngine();}
 }
 public static bool Speaking{get{return voice!=null||synth!=null||player!=null||Recording||Pending.Count>0;}}
 public static void StopComment(Action<string> callback){if(notice==callback)Stop();}
 public static void StopChatReading(Action<string> comment){if(notice!=null&&notice!=comment)Stop();}
 static void CancelSpeech(){
   CancelSystem();Pending.Clear();var reset=notice;notice=null;if(reset!=null)reset(ChatService.Title);
   if(synth!=null){synth=null;ReleaseEngine();}
 }
 static void ReleaseFile(){
   if(currentFile!=null)try{File.Delete(currentFile);}catch{}
   currentFile=null;
 }
 public static void OpenReference(){
   try{Directory.CreateDirectory(Ref);Process.Start("explorer.exe","\""+Ref+"\"");}catch{System.Windows.MessageBox.Show("请将桌宠解压至可写入的目录。");}
 }
 public static bool HasReference(){
   var model=Path.Combine(Kit,"sherpa-onnx-zipvoice-distill-fp32-zh-en-emilia");
   return File.Exists(Path.Combine(Kit,".venv","Scripts","python.exe")) &&
          File.Exists(Path.Combine(Kit,"speak.py")) && File.Exists(Path.Combine(Kit,"vocos_24khz.onnx")) &&
          new[]{"encoder.onnx",Tuned?"elysia.onnx":"decoder.onnx","tokens.txt","lexicon.txt"}.All(f=>File.Exists(Path.Combine(model,f))) &&
          File.Exists(Path.Combine(Ref,"reference.txt")) &&
          new[]{"wav","flac","mp3","mp4","ogg","m4a"}.Any(ext=>File.Exists(Path.Combine(Ref,"reference."+ext)));
 }

 static Action<string> notice;
 static readonly System.Collections.Generic.Queue<byte[]> Pending=new System.Collections.Generic.Queue<byte[]>();

 public static bool AutoRead=true,ActionOnly;
 public static void SpeakIfEnabled(string text,Action<string> info){
   if(AutoRead && Configured())ReadReply(text,info);
 }

 static void Next(){
   if(player!=null)return;
   if(Muted||Recording){Stop();return;}
   if(Pending.Count==0){
     if(synth==null)Stop();
     return;
   }
   try{
     currentFile=Path.Combine(Path.GetTempPath(),"Elysia-"+Guid.NewGuid().ToString("N")+".wav");
     File.WriteAllBytes(currentFile,Pending.Dequeue());
     var p=new MediaPlayer();player=p;p.Volume=.8;
     p.MediaEnded+=delegate{
       if(player!=p)return;
       player=null;p.Close();ReleaseFile();Next();
     };
     p.MediaFailed+=delegate{
       if(player!=p)return;
       var info=notice;Stop();if(info!=null)info("语音播放失败");
     };
     p.Open(new Uri(currentFile));p.Play();
     if(notice!=null)notice("爱莉正在说话…");
   }catch{var info=notice;Stop();if(info!=null)info("语音播放失败");}
 }
 public static async void ReadReply(string text,Action<string> info){
   if(Muted||Recording||string.IsNullOrWhiteSpace(text))return;
   if(!HasReference()){if(SystemVoice)ReadSystem(text,info);else info("请设置朗读音源，或在「声音」启用系统朗读");return;}
   Stop();notice=info;info("正在合成语音…");
   var request=Encoding.ASCII.GetBytes(Convert.ToBase64String(Encoding.UTF8.GetBytes(text))+"\n");
   for(int attempt=0;attempt<2;attempt++){
     Process proc=null;
     int count=0;
     try{
       proc=PrepareEngine();synth=proc;
       var stream=proc.StandardInput.BaseStream;
       await stream.WriteAsync(request,0,request.Length);
       if(proc!=synth)return;
       await stream.FlushAsync();
       while(proc==synth){
         var line=proc.StandardOutput.ReadLineAsync();
         if(await Task.WhenAny(line,Task.Delay(engineGpu?20000:90000))!=line)throw new TimeoutException();
         string encoded=await line;
         if(proc!=synth)return;
         if(encoded==null)throw new EndOfStreamException();
         if(encoded=="DONE")break;
         byte[] audio=Convert.FromBase64String(encoded);
         if(audio.Length<1000)throw new InvalidDataException();
         count++;Pending.Enqueue(audio);Next();
       }
       if(synth!=proc)return;
       if(count==0)throw new InvalidDataException();
       synth=null;ResetIdle();Next();return;
     }catch{
       if(proc!=null&&synth!=proc)return;
       bool retry=engineGpu&&attempt==0&&count==0;
       synth=null;ReleaseEngine();
       if(retry){
         retryGpu=DateTime.UtcNow.AddMinutes(5);info("正在用 CPU 合成语音…");continue;
       }
       Stop();info("语音合成失败");return;
     }
   }
 }
}
