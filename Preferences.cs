using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Linq;
using System.Web.Script.Serialization;
namespace NtscStudio {
    public sealed class StudioPreferences {
        public int Version=1;
        public int Preset=4,Resolution=2,Pattern=0,Strength=80,Renderer=0;
        public bool Scanlines=false,Vhs=false,AutoUpdate=true,Ntsc=true,Film=false;
        public double[] VhsTuning=new double[]{35,50,35,25,25,25,10,35,50,45,25,60,0};
        public int VhsTapeSpeed=1;public List<TapeTemplate> VhsTemplates=new List<TapeTemplate>();
        public bool AudioDegrade=false,AudioNoise=false;public int AudioQualityLoss=35,AudioNoiseLevel=35;
        public int VhsStrength=50,VhsBlur=35,FilmStrength=35;
        public int[] Sliders=new[]{0,0,0,0,5,0,0,25,30,20};
        public string OutputRate=null,OutputEncoder="cpu",LastFolder="";
        public int OutputEdge=0,OutputQuality=14,Width=1120,Height=880;
        public bool Maximized=false;
        public static string FilePath {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NTSC-Video-Studio","settings.json"); }
        }
        public static int Bounded(int value,int fallback,int min,int max) { return value>=min&&value<=max?value:fallback; }
        public void Validate() {
            VhsTuning=TapeTemplate.Normalize(VhsTuning);VhsTapeSpeed=Bounded(VhsTapeSpeed,1,0,2);
            if(VhsTemplates==null)VhsTemplates=new List<TapeTemplate>();
            VhsTemplates=VhsTemplates.Where(x=>x!=null&&x.Valid()).Take(32).ToList();
            AudioQualityLoss=Bounded(AudioQualityLoss,35,0,100);AudioNoiseLevel=Bounded(AudioNoiseLevel,35,0,100);
            VhsStrength=Bounded(VhsStrength,50,0,100);VhsBlur=Bounded(VhsBlur,35,0,100);FilmStrength=Bounded(FilmStrength,35,0,100);
            Preset=Bounded(Preset,4,0,4);Resolution=Bounded(Resolution,2,0,11);Pattern=Bounded(Pattern,0,0,10);
            Strength=Bounded(Strength,80,20,100);Renderer=Bounded(Renderer,0,0,1);
            if(Sliders==null||Sliders.Length!=10)Sliders=new[]{0,0,0,0,5,0,0,25,30,20};
            for(int i=0;i<Sliders.Length;i++)Sliders[i]=Bounded(Sliders[i],0,-100,100);
            string[] rates={null,"24000/1001","24/1","25/1","30000/1001","30/1","50/1","60000/1001","60/1","120/1"};
            if(Array.IndexOf(rates,OutputRate)<0)OutputRate=null;
            if(OutputEncoder!="cpu"&&OutputEncoder!="nvenc"&&OutputEncoder!="amf")OutputEncoder="cpu";
            if(Array.IndexOf(new[]{0,854,1280,1920,2560,3840},OutputEdge)<0)OutputEdge=0;
            if(Array.IndexOf(new[]{10,14,18,23},OutputQuality)<0)OutputQuality=14;
            Width=Bounded(Width,1120,1000,8192);Height=Bounded(Height,880,850,8192);
            if(LastFolder==null)LastFolder="";
        }
        public static StudioPreferences Load(string path) {
            try {
                if(!File.Exists(path)||new FileInfo(path).Length>65536)return new StudioPreferences();
                var data=new JavaScriptSerializer().Deserialize<StudioPreferences>(File.ReadAllText(path,Encoding.UTF8));
                if(data==null||data.Version!=1)return new StudioPreferences();
                data.Validate();return data;
            } catch { return new StudioPreferences(); }
        }
        public static bool Save(string path,StudioPreferences data) {
            string temporary=path+".tmp."+System.Diagnostics.Process.GetCurrentProcess().Id;
            try {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(temporary,new JavaScriptSerializer().Serialize(data),Encoding.UTF8);
                if(File.Exists(path))File.Replace(temporary,path,null);else File.Move(temporary,path);
                return true;
            } catch { try{if(File.Exists(temporary))File.Delete(temporary);}catch{}return false; }
        }
    }
}
