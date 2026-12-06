// GPL-3.0-or-later. Optional tape simulation after either CPU or GPU NTSC.
#include <algorithm>
#include <cmath>
#include <cstdint>
#include <vector>
#include <cstring>

struct Tape {
    int w,h;
    uint32_t seed;
    double tune[9]={35,50,35,25,25,25,10,35,50};
    std::vector<float> lum,iv,qv;
    Tape(int width,int height,uint32_t key):w(width),h(height),seed(key),lum(size_t(w)*h),iv(size_t(w)*h),qv(size_t(w)*h){}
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
    void blur(std::vector<float>& plane,double radius) {
        if(radius<.05)return;
        float a=float(1-std::exp(-1.0/radius));
        for(int y=0;y<h;y++) {
            float* row=plane.data()+size_t(y)*w;float v=row[0];
            for(int x=1;x<w;x++){v+=(row[x]-v)*a;row[x]=v;}
            v=row[w-1];for(int x=w-2;x>=0;x--){v+=(row[x]-v)*a;row[x]=v;}
        }
    }
    void process(unsigned char* rgb,double t,int amount,int softness) {
        double strength=amount/100.0,soft=softness/100.0,scale=w/720.0,eventTime=t*tune[7]/35;
        for(size_t p=0;p<lum.size();p++) {
            float r=rgb[p*3],g=rgb[p*3+1],b=rgb[p*3+2];
            lum[p]=.299f*r+.587f*g+.114f*b;
            iv[p]=.596f*r-.274f*g-.322f*b;qv[p]=.211f*r-.523f*g+.312f*b;
        }
        // Tape has much less horizontal chroma bandwidth than luma. No fake RGB outlines.
        blur(lum,soft*1.8*scale);blur(iv,(1.2+soft*5+strength*.6)*scale*tune[1]/50);blur(qv,(1.2+soft*5+strength*.6)*scale*tune[1]/50);
        uint32_t frame=uint32_t(std::floor(t*59.94+1e-7)),epoch=uint32_t(eventTime/6.7);
        double track=event(eventTime,6.7,.28,300),drop=event(eventTime,2.83,.30,700),head=event(eventTime,4.3,.65,1100);
        int band=int(unit(epoch*13+401)*h),span=std::max(1,int(h*(.003+unit(epoch*13+402)*.012)));
        uint32_t de=uint32_t(eventTime/2.83);
        int dropY=int(unit(de*7+701)*h),dropX=int(unit(de*7+703)*w),dropLength=std::max(1,int((.02+unit(de*7+704)*.16)*w));
        int bottom=std::max(1,int(h*(.004+.009*unit(uint32_t(eventTime/4.3)+1101))));
        double roll=event(eventTime,13.1,.16,1500)*drift(t*1.6,1600)*h*.002*strength*tune[6]/50;
        double sway=drift(t*.8,2100)*.65*scale*strength*tune[2]/50;
        double lag=(.65+.3*drift(t*.4,2700))*scale*strength*tune[1]/50;
        auto sample=[&](const std::vector<float>& plane,int y,double x) {
            x=std::max(0.0,std::min(double(w-1),x));int a=int(x),b=std::min(w-1,a+1);float f=float(x-a);
            return plane[size_t(y)*w+a]*(1-f)+plane[size_t(y)*w+b]*f;
        };
        for(int y=0;y<h;y++) {
            uint32_t line=hash(frame*65537u+uint32_t(y));
            // Coherent subpixel time-base variation, not independent jagged line offsets.
            double shift=sway+drift(t*3+y*.003,2400)*.35*scale*strength*tune[2]/50;
            double envelope=std::max(0.0,1.0-std::abs(y-band)/double(span));
            shift+=track*envelope*scale*4*strength*tune[3]/50;
            if(y>=h-bottom){double p=(y-h+bottom)/double(bottom);shift+=head*scale*4*strength*p*p*tune[5]/50;}
            int sy=std::max(0,std::min(h-1,y+int(std::round(roll))));
            bool stripe=std::abs(y-dropY)<std::max(1,h/480)&&drop>.05;
            float rowNoise=float((unit(line)-.5)*.7*strength*tune[0]/50);
            for(int x=0;x<w;x++) {
                float l=sample(lum,sy,x+shift),i=sample(iv,sy,x+shift-lag),q=sample(qv,sy,x+shift-lag);
                uint32_t n=hash(line+uint32_t(x)*31u);
                float grain=float((int(n&255)+int((n>>8)&255)-255)*(.010*strength*tune[0]/50));
                l+=grain+rowNoise;
                if(stripe&&x>=dropX&&x<dropX+dropLength)l+=float(drop*strength*tune[4]/50*(15+((n>>16)&31)));
                float sat=float(tune[8]/50);i*=sat;q*=sat;
                float values[3]={l+.956f*i+.621f*q,l-.272f*i-.647f*q,l-1.106f*i+1.703f*q};
                size_t pos=(size_t(y)*w+x)*3;
                for(int c=0;c<3;c++)rgb[pos+c]=(unsigned char)std::max(0,std::min(255,int(std::round(values[c]))));
            }
        }
    }
    void film(unsigned char* rgb,double t,int amount) {
        double k=amount/100.0,scale=w/720.0;
        auto* src=reinterpret_cast<unsigned char*>(lum.data());std::memcpy(src,rgb,size_t(w)*h*3);
        double dx=drift(t*2.8,5100)*.65*scale*k,dy=drift(t*2.1,5200)*.45*h/480.0*k;
        for(int y=0;y<h;y++)for(int x=0;x<w;x++) {
            double sx=std::max(0.0,std::min(double(w-1),x+dx)),sy=std::max(0.0,std::min(double(h-1),y+dy));
            int x0=int(sx),x1=std::min(w-1,x0+1),y0=int(sy),y1=std::min(h-1,y0+1);double fx=sx-x0,fy=sy-y0;
            for(int c=0;c<3;c++) {
                double a=src[(size_t(y0)*w+x0)*3+c]*(1-fx)+src[(size_t(y0)*w+x1)*3+c]*fx;
                double b=src[(size_t(y1)*w+x0)*3+c]*(1-fx)+src[(size_t(y1)*w+x1)*3+c]*fx;
                rgb[(size_t(y)*w+x)*3+c]=(unsigned char)std::round(a*(1-fy)+b*fy);
            }
        }
        uint32_t epoch=uint32_t(t*12);int count=2+int(15*k);
        for(int n=0;n<count;n++) {
            uint32_t key=epoch*97+uint32_t(n)*13+5600;
            double cx=unit(key)*w,cy=unit(key+1)*h,radius=std::max(.55,(.5+unit(key+2)*1.3)*scale);
            int tone=unit(key+3)<.5?8:245;double opacity=(.4+.5*unit(key+4))*k;
            for(int y=std::max(0,int(cy-radius-1));y<std::min(h,int(cy+radius+2));y++)for(int x=std::max(0,int(cx-radius-1));x<std::min(w,int(cx+radius+2));x++) {
                double distance=std::sqrt((x-cx)*(x-cx)+(y-cy)*(y-cy));double a=std::max(0.0,std::min(1.0,radius+.5-distance))*opacity;
                for(int c=0;c<3;c++){auto& v=rgb[(size_t(y)*w+x)*3+c];v=(unsigned char)std::round(v*(1-a)+tone*a);}
            }
        }
        double scratch=event(t,2.7,.48,6100)*k;
        if(scratch>.01) {
            uint32_t e=uint32_t(t/2.7);int x=int(unit(e*11+6200)*w),y0=int(unit(e*11+6201)*h),length=std::max(2,int((.06+unit(e*11+6202)*.5)*h));
            int tone=unit(e*11+6203)<.5?0:255;
            for(int y=y0;y<std::min(h,y0+length);y++)for(int c=0;c<3;c++){auto& v=rgb[(size_t(y)*w+x)*3+c];v=(unsigned char)std::round(v*(1-scratch*.55)+tone*scratch*.55);}
        }
    }

};
extern "C" __declspec(dllexport) void* __cdecl vhs_create(int w,int h,uint32_t seed) {
    if(w<1||h<1||int64_t(w)*h>40000000)return nullptr;
    try{return new Tape(w,h,seed);}catch(...){return nullptr;}
}
extern "C" __declspec(dllexport) int __cdecl vhs_process_ex(void* handle,unsigned char* rgb,int bytes,double seconds,int strength,int blur) {
    auto* tape=static_cast<Tape*>(handle);
    if(!tape||!rgb||bytes<int64_t(tape->w)*tape->h*3||!std::isfinite(seconds)||seconds<0||seconds>10000000||strength<0||strength>100||blur<0||blur>100)return 0;
    bool tuned=tape->tune[8]!=50;for(int i=0;i<8;i++)tuned|=tape->tune[i]>0;
    if((strength&&tuned)||blur)tape->process(rgb,seconds,strength,blur);return 1;
}
extern "C" __declspec(dllexport) int __cdecl vhs_process(void* handle,unsigned char* rgb,int bytes,double seconds,int strength) {
    return vhs_process_ex(handle,rgb,bytes,seconds,strength,0);
}
extern "C" __declspec(dllexport) void __cdecl vhs_destroy(void* handle){delete static_cast<Tape*>(handle);}

extern "C" __declspec(dllexport) int __cdecl film_process(void* handle,unsigned char* rgb,int bytes,double seconds,int strength) {
    auto* tape=static_cast<Tape*>(handle);
    if(!tape||!rgb||bytes<int64_t(tape->w)*tape->h*3||!std::isfinite(seconds)||seconds<0||seconds>10000000||strength<0||strength>100)return 0;
    if(strength)tape->film(rgb,seconds,strength);return 1;
}

extern "C" __declspec(dllexport) int __cdecl vhs_configure(void* handle,const double* values,int count) {
    auto* tape=static_cast<Tape*>(handle);if(!tape||!values||count!=9)return 0;
    for(int i=0;i<9;i++)if(!std::isfinite(values[i])||values[i]<0||values[i]>100)return 0;
    for(int i=0;i<9;i++)tape->tune[i]=values[i];return 1;
}
