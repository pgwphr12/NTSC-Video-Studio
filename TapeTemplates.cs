// GPL-3.0-or-later. Built-in looks and local user-created VHS templates.
using System;
namespace NtscStudio {
    public sealed class TapeTemplate {
        public string Name;
        public int Speed=1,Strength=55,Blur=45;
        public double[] Tuning;
        public static double[] Normalize(double[] values) {
            var defaults=new double[]{35,50,35,25,25,25,10,35,50,45,25,60,0};
            if(values!=null&&(values.Length==9||values.Length==13))Array.Copy(values,defaults,values.Length);
            for(int i=0;i<13;i++)if(double.IsNaN(defaults[i])||double.IsInfinity(defaults[i])||defaults[i]<0||defaults[i]>100)defaults[i]=i==8?50:0;
            return defaults;
        }
        public bool Valid() {
            if(string.IsNullOrWhiteSpace(Name)||Name.Length>64||Speed<0||Speed>2||Strength<0||Strength>100||Blur<0||Blur>100)return false;
            Tuning=Normalize(Tuning);return true;
        }
        public override string ToString(){return Name;}
        internal void Apply(Options options){options.Vhs=true;options.VhsStrength=Strength;options.VhsBlur=Blur;options.VhsTapeSpeed=Speed;options.VhsTuning=Normalize(Tuning);}
    }
    static class TapeTemplates {
        static TapeTemplate Make(string name,int speed,int strength,int blur,params double[] tuning){return new TapeTemplate {Name=name,Speed=speed,Strength=strength,Blur=blur,Tuning=tuning};}
        public static TapeTemplate[] BuiltIns(){return new[]{
            Make("깨끗한 테이프 · SP",0,32,22,18,45,25,8,12,28,4,30,50,25,20,40,8),
            Make("가정용 VHS · LP",1,58,48,38,70,55,38,40,58,18,48,47,58,38,72,22),
            Make("애니메이션 · 참고 영상 느낌",1,48,52,24,76,40,18,20,42,8,32,54,65,32,80,16),
            Make("오래된 테이프 · EP",2,76,68,62,85,72,65,70,78,38,70,43,78,48,85,36),
            Make("복사 테이프 · 번짐과 잔상",2,65,74,42,90,60,42,46,66,22,55,45,88,58,88,48)
        };}
        public static TapeTemplate Find(string key){var all=BuiltIns();string[] keys={"clean","home","animation","worn","dub"};int i=Array.IndexOf(keys,key);if(i<0)throw new Exception("VHS template must be clean, home, animation, worn or dub.");return all[i];}
    }
}
