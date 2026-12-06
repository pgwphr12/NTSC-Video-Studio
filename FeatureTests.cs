// GPL-3.0-or-later. No live user preferences, no GUI popups or downloaded execution.
using System;
using System.IO;
using System.Drawing;
using System.Linq;
namespace NtscStudio {
    static class FeatureTests {
        static void Check(bool value,[System.Runtime.CompilerServices.CallerLineNumber] int line=0){if(!value)throw new Exception("Feature assertion at line "+line);}
        static void Reject(string json){bool rejected=false;try{UpdateChecker.ParseLatest(json);}catch{rejected=true;}Check(rejected);}
        static int Main(string[] args) {try{return Run(args);}catch(Exception ex){Console.WriteLine(ex.GetType().FullName);Console.WriteLine(ex.Message);Console.WriteLine(ex.StackTrace);return 1;}}
        static int Run(string[] args) {
            Check(UpdateChecker.ParseVersion("V0.0.5")<UpdateChecker.ParseVersion(UpdateChecker.Current));
            Check(UpdateChecker.ParseVersion("0.0.10")>UpdateChecker.ParseVersion("0.0.9"));
            Check(UpdateChecker.ParseVersion("0.0.6.1")>UpdateChecker.ParseVersion("0.0.6"));
            Check(UpdateChecker.ParseVersion("v0.0.6-beta1")==null);
            Check(UpdateChecker.ParseLatest("{\"tag_name\":\"V0.0.5\",\"draft\":false,\"prerelease\":false}")=="V0.0.5");
            Reject("{\"tag_name\":\"0.0.7\",\"prerelease\":true}");Reject("{\"tag_name\":\"0.0.7\",\"draft\":true}");
            Reject("{broken");Reject("{}");Reject("{\"tag_name\":\"https://invalid.example/\"}");
            string path=Path.Combine(Path.GetTempPath(),"ntsc-feature-"+Guid.NewGuid().ToString("N"),"settings.json");
            try {
                var prefs=new StudioPreferences {Vhs=true,VhsStrength=79,VhsBlur=61,Ntsc=false,Film=true,FilmStrength=24,AudioDegrade=true,AudioNoise=true,AudioQualityLoss=70,AudioNoiseLevel=22,AutoUpdate=false,OutputEncoder="amf",VhsTuning=new double[]{1,2,3,4,5,6,7,8,9}};
                prefs.VhsTemplates.Add(new TapeTemplate {Name="User VHS test",Speed=2,Strength=70,Blur=60,Tuning=TapeTemplate.Normalize(new double[]{1,2,3,4,5,6,7,8,9})});
                Check(StudioPreferences.Save(path,prefs));prefs=StudioPreferences.Load(path);
                Check(prefs.Vhs&&prefs.VhsStrength==79&&!prefs.AutoUpdate&&prefs.OutputEncoder=="amf");
                Check(prefs.VhsTemplates.Count==1&&prefs.VhsTemplates[0].Speed==2&&prefs.VhsTemplates[0].Tuning.Length==13);
                Check(!prefs.Ntsc&&prefs.Film&&prefs.FilmStrength==24&&prefs.VhsBlur==61&&prefs.AudioNoise&&prefs.AudioDegrade&&prefs.AudioQualityLoss==70&&prefs.AudioNoiseLevel==22&&prefs.VhsTuning[8]==9);
                File.WriteAllText(path,"{\"VhsStrength\":999,\"OutputEncoder\":\"bad\"}");
                prefs=StudioPreferences.Load(path);Check(prefs.VhsStrength==50&&prefs.OutputEncoder=="cpu");
            }finally{if(File.Exists(path))File.Delete(path);Directory.Delete(Path.GetDirectoryName(path));}
            var amf=Engine.VideoEncodingArgs(new Options {Encoder="amf",Quality=18},1280,720);
            Check(amf.Contains("h264_amf")&&amf.Contains("-qp_i 18")&&amf.Contains("-qp_p 18"));
            Check(Engine.VideoEncodingArgs(new Options {Encoder="nvenc"},1280,720).Contains("h264_nvenc"));
            if(args.Length>0&&args[0]=="--pipeline") {
                var builtIns=TapeTemplates.BuiltIns();Check(builtIns.Length==5);
                foreach(var item in builtIns){Check(item.Valid());Check(item.Tuning.Length==13);}
                byte[] input=new byte[319*180*3];for(int i=0;i<input.Length;i++)input[i]=(byte)(i*37%251);
                using(var filter=new NativeFilter(319,180,new Options {Ntsc=false,UseGpu=true})) {
                    Check(filter.Width==319&&filter.Height==180);Check(filter.Apply(input,0).SequenceEqual(input));
                }
                foreach(var option in new[]{new Options {Ntsc=false,Vhs=true,VhsSeed=123},new Options {Ntsc=false,Film=true,VhsSeed=123},new Options {Ntsc=true,Vhs=true,Film=true,VhsSeed=123}}) {
                    using(var filter=new NativeFilter(319,180,option)){Check(!filter.Apply(input,0).SequenceEqual(input));}
                }
                var hashes=new System.Collections.Generic.HashSet<string>();
                foreach(var item in builtIns){var option=new Options {Ntsc=false,VhsSeed=123};item.Apply(option);using(var filter=new NativeFilter(319,180,option))hashes.Add(Convert.ToBase64String(filter.Apply(input,0)));}Check(hashes.Count==5);
                Console.WriteLine("Five distinct VHS templates and user-template preferences: PASS");
                var duration=Engine.RangeDuration(new VideoInfo {Duration=10},new Options {ExportStart=2.25,ExportEnd=7.5});Check(duration==5.25);
                foreach(var option in new[]{new Options {ExportStart=-1},new Options {ExportStart=4,ExportEnd=3},new Options {ExportEnd=20},new Options {ExportStart=double.NaN}}) {
                    bool rejected=false;try{Engine.RangeDuration(new VideoInfo {Duration=10},option);}catch{rejected=true;}Check(rejected);
                }
                Console.WriteLine("Exact NTSC bypass; standalone VHS/film; combined effects; range guards: PASS");
            }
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
