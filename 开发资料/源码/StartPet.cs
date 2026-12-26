using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

internal static class StartPet {
 [STAThread] static int Main(){
   var dir=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"ElysiaVoice","ElysiaBuddy");
   var exe=Path.Combine(dir,"ElysiaChat.exe");
   try{
     if(!File.Exists(exe))throw new FileNotFoundException("请将“启动爱莉.exe”和 ElysiaVoice 文件夹放在一起。");
     using(var child=Process.Start(new ProcessStartInfo(exe){UseShellExecute=false,WorkingDirectory=dir})){
       return child==null?1:0;
     }
   }catch(Exception e){
     MessageBox.Show("无法启动桌宠。"+Environment.NewLine+e.Message,"爱莉的信箱",MessageBoxButtons.OK,MessageBoxIcon.Information);return 1;
   }
 }
}
