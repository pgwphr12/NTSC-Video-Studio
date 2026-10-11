using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
namespace NtscStudio {
    static class SettingsTests {
        static void Check(bool condition) { if(!condition)throw new Exception("Settings check failed"); }
        static object Field(MainForm form,string name) { return typeof(MainForm).GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(form); }
        [STAThread] static int Main() {
            string folder=Path.Combine(Path.GetTempPath(),"ntsc-settings-"+Guid.NewGuid().ToString("N")),path=Path.Combine(folder,"설정.json");
            try {
                var data=StudioPreferences.Load(path);Check(data.Resolution==2&&data.Sliders[7]==25);
                data.Preset=1;data.Resolution=8;data.Pattern=4;data.Sliders[7]=61;data.Sliders[4]=-22;
                data.OutputRate="60000/1001";data.OutputEdge=1920;data.OutputQuality=18;data.OutputEncoder="nvenc";
                Check(StudioPreferences.Save(path,data));
                using(var form=new MainForm(path)) {
                    Check(((ComboBox)Field(form,"resolution")).SelectedIndex==8);
                    Check(((TrackBar[])Field(form,"sliders"))[7].Value==61); // Preset must not overwrite custom values.
                    Check((string)Field(form,"outputRate")=="60000/1001");
                    ((TrackBar)Field(form,"strength")).Value=93;
                    var deadline=DateTime.UtcNow.AddMilliseconds(800);
                    while(DateTime.UtcNow<deadline) { Application.DoEvents();System.Threading.Thread.Sleep(10); }
                    Check(StudioPreferences.Load(path).Strength==93); // Automatic timer, no manual save call.
                }
                using(var form=new MainForm(path)) {
                    Check(((TrackBar)Field(form,"strength")).Value==93);
                    Check((int)Field(form,"outputQuality")==18);
                    Check((string)Field(form,"outputEncoder")=="nvenc");
                }
                File.WriteAllText(path,"{broken");Check(StudioPreferences.Load(path).Preset==4);
                File.WriteAllText(path,"{\"Resolution\":999,\"Strength\":-2,\"OutputRate\":\"NaN\",\"Sliders\":null,\"OutputQuality\":18}");
                var safe=StudioPreferences.Load(path);Check(safe.Resolution==2&&safe.Strength==80&&safe.OutputRate==null&&safe.Sliders.Length==10&&safe.OutputQuality==18);
                Check(!StudioPreferences.Save(folder,data));
                Console.WriteLine("Settings: restart, custom effects, export options, malformed/out-of-range recovery, failed write: PASS");return 0;
            } finally { if(File.Exists(path))File.Delete(path);if(Directory.Exists(folder))Directory.Delete(folder); }
        }
    }
}
