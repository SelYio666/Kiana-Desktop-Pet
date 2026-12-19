using System;
using System.Drawing;
using System.Drawing.Imaging;

partial class Pet {
    const int CacheLimit=32*1024*1024;
    const double FadeTime=.14;
    readonly Bitmap[] frames=new Bitmap[107];
    Clip cachedClip;
    int cachedHeight, cachedForm=-1, cachedPose=-1, cacheBytes;
    bool borrowed;
    Bitmap previousFrame;
    double fadeEnd;

    void ClearFade(){
        if(previousFrame!=null)previousFrame.Dispose();
        previousFrame=null;
    }
    void ClearFrames(){
        ClearFade();
        if(frame!=null && !borrowed)frame.Dispose();
        frame=null;borrowed=false;
        for(int i=0;i<frames.Length;i++){
            if(frames[i]!=null)frames[i].Dispose();
            frames[i]=null;
        }
        cacheBytes=0;cachedClip=null;cachedForm=-1;
    }
    void PrepareFrame(){
        Clip clip=active;
        if(cachedClip!=clip || cachedHeight!=height || cachedForm!=form || cachedPose!=pose){
            bool blend=frame!=null && cachedForm==form && cachedHeight==height &&
                Visible && !held && !drag && !tossing && flight==0 && !eco &&
                !(cachedPose>=ReactionBase && Reacting) && !(cachedPose>=DailyBase && DoingDaily);
            Bitmap old=blend?(Bitmap)frame.Clone():null;
            ClearFrames();
            previousFrame=old;fadeEnd=Now+FadeTime;
            cachedClip=clip;cachedForm=form;cachedHeight=height;cachedPose=pose;
        }
        if(frame!=null && !borrowed)frame.Dispose();
        seq=clip==null?-1:IdleIndex();
        bool cache=clip!=null && seq<frames.Length && (ActionCode==0 || ActionCode==3);
        borrowed=cache && frames[seq]!=null;
        frame=borrowed?frames[seq]:Sprite();
        if(cache && !borrowed){
            int bytes=frame.Width*frame.Height*4;
            if(cacheBytes+bytes<=CacheLimit){
                cacheBytes+=bytes;frames[seq]=frame;borrowed=true;
            }
        }
    }
    static void DrawOpacity(Graphics g,Bitmap image,int x,int y,float opacity){
        using(var attr=new ImageAttributes()){
            attr.SetColorMatrix(new ColorMatrix{Matrix33=opacity});
            g.DrawImage(image,new Rectangle(x,y,image.Width,image.Height),
                0,0,image.Width,image.Height,GraphicsUnit.Pixel,attr);
        }
    }
    void BlendPose(Graphics g,double now){
        float t=(float)Math.Max(0,Math.Min(1,1-(fadeEnd-now)/FadeTime));
        g.Clear(Color.Transparent);
        DrawOpacity(g,previousFrame,(frame.Width-previousFrame.Width)/2,
            frame.Height-previousFrame.Height,1-t);
        DrawOpacity(g,frame,0,0,t);
    }
    bool surprised;
    void Surprise(){
        StopMotion();surprised=true;pose=2;start=Now;until=start+1.8;fxEnd=start+.95;Repaint();
    }
}
