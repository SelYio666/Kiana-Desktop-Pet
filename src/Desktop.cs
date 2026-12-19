using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

partial class Pet {
    bool folded,throughBeforeFold,bottomRoam,crystals=true;
    double slideTime,slideLength,lastSlideTick,crystalEnd;
    const double CrystalDuration=.76;
    bool Sliding {get{return slideLength>0;}}
    bool Sparkling {get{return crystals && !eco && !quiet && Now<crystalEnd;}}

    void ReadDesktop(int[] n){
        crystals=n.Length<25 || n[23]==1;
        bottomRoam=n.Length>=25 && n[24]==1;
        if(bottomRoam)roam=false;
    }
    void SetCrystals(bool on){
        crystals=on;
        if(!on)crystalEnd=0;
        else if(Visible && !sleep && !folded && !eco && !quiet)crystalEnd=Now+CrystalDuration;
        Repaint();
    }
    void SetBottomRoam(bool on){
        bottomRoam=on;
        if(on){
            roam=false;DismissBubble();
            if(!quiet && !sleep && Visible)Slide();
            else DockPet();
        }else slideLength=0;
        Repaint();SyncPanel();
    }
    void ToggleFlightRoam(){
        roam=!roam;
        if(roam && bottomRoam)SetBottomRoam(false);
        if(!roam && flight>0){StopMotion();Repaint();}
    }
    void DockPet(){
        DismissBubble();if(!sleep)StopMotion();
        py=area.Bottom;Repaint();
    }
    void Slide(){
        if(sleep || folded)return;
        DockPet();
        int lo=area.Left+Half,hi=area.Right-Half;
        if(hi<=lo)return;
        fromX=px;
        int distance=rnd.Next(175,381);
        int sign=px-lo<distance?1:hi-px<distance?-1:rnd.Next(2)==0?-1:1;
        toX=Bound(px+sign*distance,lo,hi);
        if(toX==fromX)toX=fromX==hi?lo:hi;
        slideTime=0;slideLength=Math.Max(1,Math.Abs(toX-fromX)/98.0);
        lastSlideTick=Now;timer.Interval=25;
    }
    void StepSlide(double now,Point pointer){
        double dt=Math.Min(.1,Math.Max(0,now-lastSlideTick));lastSlideTick=now;
        var hit=new Rectangle(px-Half-18,py-height-16,2*Half+36,height+32);
        if(!through && hit.Contains(pointer))return;
        slideTime+=dt;
        double t=Math.Min(1,slideTime/slideLength);
        px=fromX+(int)Math.Round((toX-fromX)*(.5-.5*Math.Cos(t*Math.PI)));
        py=area.Bottom;
        if(t>=1){slideLength=0;next=now+9+rnd.Next(9);}
    }

