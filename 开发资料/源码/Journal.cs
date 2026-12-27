using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

sealed partial class Talk {
 bool temporary,learnPreferences=true;
 string styleNote="";
 string StyleFile {get{return Path.Combine(Data,(test?"sandbox":ChatService.Scope)+"-style.dat");}}
 void LoadStyle(){
   styleNote="";learnPreferences=true;
   try{
     if(!File.Exists(StyleFile))return;
     var raw=Utf.GetString(ProtectedData.Unprotect(File.ReadAllBytes(StyleFile),null,DataProtectionScope.CurrentUser));
     learnPreferences=raw[0]=='1';styleNote=raw.Substring(1);
   }catch{learnPreferences=false;status.Text="偏好读取失败";}
 }
 void SaveStyle(string text,bool learn){
   Directory.CreateDirectory(Data);
   var tmp=StyleFile+"."+Guid.NewGuid().ToString("N");
   File.WriteAllBytes(tmp,ProtectedData.Protect(Utf.GetBytes((learn?"1":"0")+text),null,DataProtectionScope.CurrentUser));
   if(File.Exists(StyleFile))File.Replace(tmp,StyleFile,null);else File.Move(tmp,StyleFile);
   styleNote=text;learnPreferences=learn;
 }
 void AddJournalBar(StackPanel panel){
   LoadStyle();
   var row=new DockPanel{Margin=new Thickness(0,0,0,6)};
   var toggle=new CheckBox{Content="临时寄信",VerticalAlignment=VerticalAlignment.Center,Foreground=Paint("#853D5C"),ToolTip="每封独立发送，不读写聊天记录和长期记忆。关闭后清除临时气泡。"};
   DockPanel.SetDock(toggle,Dock.Right);row.Children.Add(toggle);
   BeginCompanion(row);var button=Pill("♡  回忆与偏好","#853D5C","#FCE4ED",OpenJournal);
   button.HorizontalAlignment=HorizontalAlignment.Left;
   button.Padding=new Thickness(10,4,10,4);row.Children.Add(button);
   toggle.Click+=delegate{
     if(busy||decoding||listener!=null){toggle.IsChecked=temporary;status.Text="请先结束当前对话";return;}
     if(input.Text.Length!=0||attachment!=null){toggle.IsChecked=temporary;status.Text="请先清空输入和附件";return;}
     temporary=toggle.IsChecked==true;button.IsEnabled=!temporary;
     StopOutput();RefreshFeed();FocusInput();
   };
   IsVisibleChanged+=delegate{if(temporary&&!IsVisible)RefreshFeed();};
   panel.Children.Add(row);
 }
 static Button JournalButton(string caption,Action click){
   var b=new Button{Content=caption,Background=Paint("#FFEAF2"),BorderBrush=Paint("#EDB5CA"),Foreground=Paint("#853D5C"),Padding=new Thickness(13,6,13,6),Margin=new Thickness(0,5,6,5)};
   b.Click+=delegate{click();};return b;
 }
 static TextBox JournalText(int limit,double height){
   return new TextBox{MaxLength=limit,Height=height,Padding=new Thickness(7),Margin=new Thickness(0,6,0,6),TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,BorderBrush=Paint("#EAC1CC"),Foreground=Paint("#4C2B40")};
 }
 void OpenJournal(){
   if(busy||temporary||decoding||listener!=null){status.Text="请先结束当前对话";return;}
   var source=memory;
   var win=new Window{Owner=this,Title="爱莉的回忆  ·  "+ChatService.Name,Background=Paint("#FFF7FA"),FontFamily=FontFamily,FontSize=14,Width=Math.Min(480,SystemParameters.WorkArea.Width),Height=Math.Min(600,SystemParameters.WorkArea.Height),WindowStartupLocation=WindowStartupLocation.CenterScreen,Topmost=true,ShowInTaskbar=false};
   var panel=new DockPanel{Margin=new Thickness(18)};
   win.Content=panel;
   var title=Label("回忆与偏好   /   "+ChatService.Name,19,"#853D5C");
   title.Margin=new Thickness(0,0,0,12);DockPanel.SetDock(title,Dock.Top);panel.Children.Add(title);
   var result=Label("仅管理当前服务的数据。",12,"#97516A");
   result.Margin=new Thickness(0,9,0,0);DockPanel.SetDock(result,Dock.Bottom);panel.Children.Add(result);
   var tabs=new TabControl{BorderBrush=Paint("#ECC6D4")};panel.Children.Add(tabs);
   Func<string,StackPanel> page=name=>{
     var body=new StackPanel{Margin=new Thickness(13)};
     tabs.Items.Add(new TabItem{Header=name,Padding=new Thickness(12,6,12,6),Content=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Content=body}});
     return body;
   };
   var facts=page("长期记忆");
   var history=page("近期来信");
   var style=page("说话偏好");
   tabs.SelectionChanged+=delegate{if(source!=memory)win.Close();};
   facts.Children.Add(Label("搜索或选中一条记忆修改。相关记忆可能随普通来信发送给当前服务。",13,"#97516A"));
   var query=JournalText(100,36);facts.Children.Add(query);
   var list=new ListBox{Height=163,BorderBrush=Paint("#EAC1CC")};facts.Children.Add(list);
   ScrollViewer.SetHorizontalScrollBarVisibility(list,ScrollBarVisibility.Disabled);
   var edit=JournalText(220,74);facts.Children.Add(edit);
   Action refresh=()=>{
     list.Items.Clear();edit.Clear();
     try{
       foreach(var f in source.Items.Where(v=>v.IndexOf(query.Text.Trim(),StringComparison.OrdinalIgnoreCase)>=0))
         list.Items.Add(new ListBoxItem{Tag=f,Content=Label(f,14,"#592D44"),Padding=new Thickness(5)});
       if(list.Items.Count==0)list.Items.Add(new ListBoxItem{IsEnabled=false,Content="暂无匹配，可以在下方填写新记忆"});
     }catch{result.Text="读取失败，原始记忆文件已保留。";}
   };
   query.TextChanged+=delegate{refresh();};
   Func<string> selected=()=>list.SelectedItem==null?null:(string)((ListBoxItem)list.SelectedItem).Tag;
   list.SelectionChanged+=delegate{edit.Text=selected()??"";};
   Action<bool> change=remove=>{
     var old=selected();
     if(source!=memory){win.Close();return;}
     if(remove&&(old==null||MessageBox.Show(win,"忘记选中的这条记忆？原聊天文字仍保留。","爱莉的回忆",MessageBoxButton.YesNo)!=MessageBoxResult.Yes))return;
     try{
       source.Change(old,remove?null:edit.Text);
       query.Clear();refresh();
       result.Text=remove?"已忘记这条记忆。":"已保存到当前服务的记忆。";
       if(old!=null){
         ForgetDays(old);contextFrom=messages.Count;
         try{SaveHistory();}catch{result.Text="记忆已更新，但历史上下文未能隔离。";}
       }
     }catch(ArgumentException ex){result.Text=ex.Message;}
     catch{result.Text="更新失败，请检查本机存储。";}
   };
   var actions=new WrapPanel();facts.Children.Add(actions);
   actions.Children.Add(JournalButton("新建",()=>{list.SelectedIndex=-1;edit.Clear();edit.Focus();}));
   actions.Children.Add(JournalButton("保存",()=>change(false)));
   actions.Children.Add(JournalButton("忘记所选",()=>change(true)));
   refresh();
   history.Children.Add(Label("搜索最近 12 轮普通对话。内容仅在本机筛选。",13,"#97516A"));
   var find=JournalText(120,36);history.Children.Add(find);
   var hits=new StackPanel();history.Children.Add(hits);
   Action search=()=>{
     hits.Children.Clear();
     for(int i=messages.Count-2;i>=0;i-=2){
       if((messages[i]+"\n"+messages[i+1]).IndexOf(find.Text.Trim(),StringComparison.OrdinalIgnoreCase)<0)continue;
       var item=Box("#FFF2F7",10,10);item.Margin=new Thickness(0,4,0,4);
       item.Child=Label("我  ·  "+messages[i]+"\n\n爱莉  ·  "+messages[i+1],14,"#592D44");hits.Children.Add(item);
     }
     if(hits.Children.Count==0)hits.Children.Add(Label("没有匹配的来信。",13,"#97516A"));
   };
   find.TextChanged+=delegate{search();};search();
   style.Children.Add(Label("希望爱莉怎么和你说话？比如「闲聊时轻松一点，讨论机械原理时先给结论，再解释公式」。",14,"#853D5C"));
   var note=JournalText(300,130);note.Text=styleNote;note.AcceptsReturn=true;style.Children.Add(note);
   var learn=new CheckBox{Content="自动记下称呼和简单喜好",IsChecked=learnPreferences,Margin=new Thickness(0,10,0,10)};style.Children.Add(learn);
   style.Children.Add(Label("说话偏好会随每封普通来信发送，请勿填写隐私或密钥。留空保存可恢复默认。关闭自动记忆后，仍可手动说「记住」。",13,"#97516A"));
   style.Children.Add(JournalButton("保存偏好",()=>{
     if(source!=memory){win.Close();return;}
     try{SaveStyle(note.Text.Trim(),learn.IsChecked==true);result.Text="偏好已保存，下封普通来信生效。";}
     catch{result.Text="偏好保存失败。";}
   }));
   win.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape)win.Close();};
   win.ShowDialog();
 }
}
