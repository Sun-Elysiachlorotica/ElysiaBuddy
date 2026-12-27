using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows.Media;
static partial class Clips {
 static readonly string Kit=Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"..","VoiceKit"));
 static readonly string Ref=Path.Combine(Kit,"Reference");
 static string currentFile;
 static readonly string UseBaseFlag=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ElysiaBuddy","original-voice.flag");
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
 static bool engineNatural,firstChunk;
 static readonly string NaturalScript=Path.GetFullPath(Path.Combine(Kit,"..","Natural","service.py"));
 static readonly string NaturalDir=Path.GetDirectoryName(NaturalScript);
 static readonly string NaturalPython=Path.Combine(NaturalDir,"env","Scripts","python.exe");
 public static bool Installed{get{return File.Exists(NaturalPython)&&File.Exists(Path.Combine(NaturalDir,"ready-v13.flag"))&&File.Exists(NaturalScript);}}
 static readonly string ExpressScript=Path.Combine(Path.GetDirectoryName(NaturalScript),"express.py");
 static string ExpressOff{get{return Path.Combine(Path.GetDirectoryName(UseBaseFlag),"expression-off.flag");}}
 static bool engineExpress;
 public static bool Express{get{return Natural&&File.Exists(ExpressScript)&&!File.Exists(ExpressOff);}}
 public static void SetExpress(bool value){
   try{
     Directory.CreateDirectory(Path.GetDirectoryName(ExpressOff));
     if(value)File.Delete(ExpressOff);else File.WriteAllText(ExpressOff,"v2");
     Stop();ReleaseEngine();retryGpu=DateTime.MinValue;Warm();
   }catch{System.Windows.MessageBox.Show("无法保存语气设置。","爱莉的信箱");}
 }
 static string Tone(string message){
   if(string.IsNullOrWhiteSpace(message))return "";
   if(System.Text.RegularExpressions.Regex.IsMatch(message,"睡觉|晚安|好梦|睡不着|失眠"))return "night";
   if(System.Text.RegularExpressions.Regex.IsMatch(message,"难过|没通过|不开心|失落|压力|好累|累了|焦虑|害怕|不舒服|想哭|安慰|失败|心情不好|好烦"))return "care";
   if(System.Text.RegularExpressions.Regex.IsMatch(message,"教我|怎么解|公式|认真|讲解|分析|代码|报错|齿轮|推导|解题"))return "serious";
   if(System.Text.RegularExpressions.Regex.IsMatch(message,"好消息|成功了|搞定了|通过了|开心|太好了|恭喜|庆祝|打鸡血|打气"))return "happy";
   if(System.Text.RegularExpressions.Regex.IsMatch(message,"撒娇|抱抱|想你|亲亲|卖萌"))return "sweet";
   if(System.Text.RegularExpressions.Regex.IsMatch(message,"开玩笑|逗我|俏皮|猜猜|秘密"))return "play";
   return "";
 }
 static string NaturalOff{get{return Path.Combine(Path.GetDirectoryName(UseBaseFlag),"natural-off.flag");}}
 public static bool Natural{get{return Accelerated&&Tuned&&Installed&&!File.Exists(NaturalOff);}}
 public static void SetNatural(bool value){
   try{
     Directory.CreateDirectory(Path.GetDirectoryName(NaturalOff));
     if(value)File.Delete(NaturalOff);else File.WriteAllText(NaturalOff,"zipvoice");
     Stop();ReleaseEngine();retryGpu=DateTime.MinValue;
     if(value)Warm();
   }catch{System.Windows.MessageBox.Show("无法保存自然声线选项。","爱莉的信箱");}
 }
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
   bool natural=gpu&&Natural;
   bool express=natural&&Express;
   if(engine!=null&&(tuned!=engineTuned||gpu!=engineGpu||natural!=engineNatural||express!=engineExpress))ReleaseEngine();
   if(engine==null){
     var py=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","Python","Python313","python.exe");
     var start=new ProcessStartInfo(natural?NaturalPython:py,"-I speak.py serve "+(gpu?"gpu":"cpu")){WorkingDirectory=Kit,UseShellExecute=false,RedirectStandardInput=true,RedirectStandardError=true,RedirectStandardOutput=true,CreateNoWindow=true,StandardOutputEncoding=Encoding.ASCII};
     start.EnvironmentVariables["ELYSIA_DECODER"]=tuned?"elysia":"original";
     if(natural)start.Arguments="-I \""+(express?ExpressScript:NaturalScript)+"\"";
     engineExpress=express;
     engineNatural=natural;firstChunk=true;
     engine=Process.Start(start);engineGpu=gpu;engineTuned=tuned;
     engine.BeginErrorReadLine();
   }
   ResetIdle();
   return engine;
 }
 public static void Warm(){
   if(Muted||Recording||synth!=null||!Configured())return;
   try{PrepareEngine();}catch{ReleaseEngine();}
 }
 public static bool Speaking{get{return synth!=null||player!=null||Recording||Pending.Count>0;}}
 public static void StopComment(Action<string> callback){if(notice==callback)Stop();}
 public static void StopChatReading(Action<string> comment){if(notice!=null&&notice!=comment)Stop();}
 static void CancelSpeech(){
   Pending.Clear();var reset=notice;notice=null;if(reset!=null)reset(ChatService.Title);
   if(synth!=null){synth=null;ReleaseEngine();}
 }
 static void ReleaseFile(){
   if(currentFile!=null)try{File.Delete(currentFile);}catch{}
   currentFile=null;
 }
 public static void OpenReference(){
   Directory.CreateDirectory(Ref);Process.Start("explorer.exe","\""+Ref+"\"");
 }
 public static bool Configured(){
   return File.Exists(Path.Combine(Ref,"reference.txt"))&&new[]{"wav","flac","mp3","mp4","ogg","m4a"}.Any(ext=>File.Exists(Path.Combine(Ref,"reference."+ext)));
 }

 static Action<string> notice;
 static readonly System.Collections.Generic.Queue<byte[]> Pending=new System.Collections.Generic.Queue<byte[]>();
 public static bool CheckPlayback;
 public static bool AutoRead=true,ActionOnly;
 public static void SpeakIfEnabled(string text,Action<string> info,string message=null){
   if(AutoRead)ReadReply(text,info,message);
 }
 public static int Played;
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
     var p=new MediaPlayer();player=p;p.Volume=CheckPlayback?0:.8;
     p.MediaEnded+=delegate{
       if(player!=p)return;
       Played++;player=null;p.Close();ReleaseFile();Next();
     };
     p.MediaFailed+=delegate{
       if(player!=p)return;
       var info=notice;Stop();if(info!=null)info("语音播放失败");
     };
     p.Open(new Uri(currentFile));p.Play();
     if(notice!=null)notice("爱莉正在说话…");
   }catch{var info=notice;Stop();if(info!=null)info("语音播放失败");}
 }
 public static async void ReadReply(string text,Action<string> info,string message=null){
   if(Muted||Recording||!Configured()||string.IsNullOrWhiteSpace(text))return;
   Stop();notice=info;info("正在合成语音…");
   for(int attempt=0;attempt<2;attempt++){
     Process proc=null;
     int count=0;
     try{
       proc=PrepareEngine();synth=proc;
       var payload=engineExpress?Tone(message)+"\u001e"+text:text;
       var request=Encoding.ASCII.GetBytes(Convert.ToBase64String(Encoding.UTF8.GetBytes(payload))+"\n");
       var stream=proc.StandardInput.BaseStream;
       await stream.WriteAsync(request,0,request.Length);
       if(proc!=synth)return;
       await stream.FlushAsync();
       while(proc==synth){
         var line=proc.StandardOutput.ReadLineAsync();
         int timeout=engineNatural&&firstChunk?60000:engineExpress?35000:engineGpu?20000:90000;
         if(await Task.WhenAny(line,Task.Delay(timeout))!=line)throw new TimeoutException();
         string encoded=await line;
         if(proc!=synth)return;
         if(encoded==null)throw new EndOfStreamException();
         if(encoded=="DONE")break;
         byte[] audio=Convert.FromBase64String(encoded);
         if(audio.Length<1000)throw new InvalidDataException();
         firstChunk=false;count++;Pending.Enqueue(audio);Next();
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