    // Keep the pet's real anchor intact. The compact window stays wholly on this monitor.
    static Point TabAnchor(Rectangle bounds,int x,int y,int h,Size size){
        return new Point(x-bounds.Left<bounds.Width/2?bounds.Left:bounds.Right-size.Width,
            Bound(y-(h+size.Height)/2,bounds.Top,bounds.Bottom-size.Height));
    }
    Bitmap EdgeTab(bool left,float dpi){
        int w=(int)Math.Round(72*dpi),h=(int)Math.Round(62*dpi);
        var b=new Bitmap(w,h,PixelFormat.Format32bppPArgb);
        using(var g=Graphics.FromImage(b)){
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.ScaleTransform(dpi,dpi);
            int cx=left?40:32;
            using(var path=new GraphicsPath()){
                path.AddArc(cx-29,2,58,58,left?-90:90,180);
                path.AddLine(left?-2:74,left?60:2,left?-2:74,left?2:60);
                path.CloseFigure();
                using(var fill=new LinearGradientBrush(new Point(0,1),new Point(0,61),
                    Color.FromArgb(253,249,255),Color.FromArgb(222,201,255)))
                using(var pen=new Pen(Color.FromArgb(143,94,206),1.6f)){
                    g.FillPath(fill,path);g.DrawPath(pen,path);
                }
            }
            using(var circle=new GraphicsPath()){
                circle.AddEllipse(cx-26,5,52,52);
                var old=g.Save();g.SetClip(circle);
                g.DrawImage(art[0][0],new Rectangle(cx-31,5,62,83));
                g.Restore(old);
            }
            int x=left?6:66,dir=left?1:-1;
            using(var p=new Pen(Color.FromArgb(105,65,176),2.4f)){
                p.LineJoin=LineJoin.Round;
                g.DrawLines(p,new Point[]{new Point(x,25),new Point(x+dir*5,31),new Point(x,37)});
            }
        }
        return b;
    }
    void DrawTab(){
        float scale;using(var g=CreateGraphics())scale=g.DpiX/96f;
        using(var tab=EdgeTab(px-area.Left<area.Width/2,scale)){
            Point pos=TabAnchor(area,px,py,height,tab.Size);
            Bounds=new Rectangle(pos,tab.Size);
            DrawLayer(Handle,tab,pos,255);
        }
    }
    void Fold(){
        if(folded || !Visible || held)return;
        if(settings!=null)settings.Close();
        DismissBubble();pendingTap=false;
        if(!sleep)StopMotion();
        throughBeforeFold=through;SetThrough(false);
        folded=true;previousSample=-1;ClearFrames();DrawTab();timer.Interval=350;
    }
    void ExpandPet(){
        if(!folded)return;
        folded=false;next=Now+10;previousSample=-1;
        if(throughBeforeFold)SetThrough(true);
        if(manualHidden)SetManualHidden(false);
        ResizePet();Repaint();timer.Interval=FrameInterval();
    }

