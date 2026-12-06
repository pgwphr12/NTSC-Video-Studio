// GPL-3.0-or-later.
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
namespace NtscStudio {
    sealed class TapeEffect : IDisposable {
        [DllImport("ntsc.dll",CallingConvention=CallingConvention.Cdecl)] static extern IntPtr vhs_create(int w,int h,uint seed);
        [DllImport("ntsc.dll",CallingConvention=CallingConvention.Cdecl)] static extern int vhs_process_ex(IntPtr h,[In,Out] byte[] pixels,int bytes,double seconds,int strength,int blur);
        [DllImport("ntsc.dll",CallingConvention=CallingConvention.Cdecl)] static extern int film_process(IntPtr h,[In,Out] byte[] pixels,int bytes,double seconds,int strength);
        [DllImport("ntsc.dll",CallingConvention=CallingConvention.Cdecl)] static extern void vhs_destroy(IntPtr h);
        [DllImport("ntsc.dll",CallingConvention=CallingConvention.Cdecl)] static extern int vhs_configure(IntPtr h,[In] double[] values,int count);
        [DllImport("ntsc.dll",CallingConvention=CallingConvention.Cdecl)] static extern int vhs_tape_speed(IntPtr h,int speed);
        IntPtr handle;
        public TapeEffect(int w,int h,uint seed,double[] tuning=null,int speed=1) {
            NativeFilter.EnsureLoaded();handle=vhs_create(w,h,seed==0?BitConverter.ToUInt32(Guid.NewGuid().ToByteArray(),0):seed);
            if(handle==IntPtr.Zero)throw new Exception("VHS 효과를 초기화할 수 없습니다.");
            if(vhs_tape_speed(handle,speed)==0||(tuning!=null&&vhs_configure(handle,tuning,tuning.Length)==0)){Dispose();throw new Exception("VHS 세부 설정이 올바르지 않습니다.");}
        }
        public void Apply(byte[] pixels,double seconds,int strength,int blur=0,int film=0) {
            if(vhs_process_ex(handle,pixels,pixels.Length,seconds,strength,blur)==0||(film>0&&film_process(handle,pixels,pixels.Length,seconds,film)==0))throw new Exception("VHS 프레임을 처리할 수 없습니다.");
        }
        public void Dispose(){if(handle!=IntPtr.Zero){vhs_destroy(handle);handle=IntPtr.Zero;}}
    }
    // Cache two NTSC phase buffers; refresh one reusable bitmap, never stack effects.
    sealed class TapePreview : IDisposable {
        readonly byte[][] source=new byte[2][];
        readonly byte[] output,bgr;
        readonly TapeEffect effect;
        public readonly Bitmap Image;
        public TapePreview(Bitmap[] phases,uint seed,double[] tuning=null,int speed=1) {
            int w=phases[0].Width,h=phases[0].Height;
            output=new byte[w*h*3];bgr=new byte[output.Length];Image=new Bitmap(w,h,PixelFormat.Format24bppRgb);
            try {
                for(int i=0;i<2;i++) {
                    source[i]=new byte[output.Length];
                    var data=phases[i].LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format24bppRgb);
                    try {for(int y=0;y<h;y++) {
                        Marshal.Copy(IntPtr.Add(data.Scan0,y*data.Stride),bgr,y*w*3,w*3);
                        for(int x=0;x<w;x++){int p=(y*w+x)*3;source[i][p]=bgr[p+2];source[i][p+1]=bgr[p+1];source[i][p+2]=bgr[p];}
                    }}finally{phases[i].UnlockBits(data);}
                }
                effect=new TapeEffect(w,h,seed,tuning,speed);
            }catch{Image.Dispose();throw;}
        }
        public void Draw(int phase,double seconds,int strength,int blur=0,int film=0) {
            Buffer.BlockCopy(source[phase],0,output,0,output.Length);effect.Apply(output,seconds,strength,blur,film);
            for(int p=0;p<output.Length;p+=3){bgr[p]=output[p+2];bgr[p+1]=output[p+1];bgr[p+2]=output[p];}
            var data=Image.LockBits(new Rectangle(0,0,Image.Width,Image.Height),ImageLockMode.WriteOnly,PixelFormat.Format24bppRgb);
            try{for(int y=0;y<Image.Height;y++)Marshal.Copy(bgr,y*Image.Width*3,IntPtr.Add(data.Scan0,y*data.Stride),Image.Width*3);}finally{Image.UnlockBits(data);}
        }
        public void Dispose(){effect.Dispose();Image.Dispose();}
    }
}
