// GPL-3.0-or-later. No live user preferences, no GUI popups or downloaded execution.
using System;
using System.IO;
using System.Drawing;
using System.Linq;
namespace NtscStudio {
    static class FeatureTests {
        static void Check(bool value){if(!value)throw new Exception("0.0.6 feature assertion failed");}
        static void Reject(string json){bool rejected=false;try{UpdateChecker.ParseLatest(json);}catch{rejected=true;}Check(rejected);}
        static int Main(string[] args) {
            Check(UpdateChecker.ParseVersion("V0.0.5")<UpdateChecker.ParseVersion(UpdateChecker.Current));
            Check(UpdateChecker.ParseVersion("0.0.10")>UpdateChecker.ParseVersion("0.0.9"));
            Check(UpdateChecker.ParseVersion("0.0.6.1")>UpdateChecker.ParseVersion("0.0.6"));
            Check(UpdateChecker.ParseVersion("v0.0.6-beta1")==null);
            Check(UpdateChecker.ParseLatest("{\"tag_name\":\"V0.0.5\",\"draft\":false,\"prerelease\":false}")=="V0.0.5");
            Reject("{\"tag_name\":\"0.0.7\",\"prerelease\":true}");Reject("{\"tag_name\":\"0.0.7\",\"draft\":true}");
            Reject("{broken");Reject("{}");Reject("{\"tag_name\":\"https://invalid.example/\"}");
            string path=Path.Combine(Path.GetTempPath(),"ntsc-feature-"+Guid.NewGuid().ToString("N"),"settings.json");
            try {
                var prefs=new StudioPreferences {Vhs=true,VhsStrength=79,AutoUpdate=false,OutputEncoder="amf"};
                Check(StudioPreferences.Save(path,prefs));prefs=StudioPreferences.Load(path);
                Check(prefs.Vhs&&prefs.VhsStrength==79&&!prefs.AutoUpdate&&prefs.OutputEncoder=="amf");
                File.WriteAllText(path,"{\"VhsStrength\":999,\"OutputEncoder\":\"bad\"}");
                prefs=StudioPreferences.Load(path);Check(prefs.VhsStrength==50&&prefs.OutputEncoder=="cpu");
            }finally{if(File.Exists(path))File.Delete(path);Directory.Delete(Path.GetDirectoryName(path));}
            var amf=Engine.VideoEncodingArgs(new Options {Encoder="amf",Quality=18},1280,720);
            Check(amf.Contains("h264_amf")&&amf.Contains("-qp_i 18")&&amf.Contains("-qp_p 18"));
            Check(Engine.VideoEncodingArgs(new Options {Encoder="nvenc"},1280,720).Contains("h264_nvenc"));
            if(args.Length>0&&args[0]=="--preview") {
                var phases=new[]{new Bitmap(320,180),new Bitmap(320,180)};
                try {
                    for(int i=0;i<2;i++)using(var g=Graphics.FromImage(phases[i])){g.Clear(Color.Teal);g.FillRectangle(Brushes.Gold,80+i,0,100,180);}
                    using(var preview=new TapePreview(phases,123)) {
                        preview.Draw(0,.5,70);var before=(Bitmap)preview.Image.Clone();
                        try {
                            preview.Draw(0,3.8,70);bool changed=false;
                            for(int y=0;y<180;y+=3)for(int x=0;x<320;x+=3)changed|=before.GetPixel(x,y)!=preview.Image.GetPixel(x,y);
                            Check(changed);
                        }finally{before.Dispose();}
                        for(int i=0;i<120;i++)preview.Draw(i%2,i/60.0,50);
                    }
                }finally{foreach(var phase in phases)phase.Dispose();}
                Console.WriteLine("Continuous VHS preview bitmap refresh and disposal: PASS");
            }
            if(args.Length>0&&args[0]=="--live-update")Console.WriteLine("Live GitHub release via application checker: "+UpdateChecker.Latest().GetAwaiter().GetResult());
            Console.WriteLine("Stable update parsing/version comparison; VHS/AMF preferences; encoder selection: PASS");return 0;
        }
    }
}
