using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Hardcodet.Wpf.TaskbarNotification;

partial class Buddy {
 internal void Share(int mode){
   StopWatch();
   WatchBatch.Theme=new[]{"观影时只评价眼前的细节、表演或构图，不剧透。","游戏时留意局势和操作反馈，优先给一句有依据的战术提示。","学习时关注题目、公式或代码，优先用一个问题引导思考。"}[mode];
   ToggleWatch(true);
 }
 internal bool CanNudge {get{return IsVisible&&watchCard==null&&!MenuShowing;}}
 internal void NotifyLetter(){tray.ShowBalloonTip("爱莉的信箱","爱莉给你留了一封信，双击桌宠查看。",BalloonIcon.Info);}
}
sealed partial class Talk {
 public sealed class Days {
   public string Since=DateTime.Today.ToString("yyyy-MM-dd"),Birthday="",Next="",Pending="",Target="",LastDay="";
   public bool Auto=true,Nudge=true;
   public List<string> Events=new List<string>();
   public int Gap=120;
 }
 Days life=new Days();
 string lastGreeting="";
 DateTime greetingTime;
 string Feeling{
   get{
     if(life.Events.Count>0&&life.Events[0].StartsWith(DateTime.Today.ToString("yyyy-MM-dd"))){
       var line=life.Events[0];
       if(Regex.IsMatch(line,"难过|焦虑|压力|累了|失败|不开心"))return "想安静陪你一会儿";
       if(Regex.IsMatch(line,"成功|获奖|通过了|完成了|开心"))return "正为你高兴";
     }
     return life.Target==""?"心情轻松":"有点牵挂你的近况";
   }
 }
 string DayContext(){
   if(temporary)return "";
   return "当前的虚构日常："+Mood+"，"+(life.Auto&&learnPreferences?Feeling:"心情轻松")+"。只有被问起日常时才提及。";
 }
 bool lifeError;
 string DaysPath{get{return Path.Combine(Data,(test?"sandbox":ChatService.Scope)+"-days.dat");}}
 readonly DispatcherTimer pulse=new DispatcherTimer{Interval=TimeSpan.FromMinutes(1)};
 DateTime nextHello;
 string Mood{
   get{
     int h=DateTime.Now.Hour;
     return h<8||h>=23?"晚安 · 花房熄灯了":h<11?"清晨 · 正在浇花":h<14?"午间 · 享用甜点":h<18?"午后 · 在图书馆读书":h<21?"傍晚 · 散步采风":"夜间 · 正在写信";
   }
 }
 void LoadDays(){
   life=new Days();lifeError=false;lastGreeting="";
   if(!test)try{
     if(File.Exists(DaysPath))life=new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<Days>(Utf.GetString(ProtectedData.Unprotect(File.ReadAllBytes(DaysPath),null,DataProtectionScope.CurrentUser)));
     else SaveDays();
   }catch{life=new Days{Auto=false,Nudge=false};lifeError=true;}
   nextHello=DateTime.Now.AddMinutes(life.Gap);
   DateTime scheduled;
   if(DateTime.TryParse(life.Next,out scheduled)&&scheduled>nextHello)nextHello=scheduled;
 }
 void SaveDays(){
   if(test)return;
   if(lifeError)throw new IOException();
   Directory.CreateDirectory(Data);
   var bytes=Utf.GetBytes(new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(life));
   var tmp=DaysPath+"."+Guid.NewGuid().ToString("N");
   File.WriteAllBytes(tmp,ProtectedData.Protect(bytes,null,DataProtectionScope.CurrentUser));
   if(File.Exists(DaysPath))File.Replace(tmp,DaysPath,null);else File.Move(tmp,DaysPath);
 }
 void ForgetDays(string key){
   if(key==null)return;
   life.Events.RemoveAll(x=>x.IndexOf(key,StringComparison.OrdinalIgnoreCase)>=0);
   life.Target=life.Pending=lastGreeting="";SaveDays();
 }
 static string Extract(string text){
   if(PetMemory.Sensitive(text)||Regex.IsMatch(text,"别记|不要记|假设|如果|比如|例如|不记录|[？?]"))return "";
   var chosen=Regex.Split(text,@"[。！!；;\r\n]+").Select(v=>v.Trim()).Where(v=>v.Length>=4&&v.Length<=100&&Regex.IsMatch(v,"我|今天|明天|下周|终于|准备|完成|考试|比赛|答辩|实习|毕业|面试|项目|打算"));
   return string.Join("；",chosen.Take(2));
 }
 void RememberDay(string text,bool old=false){
   if(!life.Auto||!learnPreferences||temporary||lifeError)return;
   var line=Extract(text);if(line=="")return;
   var tag=Regex.IsMatch(line,"完成|成功|获奖|通过了|毕业")?"成果":Regex.IsMatch(line,"准备|计划|打算|下周|明天")?"计划":"近况";
   var item=(old?"过往来信":DateTime.Today.ToString("yyyy-MM-dd"))+" · "+tag+"  "+line;
   if(old&&life.Events.Any(x=>x.EndsWith("  "+line)))return;
   life.Events.Remove(item);life.Events.Insert(0,item);
   if(life.Events.Count>80)life.Events.RemoveAt(80);
   if(!old&&Regex.IsMatch(line,"准备|打算|计划|明天|下周|考试|面试|答辩|比赛|项目"))life.Target=line;
   SaveDays();
 }
 string[] Memories(string text){
   if(temporary)return new string[0];
   var prior=memory.Recall(text);
   if(!life.Auto||!learnPreferences)return prior;
   var recall=life.Events.Where(x=>Regex.IsMatch(text,"记得|之前|上次|最近|后来")||Enumerable.Range(0,Math.Max(0,text.Length-1)).Take(300).Any(i=>x.Contains(text.Substring(i,2))));
   return prior.Concat(recall.Take(2)).ToArray();
 }
 string Special(DateTime now){
   DateTime start;
   if(now.ToString("MM-dd")==life.Birthday)return "今天是你的生日呀！花束和第一块蛋糕都给你。新的一岁，想先实现哪个小愿望呢？";
   if(DateTime.TryParse(life.Since,out start)){
     var days=(now.Date-start.Date).Days;
     if(days==7||days==30||days==100||days==520)return "我们已经一起度过第 "+days+" 天啦！有没有一件特别想留下来的小事？";
     if(days>0&&start.ToString("MM-dd")==now.ToString("MM-dd"))return "又到了相遇纪念日。去年的今天，我们也在这里呢 ♪";
   }
   return "";
 }
 void Pulse(){
   var now=DateTime.Now;var pet=Owner as Buddy;
   if(test||closing||lifeError||!life.Nudge||temporary||calling||busy||pet==null||!pet.CanNudge||life.Pending!=""||now.Hour<8||now.Hour>=23||IsVisible)return;
   string day=now.ToString("yyyy-MM-dd");
   var line=life.LastDay==day?"":Special(now);
   if(line==""&&now<nextHello)return;
   if(line!="")life.LastDay=day;
   else if(life.Auto&&learnPreferences&&life.Target!=""){
     line="上次你提到「"+life.Target+"」。后来怎么样啦？愿意讲给我听听吗？";life.Target="";
   }else{
     string[] notes={"刚给花浇完水。今天最想先做哪件事呀？","午饭吃过了吗？忙完这段，一起歇一会儿吧。","我刚翻到一页很有意思的书。你今天有没有学到什么新东西？","窗外的天色变了，起来走两步再回来吧 ♪","今天有什么想写进回忆里的事吗？"};
     line=notes[now.Hour<11?0:now.Hour<14?1:now.Hour<18?2:now.Hour<21?3:4];
   }
   life.Pending=line;nextHello=now.AddMinutes(life.Gap);life.Next=nextHello.ToString("s");
   try{SaveDays();pet.NotifyLetter();}catch{status.Text="来信通知未能送达";}
 }
 void ReadHello(){
   if(temporary||!life.Nudge||life.Pending==""||busy)return;
   lastGreeting=life.Pending;greetingTime=DateTime.Now;Bubble(life.Pending,false);life.Pending="";
   try{SaveDays();}catch{status.Text="来信状态未保存";}
 }
 void Companion(){
   if(calling||busy||listener!=null||decoding){status.Text="请先结束当前对话";return;}
   var w=new Window{Owner=this,Title="爱莉的日常",Width=444,Height=Math.Min(615,SystemParameters.WorkArea.Height),Background=Paint("#FFF7FA"),FontFamily=FontFamily,FontSize=14,Topmost=true,WindowStartupLocation=WindowStartupLocation.CenterScreen};
   var p=new StackPanel{Margin=new Thickness(20)};w.Content=new ScrollViewer{Content=p,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Background=w.Background};
   var scope=life;
   p.Children.Add(Label(Mood,20,"#853D5C"));
   p.Children.Add(Label("相识于 "+life.Since+"   ·   "+Feeling,13,"#97516A"));
   var bar=new WrapPanel();p.Children.Add(bar);
   bar.Children.Add(JournalButton("语音通话",()=>{w.Close();StartCall();}));
   p.Children.Add(Label("一起看屏  ·  框选后会定期把画面发给当前服务，可能计费。收起信箱开始，点看屏卡片停止。",13,"#853D5C"));
   var modes=new WrapPanel();p.Children.Add(modes);
   foreach(var m in new[]{"观影","游戏","学习"}){
     int i=modes.Children.Count;
     modes.Children.Add(JournalButton(m,()=>{w.Close();var owner=Owner as Buddy;if(owner!=null)owner.Share(i);}));
   }
   var auto=new CheckBox{Content="自动摘记普通来信中的经历和计划",IsChecked=life.Auto,Margin=new Thickness(0,12,0,5)};
   var nudge=new CheckBox{Content="主动留信和追问（8 至 23 点，信箱收起时）",IsChecked=life.Nudge,Margin=new Thickness(0,5,0,5)};
   p.Children.Add(auto);p.Children.Add(nudge);
   var gaps=new ComboBox{ItemsSource=new[]{"每小时","每两小时","每四小时"},SelectedIndex=Array.IndexOf(new[]{60,120,240},life.Gap)};p.Children.Add(gaps);
   p.Children.Add(Label("生日（选填，格式 03-01）",13,"#97516A"));
   var birthday=JournalText(5,36);birthday.Text=life.Birthday;p.Children.Add(birthday);
   var feedback=Label(lifeError?"档案无法读取，已暂停保存。":"提取关键句，最多保留 80 条。相关摘记随普通对话发送。需同时开启「回忆与偏好」中的自动记忆。",13,"#97516A");
   p.Children.Add(feedback);
   p.Children.Add(JournalButton("保存日常设置",()=>{
     if(scope!=life){w.Close();return;}
     DateTime d;
     if(birthday.Text!=""&&!DateTime.TryParseExact("2000-"+birthday.Text,"yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out d)){feedback.Text="生日请按 MM-dd 填写。";return;}
     life.Birthday=birthday.Text;life.Auto=auto.IsChecked==true;life.Nudge=nudge.IsChecked==true;
     life.Gap=new[]{60,120,240}[Math.Max(0,gaps.SelectedIndex)];
     nextHello=DateTime.Now.AddMinutes(life.Gap);life.Next=nextHello.ToString("s");
     if(!life.Nudge||!life.Auto)life.Pending="";
     try{SaveDays();feedback.Text="已保存。";}catch{feedback.Text="保存失败。";}
   }));
   p.Children.Add(JournalButton("整理旧信（最近 12 轮）",()=>{
     if(scope!=life||!life.Auto||!learnPreferences||lifeError){feedback.Text="请先开启自动记忆和自动摘记，并保存。";return;}
     try{
       int before=life.Events.Count;
       for(int i=contextFrom;i+1<messages.Count;i+=2)if(!messages[i].StartsWith("〔"))RememberDay(messages[i],true);
       feedback.Text="已整理，新增 "+(life.Events.Count-before)+" 条手记，重新打开日常查看。";
     }catch{feedback.Text="整理失败，请检查存储。";}
   }));
   p.Children.Add(Label("经历手记  ·  "+life.Events.Count,16,"#853D5C"));
   foreach(var entry in life.Events.ToArray()){
     string item=entry;
     var row=new DockPanel();var del=JournalButton("移除",()=>{
       if(scope!=life)return;
       try{ForgetDays(item);contextFrom=messages.Count;SaveHistory();p.Children.Remove(row);}catch{feedback.Text="保存失败。";}
     });
     DockPanel.SetDock(del,Dock.Right);row.Children.Add(del);row.Children.Add(Label(item,13,"#703750"));p.Children.Add(row);
   }
   w.ShowDialog();
 }
}
