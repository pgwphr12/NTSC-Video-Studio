// GPL-3.0-or-later. Optional tape simulation after either CPU or GPU NTSC.
#include <algorithm>
#include <cmath>
#include <cstdint>
#include <vector>
#include <cstring>

struct Tape {
    int w,h;
    uint32_t seed;
    std::vector<unsigned char> source;
    Tape(int width,int height,uint32_t key):w(width),h(height),seed(key),source(size_t(width)*height*3){}
    uint32_t hash(uint32_t x) const { x+=seed+0x9e3779b9u;x^=x>>16;x*=0x7feb352du;x^=x>>15;x*=0x846ca68bu;return x^(x>>16); }
    double unit(uint32_t x) const { return (hash(x)&0xffffff)/16777216.0; }
    double drift(double t,uint32_t salt) const {
        auto i=uint32_t(std::floor(t));double a=t-std::floor(t);a=a*a*(3-2*a);
        return (unit(i+salt)*(1-a)+unit(i+1+salt)*a)*2-1;
    }
    // Independent random windows, not a frame-count lottery: timing survives FPS changes.
    double event(double t,double bucket,double probability,uint32_t salt) const {
        uint32_t i=uint32_t(t/bucket);if(unit(i*11+salt)>probability)return 0;
        double start=unit(i*11+salt+1)*bucket*.65,duration=.06+unit(i*11+salt+2)*bucket*.3;
        double p=(std::fmod(t,bucket)-start)/duration;
        return p>0&&p<1?std::sin(p*3.141592653589793):0;
    }
    void process(unsigned char* rgb,double t,int amount) {
        double strength=amount/100.0;std::memcpy(source.data(),rgb,source.size());
        uint32_t frame=uint32_t(std::floor(t*59.94+1e-7)),epoch=uint32_t(t/1.7);
        double track=event(t,1.7,.70,300),drop=event(t,.83,.48,700),head=event(t,2.3,.75,1100);
        int band=int(unit(epoch*13+401)*h),span=std::max(1,int(h*(.006+unit(epoch*13+402)*.08)));
        int dropY=int(unit(uint32_t(t/.83)*7+701)*h);
        int bottom=std::max(1,int(h*(.015+.045*unit(uint32_t(t/2.3)+1101))));
        double roll=event(t,4.1,.30,1500)*drift(t*1.6,1600)*h*.018*strength;
        double sway=drift(t*2.1,2100)*w*.0025*strength;
        double chroma=(1.0+2.5*unit(frame+2700))*w/640.0*strength;
        for(int y=0;y<h;y++) {
            uint32_t line=hash(frame*65537u+uint32_t(y));
            double shift=sway+drift(t*9+y*.009,2400)*w*.0013*strength;
            if(std::abs(y-band)<span)shift+=track*w*.025*strength*(unit(line)-.35);
            if(y>=h-bottom)shift+=head*w*.04*strength*std::sin((y-h+bottom)*.7+t*25);
            int sy=std::max(0,std::min(h-1,y+int(roll))),dx=int(std::round(shift)),cs=int(std::round(chroma));
            auto sample=[&](int x,int c){return int(source[(size_t(sy)*w+std::max(0,std::min(w-1,x)))*3+c]);};
            bool stripe=std::abs(y-dropY)<std::max(1,h/180)&&drop>.05;
            for(int x=0;x<w;x++) {
                int sx=x+dx,r=sample(sx+cs,0),g=sample(sx,1),b=sample(sx-cs,2);
                int luma=(r*77+g*150+b*29)>>8;
                // Noise is correlated within short horizontal tape streaks.
                uint32_t n=hash(line+uint32_t(x/3)*31u);
                double noise=(int(n&31)-15)*.25*strength;
                if(stripe)noise+=(int((n>>8)&255)-90)*drop*strength;
                double fade=stripe?drop*.24*strength:0;
                int values[3]={r,g,b};size_t pos=(size_t(y)*w+x)*3;
                for(int c=0;c<3;c++)rgb[pos+c]=(unsigned char)std::max(0,std::min(255,int(values[c]+(luma-values[c])*.12*strength+noise-fade*values[c])));
            }
        }
    }
};
extern "C" __declspec(dllexport) void* __cdecl vhs_create(int w,int h,uint32_t seed) {
    if(w<1||h<1||int64_t(w)*h>40000000)return nullptr;
    try{return new Tape(w,h,seed);}catch(...){return nullptr;}
}
extern "C" __declspec(dllexport) int __cdecl vhs_process(void* handle,unsigned char* rgb,int bytes,double seconds,int strength) {
    auto* tape=static_cast<Tape*>(handle);
    if(!tape||!rgb||bytes<int64_t(tape->w)*tape->h*3||!std::isfinite(seconds)||seconds<0||seconds>100000000||strength<0||strength>100)return 0;
    if(strength)tape->process(rgb,seconds,strength);return 1;
}
extern "C" __declspec(dllexport) void __cdecl vhs_destroy(void* handle){delete static_cast<Tape*>(handle);}
