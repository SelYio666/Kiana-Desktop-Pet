using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

partial class Pet {
    static readonly int[] NapOptions={0,3,5,10,15};
    static readonly int[] BreakOptions={0,20,30,45,60};
    int napMinutes,breakMinutes;
    bool autoSleeping,chatBubbles,away;
    double nextCompanion,previousSample=-1,activeSeconds;
    Bubble balloon;
    double bubbleEnd;
    bool breakShowing;
    bool BubbleVisible { get { return balloon!=null && balloon.Visible; } }

    static readonly string[] PatLines={
        "嘿嘿，再摸一下？","等一下，头冠要歪啦！","唔……好舒服。","今天也辛苦啦，舰长。"
    };
    static readonly string[] WakeLines={
        "舰长，你回来啦！","我刚才梦到热腾腾的饭团了。","睡饱啦，出发！"
    };
    static readonly string[] WaveLines={
        "我在这儿呢！","舰长，今天也一起加油吧！","等忙完了，去吃点好吃的吧。","交给我吧！"
    };
    static readonly string[] RestLines={
        "舰长，起来走两步吧。","歇一会儿，喝口水吧！","看一眼窗外吧，我替你守着。"
    };
    string previousLine;
    string Pick(string[] lines){
        int i=rnd.Next(lines.Length);
        if(lines[i]==previousLine)i=(i+1)%lines.Length;
        previousLine=lines[i];
        return previousLine;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct LastInput {public uint size, tick;}
    [DllImport("user32.dll")]
    static extern bool GetLastInputInfo(ref LastInput info);

    static double SecondsIdle(){
        LastInput data=new LastInput{size=(uint)Marshal.SizeOf(typeof(LastInput))};
        if(!GetLastInputInfo(ref data))return -1;
        // GetLastInputInfo provides a session tick count only, not the input itself.
        uint elapsed=unchecked((uint)Environment.TickCount-data.tick);
        return elapsed>Int32.MaxValue?0:elapsed/1000.0;
    }

    void OpenCompanion(){OpenSettings();settings.ShowCompanion(true);}
    void SetNap(int minutes){
        napMinutes=minutes;
        if(autoSleeping)Rest(false);
    }
    void SetBreak(int minutes){
        breakMinutes=minutes;activeSeconds=0;previousSample=-1;away=false;
        if(breakShowing)DismissBubble();
    }
    void TickCompanion(){
        double now=Now;
        if(BubbleVisible && now>=bubbleEnd)DismissBubble();
        if(now<nextCompanion)return;
        nextCompanion=now+1;
        if(settings!=null && !settings.IsDisposed){settings.UpdateJournal();settings.UpdateReactions();}
        if(clockGreetings)GreetByTime(DateTime.Now);
        if(napMinutes==0 && breakMinutes==0 && !autoSleeping)return;
        double dt=previousSample<0?0:now-previousSample;
        previousSample=now;
        bool paused=quiet || !Visible || held || pendingTap || menu.Visible || manualHidden || hiddenForFullscreen;
        if(!paused){
            double idleFor=SecondsIdle();
            if(idleFor>=0)AdvanceCompanion(idleFor,dt);
        }
        if(settings!=null && !settings.IsDisposed)settings.UpdateCountdown();
    }

    void AdvanceCompanion(double idleFor,double dt){
        // Do not count suspension or timer stalls as time spent at the computer.
        away=idleFor>=120;
        if(dt>300 || idleFor>=300)activeSeconds=0;
        if(autoSleeping && idleFor<napMinutes*60){
            Rest(false);Respond(WakeLines);
        }
        if(sleep)return;
        if(napMinutes>0 && idleFor>=napMinutes*60 && !tossing && !drag && !held){
            Rest(true);autoSleeping=true;return;
        }
        if(breakMinutes==0 || away)return;
        if(dt>0 && dt<4)activeSeconds=Math.Min(activeSeconds+dt,breakMinutes*60);
        if(activeSeconds<breakMinutes*60 || idleFor>=20 || (pose!=0 && !DoingDaily) || flight>0 || Sliding || tossing || BubbleVisible)return;
        activeSeconds=0;
        Act(1,2.2,false);
        Say(Pick(RestLines),12,true);
    }

    void Respond(string[] lines){
        if(chatBubbles && !quiet && !breakShowing)Say(Pick(lines),4,false);
    }
    void DismissBubble(){
        if(balloon!=null){balloon.Dispose();balloon=null;}
        breakShowing=false;
    }
    void Say(string text,double seconds,bool reminder){
        if(!Visible || manualHidden || hiddenForFullscreen)return;
        DismissBubble();
        balloon=new Bubble();
        balloon.Present(this,text,reminder);
        bubbleEnd=Now+seconds;breakShowing=reminder;
    }

    void CheckCompanion(){
        string saved=Preferences();
        ReadPreferences("1,75,125,100,500,520,0,1,3,1,1,90,0,1,1");
        if(napMinutes!=0 || breakMinutes!=0 || chatBubbles)throw new Exception("1.4 migration");
        ReadPreferences(saved);
        SetNap(3);SetBreak(20);chatBubbles=true;
        string options=Preferences();
        ReadPreferences(saved);ReadPreferences(options);
        if(napMinutes!=3 || breakMinutes!=20 || !chatBubbles)throw new Exception("companion preferences");
        AdvanceCompanion(179,1);
        if(sleep)throw new Exception("early nap");
        AdvanceCompanion(180,1);
        if(!autoSleeping || !sleep)throw new Exception("automatic nap");
        AdvanceCompanion(0,1);
        if(sleep || autoSleeping)throw new Exception("automatic wake");
        Rest(true);AdvanceCompanion(0,1);
        if(!sleep || autoSleeping)throw new Exception("manual sleep");
        Rest(false);activeSeconds=100;
        AdvanceCompanion(120,1);
        if(activeSeconds!=100 || !away)throw new Exception("pause during absence");
        AdvanceCompanion(301,1);
        if(activeSeconds!=0)throw new Exception("reset on absence");
        SetNap(0);SetBreak(0);
        var bounds=new Rectangle(-1280,0,1280,720);
        foreach(string line in RestLines){
            using(var b=Bubble.Render(line,true,1.5f)){
                if(line==RestLines[2])b.Save("bubble-preview.png",ImageFormat.Png);
                var pt=Bubble.Place(bounds,-12,150,148,b.Size);
                if(!bounds.Contains(new Rectangle(pt,b.Size)))throw new Exception("bubble bounds");
            }
        }
        ReadPreferences(saved);ResetHome();
    }
    void CheckLiveCompanion(){
        SetQuiet(false);Rest(false);SetBreak(20);activeSeconds=1199;
        AdvanceCompanion(0,1);
        if(!BubbleVisible || !breakShowing || activeSeconds!=0 || pose!=1)
            throw new Exception("reminder did not fire");
        int flags=GetWindowLong(balloon.Handle,-20);
        if((flags & 0x08000020)!=0x08000020)throw new Exception("bubble intercepts clicks");
        bubbleEnd=Now-1;TickCompanion();
        if(BubbleVisible)throw new Exception("expired reminder");
        chatBubbles=true;PetHead();
        if(!BubbleVisible || breakShowing)throw new Exception("pat dialogue");
        SetManualHidden(true);
        if(BubbleVisible)throw new Exception("hidden pet dialogue");
        SetManualHidden(false);PetHead();
        if(!BubbleVisible)throw new Exception("restored pet dialogue");
        SetQuiet(true);PetHead();
        if(BubbleVisible)throw new Exception("quiet mode dialogue");
    }

    // A separate transparent, non-activating window keeps the bubble outside hit testing.
    sealed class Bubble : Form {
        protected override CreateParams CreateParams {
            get {var p=base.CreateParams;p.ExStyle|=0x80000|0x80|0x08000000|0x20;return p;}
        }
        protected override bool ShowWithoutActivation {get{return true;}}
        public Bubble(){
            ShowInTaskbar=false;FormBorderStyle=FormBorderStyle.None;
            AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.Manual;
        }

        public static Bitmap Render(string text,bool reminder,float scale){
            using(var font=new Font("Microsoft YaHei UI",15*scale,FontStyle.Regular,GraphicsUnit.Pixel)){
                int textWidth=TextRenderer.MeasureText(text,font,Size.Empty,TextFormatFlags.NoPadding).Width;
                int w=(int)Math.Ceiling(textWidth+65*scale),h=(int)Math.Ceiling(55*scale);
                var b=new Bitmap(w,h,PixelFormat.Format32bppPArgb);
                using(var g=Graphics.FromImage(b)){
                    g.SmoothingMode=SmoothingMode.AntiAlias;
                    g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                    g.ScaleTransform(scale,scale);
                    float width=w/scale-10;
                    using(var path=new GraphicsPath()){
                        path.AddArc(5,4,43,43,90,180);
                        path.AddArc(5+width-43,4,43,43,270,180);
                        path.CloseFigure();
                        using(var edge=new Pen(Color.FromArgb(222,207,247),1.2f))
                        using(var sh=new Pen(Color.FromArgb(24,61,21,111),5f)){
                            g.DrawPath(sh,path);g.FillPath(Brushes.White,path);g.DrawPath(edge,path);
                        }
                    }
                    using(var ink=new SolidBrush(Color.FromArgb(51,32,85)))
                    using(var violet=new SolidBrush(Color.FromArgb(115,73,186)))
                    using(var light=new SolidBrush(Color.FromArgb(240,232,255))){
                        g.FillEllipse(light,14,12,27,27);
                        if(reminder){
                            using(var pen=new Pen(violet,1.7f)){
                                g.DrawEllipse(pen,20,18,15,15);
                                g.DrawLines(pen,new PointF[]{new PointF(27.5f,20),new PointF(27.5f,26),new PointF(31,28)});
                            }
                        }else{
                            g.FillPolygon(violet,new PointF[]{new PointF(27,16),new PointF(30,23),
                                new PointF(37,25),new PointF(30,28),new PointF(27,35),new PointF(25,28),
                                new PointF(18,25),new PointF(25,23)});
                        }
                        g.ResetTransform();
                        using(var fmt=new StringFormat{LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap}){
                            g.DrawString(text,font,ink,new RectangleF(46*scale,4*scale,w-50*scale,43*scale),fmt);
                        }
                    }
                }
                return b;
            }
        }
        public static Point Place(Rectangle area,int x,int y,int height,Size size){
            int top=y-height-size.Height-6;
            if(top<area.Top)top=y+size.Height<=area.Bottom?y:y-height/2;
            return new Point(Bound(x-size.Width/2,area.Left,area.Right-size.Width),
                Bound(top,area.Top,area.Bottom-size.Height));
        }
        public void Present(Pet pet,string text,bool reminder){
            float dpi;
            using(var g=pet.CreateGraphics())dpi=g.DpiX/96f;
            using(var image=Render(text,reminder,dpi)){
                Point pos=Place(pet.area,pet.px,pet.py,pet.height,image.Size);
                Bounds=new Rectangle(pos,image.Size);TopMost=pet.TopMost;
                DrawLayer(Handle,image,pos,255);
                Show(pet);
            }
        }
    }
}