    static void Facet(Graphics g,float x,float y,float r,double angle,float fade){
        var state=g.Save();
        g.TranslateTransform(x,y);g.RotateTransform((float)angle);
        PointF top=new PointF(0,-r),right=new PointF(r*.51f,0),
            lower=new PointF(0,r),left=new PointF(-r*.51f,0);
        int a=Bound((int)(fade*252),0,255);
        using(var glow=new SolidBrush(Color.FromArgb(a/5,214,141,255)))
        using(var light=new SolidBrush(Color.FromArgb(a,245,228,255)))
        using(var dark=new SolidBrush(Color.FromArgb(a,145,69,231)))
        using(var rim=new Pen(Color.FromArgb(a,255,249,255),1.3f)){
            g.FillEllipse(glow,-r,-r,2*r,2*r);
            g.FillPolygon(dark,new[]{top,right,lower,left});
            g.FillPolygon(light,new[]{top,left,lower,new PointF(0,-r*.17f)});
            g.DrawPolygon(rim,new[]{top,right,lower,left});
        }
        g.Restore(state);
    }
    void DrawCrystals(Graphics g,double t){
        g.SmoothingMode=SmoothingMode.AntiAlias;
        float w=frame.Width,h=frame.Height;
        float s=Math.Min(1.55f,Math.Max(.7f,height/205f));
        for(int i=0;i<14;i++){
            double u=(t-(i%4)*.042)/.87;
            if(u<=0 || u>=1)continue;
            double a=(i/2+.45)/7*Math.PI;
            double side=i%2==0?1:-1;
            float x=(float)(w*.5+side*w*(.11+.29*Math.Sin(a))*(.55+.45*Math.Sqrt(u)));
            float y=(float)(h*(.54+.365*Math.Cos(a)+.105*(1-2*u)));
            float f=(float)Math.Sin(u*Math.PI);
            float radius=s*(i%3==0?12:7)*f;
            Facet(g,x,y,radius,side*(45-90*u),f);
            if(i%3==0){
                using(var pen=new Pen(Color.FromArgb((int)(215*f),255,252,255),1.5f*s)){
                    g.DrawLine(pen,x-radius,y,x+radius,y);
                    g.DrawLine(pen,x,y-radius*1.5f,x,y+radius*1.5f);
                }
            }
        }
    }
    void CheckDesktop(){
        string saved=Preferences();
        ReadPreferences("0,100,100,100,250,350,0,1,5,1,1,100,0,0,0,0,0,0,22,1,0,-1,0");
        if(!crystals || bottomRoam || points!=22)throw new Exception("1.7 settings");
        SetCrystals(false);SetBottomRoam(true);
        string custom=Preferences();ReadPreferences(saved);ReadPreferences(custom);
        if(crystals || !bottomRoam || roam)throw new Exception("desktop options");
        var bounds=new Rectangle(-1600,-360,1600,900);
        using(var tabs=new Bitmap(380,124))
        using(var canvas=Graphics.FromImage(tabs)){
            canvas.Clear(Color.FromArgb(42,35,65));
            foreach(bool left in new[]{true,false})using(var tab=EdgeTab(left,1.5f)){
                Point anchor=TabAnchor(bounds,left?-1550:-100,left?-355:550,180,tab.Size);
                if(!bounds.Contains(new Rectangle(anchor,tab.Size)))throw new Exception("edge bounds");
                canvas.DrawImageUnscaled(tab,left?0:tabs.Width-tab.Width,15);
            }
            tabs.Save("edge-tabs.png",ImageFormat.Png);
        }
        ReadPreferences(saved);ResetHome();
        using(var preview=new Bitmap(1020,440))
        using(var g=Graphics.FromImage(preview)){
            g.Clear(Color.FromArgb(42,35,65));
            for(int j=0;j<3;j++){
                SetForm(j);Slide();
                if(!Sliding || py!=area.Bottom)throw new Exception("glide start");
                StepSlide(lastSlideTick+.08,new Point(px,py-20));
                if(slideTime!=0)throw new Exception("glide hover");
                int goal=toX;
                for(int k=0;k<100 && Sliding;k++){
                    StepSlide(lastSlideTick+.085,new Point(area.Left-50,area.Top));
                    if(px<area.Left+Half || px>area.Right-Half || py!=area.Bottom)
                        throw new Exception("glide bounds");
                }
                if(Sliding || px!=goal)throw new Exception("glide finish");
                Slide();SetQuiet(true);
                if(Sliding)throw new Exception("quiet glide");
                SetQuiet(false);Rest(true);Slide();
                if(Sliding || !sleep)throw new Exception("glide during sleep");
                Rest(false);
                using(var layer=(Bitmap)frame.Clone()){
                    using(var paint=Graphics.FromImage(layer))DrawCrystals(paint,.47);
                    double z=Math.Min(330.0/layer.Width,429.0/layer.Height);
                    int w=(int)(layer.Width*z),h=(int)(layer.Height*z);
                    g.DrawImage(layer,j*340+(340-w)/2,435-h,w,h);
                }
            }
            preview.Save("crystals.png",ImageFormat.Png);
        }
        ReadPreferences(saved);ResetHome();
    }
    void CheckLiveDesktop(){
        SetQuiet(false);SetForm(1);
        if(!Sparkling)throw new Exception("crystals missing");
        SetQuiet(true);if(Sparkling)throw new Exception("quiet crystals");
        SetQuiet(false);eco=true;SetForm(0);
        if(Sparkling)throw new Exception("eco crystals");
        eco=false;
        Rest(true);int x=px,y=py;SetThrough(true);Fold();
        if(!folded || !sleep || through || frame!=null || cacheBytes!=0 ||
            !area.Contains(Bounds))throw new Exception("compact state");
        TickPet();Populate();
        if(menu.Items.Count<3 || !folded)throw new Exception("compact menu");
        hideFullscreen=true;ApplyVisibility(true);ApplyVisibility(false);
        if(!folded || !Visible || !sleep)throw new Exception("compact fullscreen");
        ExpandPet();
        if(folded || !sleep || x!=px || y!=py || frame==null || !through)throw new Exception("edge restore");
        Rest(false);Fold();Recover();
        if(folded || !Visible || frame==null || through)throw new Exception("compact tray recovery");
        SetBottomRoam(true);
        if(!Sliding || roam)throw new Exception("auto glide");
        Point point=new Point(px,py-height/2);
        Press(point);Motion(new Point(px,point.Y-85));lastMove=Now-1;ReleasePet();
        if(bottomRoam || Sliding || py==area.Bottom)throw new Exception("undock drag");
        SetBottomRoam(true);ToggleFlightRoam();
        if(bottomRoam || Sliding || !roam)throw new Exception("conflicting movement");
    }
}
