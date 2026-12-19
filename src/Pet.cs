using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

[assembly:AssemblyTitle("琪亚娜 · 终焉之律者")]
[assembly:AssemblyVersion("1.12.0.0")]

partial class Pet : Form {
    [StructLayout(LayoutKind.Sequential,Pack=1)] struct Blend { public byte op,flags,alpha,format; }
    [DllImport("user32.dll",SetLastError=true)] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dc,ref Point pos,ref Size sz,IntPtr src,ref Point off,int key,ref Blend blend,int flags);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr h);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h,int i);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h,int i,int val);
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    protected override CreateParams CreateParams {
        get { var p=base.CreateParams; p.ExStyle|=0x80000|0x80|0x08000000; return p; }
    }
    protected override bool ShowWithoutActivation {get{return true;}}
    static Stream Resource(string name){return Assembly.GetExecutingAssembly().GetManifestResourceStream(name);}
    static Bitmap Cut(Bitmap b,int x,int y,int w,int h) {
        var img=b.Clone(new Rectangle(x,y,w,h),PixelFormat.Format32bppArgb);
        var data=img.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadWrite,PixelFormat.Format32bppArgb);
        byte[] bytes=new byte[data.Stride*h];
        Marshal.Copy(data.Scan0,bytes,0,bytes.Length);
        for(int i=3;i<bytes.Length;i+=4) if(bytes[i]<16) bytes[i]=0;
        Marshal.Copy(bytes,0,data.Scan0,bytes.Length);
        img.UnlockBits(data);
        return img;
    }
    Bitmap[][] art=new Bitmap[3][];
    void LoadArt(){
        using(var b=new Bitmap(Resource("poses"))) art[0]=new Bitmap[]{
          Cut(b,96,8,368,492),Cut(b,573,12,382,490),Cut(b,1053,3,418,485),
          Cut(b,56,540,420,474),Cut(b,497,520,511,462),Cut(b,1083,508,392,506)};
        using(var b=new Bitmap(Resource("full"))) art[1]=new Bitmap[]{
          Cut(b,48,3,410,729),Cut(b,574,4,402,728),Cut(b,13,736,496,747),Cut(b,556,735,451,737)};
        using(var b=new Bitmap(Resource("desk"))) art[2]=new Bitmap[]{
          Cut(b,29,4,725,521),Cut(b,790,4,723,521),Cut(b,29,527,725,487),Cut(b,773,590,740,425)};
    }
    readonly int[] basis={192,370,176};
    readonly int[] perc={100,100,100};
    readonly string[] forms={"Q 版","全身","半身"};
    readonly Random rnd=new Random();
    readonly Timer timer=new Timer();
    readonly Stopwatch clock=Stopwatch.StartNew();
    readonly ContextMenuStrip menu=new ContextMenuStrip();
    readonly string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"KianaSimplePet");
    NotifyIcon tray;
    int form,pose,px,py,height,dir=1,taps;
    bool sleep,roam,through,held,drag,testing,petting,headHit;
    Point down,origin,lastTap;
    bool pendingTap,pendingHead;
    double tapDue;
    bool tossing,allowThrow=true;
    double vx,vy,ballX,ballY,lastStep;
    struct Sample {
        public Point p; public double time;
        public Sample(Point pt,double t){p=pt;time=t;}
    }
    readonly System.Collections.Generic.Queue<Sample> samples=new System.Collections.Generic.Queue<Sample>();
    void Track(Point p,double now){
        while(samples.Count>0 && now-samples.Peek().time>.115)samples.Dequeue();
        samples.Enqueue(new Sample(p,now));
    }
    bool TryToss(double now){
        if(!allowThrow || form==2 || samples.Count<2 || now-lastMove>.072)return false;
        var first=samples.Peek();
        double duration=Math.Max(.035,now-first.time);
        if(duration>.19)return false;
        vx=(lastPoint.X-first.p.X)/duration;vy=(lastPoint.Y-first.p.Y)/duration;
        double speed=Math.Sqrt(vx*vx+vy*vy);
        if(speed<620)return false;
        double k=Math.Min(.84,1950/speed);
        Toss(vx*k,vy*k);return true;
    }
    Point lastPoint;
    double lastMove;
    void Toss(double x,double y){
        StopMotion();tossing=true;ballX=px;ballY=py;vx=x;vy=y;
        lastStep=Now;pose=2;timer.Interval=15;Repaint();
    }
    void StepToss(double seconds){
        // Integrate at most 1/120 s at a time, even if a render frame is late.
        double left=area.Left+Half,right=area.Right-Half,top=area.Top+height+12,floor=area.Bottom;
        while(seconds>0 && tossing){
            double dt=Math.Min(seconds,1.0/120);seconds-=dt;
            vx*=Math.Exp(-.80*dt);
            ballX+=vx*dt;
            ballY+=vy*dt+960*dt*dt;vy+=1920*dt;
            if(ballX<left || ballX>right){
                ballX=Math.Min(right,Math.Max(left,ballX));vx*=-.62;
            }
            if(ballY<top){ballY=top;vy=Math.Abs(vy)*.46;}
            if(ballY>=floor){
                ballY=floor;
                if(vy>128){vy*=-.43;vx*=.78;}
                else{
                    vy=0;
                    vx=Math.Sign(vx)*Math.Max(0,Math.Abs(vx)-1650*dt);
                    if(Math.Abs(vx)<9)tossing=false;
                }
            }
        }
        px=(int)Math.Round(ballX);py=(int)Math.Round(ballY);
        if(!tossing)Act(form==0?5:1,1.15,true);
        else Position(false);
    }
    Rectangle area;
    double Now {get{return clock.Elapsed.TotalSeconds;}}
    double next,until,start,flight,fxEnd;
    int fromX,toX;

    Bitmap frame;
    string config {get{return Path.Combine(folder,"settings.txt");}}
    static int Bound(int v,int low,int high){return Math.Max(low,Math.Min(v,high));}
    void ReadPreferences(string text){
            var a=text.Split(',');
            if(a.Length<9)throw new InvalidDataException();
            var n=Array.ConvertAll(a,Int32.Parse);
            form=Bound(n[0],0,2);
            if(n.Length>=11){allowThrow=n[9]!=0;animated=n[10]!=0;}
            if(n.Length>=15){
                opacityPercent=Bound(n[11],25,100);
                quiet=n[12]!=0;hideFullscreen=n[13]!=0;eco=n[14]!=0;
            }
            napMinutes=n.Length>=18 && Array.IndexOf(NapOptions,n[15])>=0?n[15]:0;
            breakMinutes=n.Length>=18 && Array.IndexOf(BreakOptions,n[16])>=0?n[16]:0;
            chatBubbles=n.Length>=18 && n[17]==1;
            ReadBond(n);
            for(int i=0;i<3;i++)perc[i]=Bound(n[1+i],50,180);
            px=n[4]; py=n[5]; roam=n[6]>0; TopMost=n[7]>0;
            ReadDesktop(n);
            dailyRate=n.Length>25?Bound(n[25],0,2):1;
            area=Screen.FromPoint(new Point(px,py-1)).WorkingArea;
    }
    string settingsWarning;
    void Restore(){
        if(!File.Exists(config))return;
        try{ReadPreferences(File.ReadAllText(config));}
        catch{
            try{
                ReadPreferences(File.ReadAllText(config+".bak"));
                settingsWarning="设置文件无法读取，已从上一次备份恢复。";
            }catch{settingsWarning="无法读取设置，暂时使用默认值。";}
        }
    }
    string Preferences(){
        return String.Join(",",new int[]{form,perc[0],perc[1],perc[2],px,py,roam?1:0,
            TopMost?1:0,6,allowThrow?1:0,animated?1:0,opacityPercent,quiet?1:0,
            hideFullscreen?1:0,eco?1:0,napMinutes,breakMinutes,chatBubbles?1:0,
            points,bonding?1:0,clockGreetings?1:0,lastSlot,Now<moodEnd?mood:0,
            crystals?1:0,bottomRoam?1:0,dailyRate});
    }
    void Save(){
        if(testing)return;
        try{
            Directory.CreateDirectory(folder);
            File.WriteAllText(config+".tmp",Preferences());
            if(File.Exists(config))File.Replace(config+".tmp",config,config+".bak");
            else File.Move(config+".tmp",config);
        }catch{
            if(tray!=null)tray.ShowBalloonTip(4000,"未能保存设置","请检查本地设置目录权限和剩余空间。",ToolTipIcon.Warning);
        }
    }
    int Half { get { return (int)(height*(form==0?.50:form==1?.37:.85))+2; } }
    void Clamp(){
        px=Bound(px,area.Left+Half,area.Right-Half);
        py=form==2 || (bottomRoam && !held)?area.Bottom:Bound(py,area.Top+height+12,area.Bottom);
    }
    void ResizePet(){
        height=Math.Min((int)(basis[form]*perc[form]/100.0), Math.Min(area.Height-20,(int)(area.Width*.62)));
        Clamp();
    }
    void ResetHome(){
        area=Screen.PrimaryScreen.WorkingArea;
        ResizePet();px=area.Right-Half-40;py=area.Bottom-(form==2?0:12);Clamp();
    }
    void StopMotion(){
        slideLength=0;crystalEnd=0;
        surprised=false;pendingTap=false;makeUp=false;roundPlaying=false;
        dailyAuto=false;replyEnd=0;
        autoSleeping=false;
        petting=false;actionStart=Now;tossing=false;flight=0;until=0;fxEnd=0;next=Now+10+rnd.Next(12);sleep=false;pose=0;
    }
    void SetForm(int n){
        lastKind=-1;streak=0;
        DismissBubble();
        bool change=n!=form;
        pendingTap=false;
        if(!DailyPinned)StopMotion();
        form=n;idleStart=Now;ResizePet();
        if(change && Visible && crystals && !eco && !quiet)crystalEnd=Now+CrystalDuration;
        Repaint();SyncPanel();
    }
    void ScaleBy(int value){
        DismissBubble();
        pendingTap=false;
        if(!sleep && !DoingDaily)StopMotion();
        perc[form]=Bound(value,50,180);ResizePet();Repaint();SyncPanel();
    }
    void Rest(bool value){
        DismissBubble();
        StopMotion();sleep=value;pose=sleep?3:0;Repaint();
    }
    void Act(int p,double seconds,bool sparkle){
        StopMotion();pose=p;start=Now;until=start+seconds;
        if(sparkle)fxEnd=start+.95;Repaint();
    }
    bool OnHead(Point p){
        double y=(py-p.Y)/(double)height;
        double x=Math.Abs(p.X-px)/(double)height;
        return y>(form==0?.54:form==1?.77:.50) && y<1.08 && x<(form==0?.3:form==1?.15:.44);
    }
    void PetHead(){
        int count=Contact(0,Now);
        if(count>=3){React(Reaction.Shy,true);return;}
        StopMotion();petting=true;pose=1;
        start=actionStart;until=start+(active!=null?active.Count/24.0:2.1);
        fxEnd=start+1.6;timer.Interval=20;Repaint();
        Respond(count==2?MorePats:PatLines);
    }
    void Fly(){
        DismissBubble();
        StopMotion();if(form==2)return;
        fromX=px;
        int low=area.Left+Half,high=area.Right-Half;
        dir=(px<low+height?1:px>high-height?-1:rnd.Next(2)*2-1);
        toX=Bound(px+dir*rnd.Next(140,380),low,high);
        if(Math.Abs(toX-fromX)<70){dir=-dir;toX=Bound(px+dir*260,low,high);}
        start=Now;flight=Math.Max(1.25,Math.Abs(toX-fromX)/125.0);
        pose=form==0?4:2;Repaint();
    }
    void SetThrough(bool enabled){
        through=enabled;
        int flags=GetWindowLong(Handle,-20);
        SetWindowLong(Handle,-20,enabled?flags|32:flags&~32);
        if(enabled && tray!=null)tray.ShowBalloonTip(3000,"已开启鼠标穿透","双击任务栏托盘里的琪亚娜图标即可恢复互动。",ToolTipIcon.Info);
    }

    // Frames store JPEG color and a separate deflated 8-bit opacity mask.
    // Index the compressed resources once and only decode the active frame.
    sealed class Clip : IDisposable {
        readonly BinaryReader reader;
        readonly long[] offsets;
        readonly int[] sizes;
        readonly byte[] buffer;
        public readonly int Count;
        public Clip(Stream stream){
            reader=new BinaryReader(stream);
            Count=reader.ReadInt32();
            if(Count<2 || Count>1000)throw new InvalidDataException();
            offsets=new long[Count];sizes=new int[Count];
            int maximum=0;
            for(int k=0;k<Count;k++){
                sizes[k]=reader.ReadInt32();offsets[k]=stream.Position;
                if(sizes[k]<1 || sizes[k]>stream.Length-stream.Position)throw new InvalidDataException();
                maximum=Math.Max(maximum,sizes[k]);
                stream.Seek(sizes[k],SeekOrigin.Current);
            }
            buffer=new byte[maximum];
        }
        public Bitmap Get(int k){
            reader.BaseStream.Position=offsets[k];
            int offset=0;
            while(offset<sizes[k]){
                int read=reader.Read(buffer,offset,sizes[k]-offset);
                if(read==0)throw new EndOfStreamException();
                offset+=read;
            }
            int color=BitConverter.ToInt32(buffer,0);
            if(color<=0 || color>=sizes[k]-4)throw new InvalidDataException();
            using(var data=new MemoryStream(buffer,4,color,false))
            using(var jpeg=new Bitmap(data))
            using(var mask=new MemoryStream(buffer,4+color,sizes[k]-4-color,false))
            using(var zip=new System.IO.Compression.DeflateStream(mask,System.IO.Compression.CompressionMode.Decompress)){
                int pixels=jpeg.Width*jpeg.Height;
                if(alpha==null || alpha.Length!=pixels){
                    alpha=new byte[pixels];rgba=new byte[pixels*4];
                }
                for(int n=0;n<pixels;){
                    int count=zip.Read(alpha,n,pixels-n);
                    if(count==0)throw new InvalidDataException("Short alpha mask");
                    n+=count;
                }
                var bmp=new Bitmap(jpeg);
                var bits=bmp.LockBits(new Rectangle(0,0,bmp.Width,bmp.Height),ImageLockMode.ReadWrite,PixelFormat.Format32bppArgb);
                try{
                    Marshal.Copy(bits.Scan0,rgba,0,rgba.Length);
                    for(int i=0;i<pixels;i++)rgba[i*4+3]=alpha[i];
                    Marshal.Copy(rgba,0,bits.Scan0,rgba.Length);
                }finally{bmp.UnlockBits(bits);}
                return bmp;
            }
        }
        static byte[] alpha,rgba; // All clips are decoded serially on the form thread.
        public void Dispose(){reader.Dispose();}
    }
    readonly Clip[] clips=new Clip[18];
    double actionStart;
    int ActionCode {
        get{
            if(petting)return 1;
            if(pose==2 && flight==0 && !tossing && !surprised)return 2;
            if(pose==3)return 3;
            return 0;
        }
    }
    Clip active {
        get {
            if(Reacting && CurrentReaction==Reaction.Heart)return clips[12+2*form];
            if(DoingDaily && Activity==Daily.Cat)return clips[13+2*form];
            int a=ActionCode;
            if(a!=0)return clips[3+form*3+(a-1)];
            return animated && pose==0?idle:null;
        }
    }
    Clip idle {get{return clips[form];}}
    int seq=-1;
    double idleStart;
    bool animated=true;
    bool Playing {get{return active!=null;}}
    void LoadIdle(){
        string[] names={"idle","fullidle","deskidle","q-pat","q-lift","q-sleep","full-pat","full-lift","full-sleep","desk-pat","desk-lift","desk-sleep","q-heart","q-cat","full-heart","full-cat","desk-heart","desk-cat"};
        for(int i=0;i<names.Length;i++){
            Stream stream=Resource(names[i]);
            if(stream!=null)clips[i]=new Clip(stream);
        }
    }
    int IdleIndex(){
        int n=active.Count;
        if(DoingDaily || Reacting){
            int f=Math.Max(0,(int)((Now-start)*18));
            return Reacting?Math.Min(n-1,f):f%n;
        }
        int tick=Math.Max(0,(int)((Now-(ActionCode==0?idleStart:actionStart))*24));
        if(petting)return Math.Min(n-1,tick);
        int index=tick%(n*2-2);
        return index<n?index:2*n-2-index;
    }
    Bitmap Sprite(){
        Bitmap src=DoingDaily?dailyArt[form,pose-DailyBase]:
            Gesturing?gameArt[form,pose-GestureBase]:
            Reacting?reactionArt[form,pose-ReactionBase]:art[form][pose]; if(Playing){src=active.Get(seq);}
        double factor=(double)height/src.Height;if(Playing)factor*=form==0?1.055:1.035;
        if(form==0 && pose==3)factor*=.79;
        if(form==0 && pose==4)factor*=.83;
        if(form==2)factor=height*(Playing?1.53:1.39)/src.Width;
        if(Playing && ActionCode!=0){
            // Interaction frames are prepared at the character's nominal height.
            factor=height/(form==0?336.0:528.0);
            if(form==1 && ActionCode==2)factor*=.96;
            if(form==2)factor=height/300.0;
        }
        int w=(int)Math.Round(src.Width*factor),h=(int)Math.Round(src.Height*factor);
        int pad=Bound(height/6,20,74);
        var b=new Bitmap(w+pad*2,h+pad+1,PixelFormat.Format32bppPArgb);
        using(var g=Graphics.FromImage(b)){
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            g.DrawImage(src,new Rectangle(pad,pad,w,h),0,0,src.Width,src.Height,GraphicsUnit.Pixel);
        }
        if(Playing)src.Dispose();
        if(flight>0 && dir<0)b.RotateFlip(RotateFlipType.RotateNoneFlipX);
        return b;
    }
    void Hearts(Graphics g,double t){
        g.SmoothingMode=SmoothingMode.AntiAlias;
        int hearts=4;
        if(bonding && petting && lastKind==0)hearts+=Math.Max(0,streak-1)*2;
        if(bonding && Rank>=2)hearts*=2;
        for(int i=0;i<hearts;i++){
            double u=(t-i*.72/hearts)/1.03;if(u<=0||u>=1)continue;
            float radius=(float)(Math.Min(height*.058,16)*Math.Sin(Math.PI*Math.Pow(u,.63))+.6);
            float x=frame.Width*.5f+(float)((i%2==0?1:-1)*height*((form==1?.13:.22)+u*.1+Math.Sin(6*u+i)*.035));
            float y=frame.Height-(float)(height*((form==1?.84:.74)+u*.36));
            int alpha=(int)(245*Math.Min(1,(1-u)*3.0));
            using(var path=new GraphicsPath())
            using(var pen=new Pen(Color.FromArgb(alpha,255,244,252),1.45f))
            using(var pink=new SolidBrush(Color.FromArgb(alpha,238,109,173))){
                path.AddBezier(x,y-radius*.37f,x-radius*.68f,y-radius*1.56f,x-radius*1.95f,y-radius*.29f,x,y+radius);
                path.AddBezier(x,y+radius,x+radius*1.95f,y-radius*.29f,x+radius*.68f,y-radius*1.56f,x,y-radius*.37f);
                path.CloseFigure();g.FillPath(pink,path);g.DrawPath(pen,path);
            }
        }
    }
    void Shine(Graphics g,double t){
        if(petting || (bonding && Rank==4))Hearts(g,Now-start);
        if(petting && (!bonding || Rank<4))return;
        if(petting)t=(Now-start)/1.6;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        int stars=bonding && Rank>=3?15:9;
        for(int i=0;i<stars;i++){
            double p=t-i*.234/stars;
            if(p<0||p>1)continue;
            double a=Math.PI*(1.05+.90*i/(stars-1));
            float x=(float)(frame.Width*.5+Math.Cos(a)*frame.Width*(.21+.24*p));
            float y=(float)(frame.Height*.48+Math.Sin(a)*frame.Height*(.22+.18*p)-p*height*.09);
            float size=(float)(Math.Sin(p*Math.PI)*Math.Min(height*.052,14)*(i%2==0?1:.65));
            var pts=new PointF[8];
            for(int j=0;j<8;j++){
                double u=j*Math.PI/4+p*.43;
                double r=(j%2==0?1:.27)*size;
                pts[j]=new PointF(x+(float)(Math.Sin(u)*r*.78),y+(float)(Math.Cos(u)*r));
            }
            using(var pen=new Pen(Color.FromArgb(206,133,77,193),1.25f))
            using(var brush=new SolidBrush(i%2==0?Color.LavenderBlush:bonding && Rank>=3?Color.FromArgb(255,187,120,255):Color.FromArgb(255,227,174,255))){
                g.FillPolygon(brush,pts);g.DrawPolygon(pen,pts);
            }
        }
    }
    void PaintLayer(Bitmap bmp, Point point){
        DrawLayer(Handle,bmp,point,(byte)((opacityPercent*255+50)/100));
    }
    static void DrawLayer(IntPtr handle,Bitmap bmp,Point point,byte alpha){
        IntPtr dc=CreateCompatibleDC(IntPtr.Zero),hb=bmp.GetHbitmap(Color.FromArgb(0)),old=SelectObject(dc,hb);
        try{
            var size=bmp.Size;var zero=Point.Empty;
            var mix=new Blend{alpha=alpha,format=1};
            if(!UpdateLayeredWindow(handle,IntPtr.Zero,ref point,ref size,dc,ref zero,0,ref mix,2))
                throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        }finally{SelectObject(dc,old);DeleteObject(hb);DeleteDC(dc);}
    }
    bool decorated;
    void Repaint(){
        if(folded){DrawTab();return;}
        PrepareFrame();decorated=false;if(Size!=frame.Size)SetBounds(px-frame.Width/2,py-frame.Height+1,frame.Width,frame.Height);
        Position(true);
    }
    void Position(bool redraw){
        double now=Now;
        double lift=0;
        if(!drag && !tossing && !Sliding && form!=2 && !Playing){
            lift=(.5+.5*Math.Sin(now*(sleep?1.3:1.82)))*height*(sleep?.015:.028);
            if(flight>0)lift+=Math.Sin(Math.PI*Math.Min(1,(now-start)/flight))*height*.16;
            if(until>now && now-start<.47)lift+=Math.Sin(Math.PI*(now-start)/.47)*height*.066;
        }
        var pt=new Point(px-frame.Width/2,Math.Max(area.Top-height/6,py-frame.Height+1-(int)Math.Round(lift)));
        if(previousFrame!=null && now>=fadeEnd)ClearFade();
        if(previousFrame!=null || now<fxEnd || Sparkling || ((Reacting || DailyEffects) && !eco)){
            using(var b=(Bitmap)frame.Clone()){
                using(var g=Graphics.FromImage(b)){
                    if(previousFrame!=null)BlendPose(g,now);
                    if(DailyEffects && !eco)DrawDaily(g,now);
                    else if(Reacting && !eco)DrawReaction(g,now-start);
                    else if(now<fxEnd)Shine(g,(now-fxEnd+.95)/.95);
                    if(Sparkling)DrawCrystals(g,1-(crystalEnd-now)/CrystalDuration);
                }
                PaintLayer(b,pt);decorated=true;
            }
        }else if(redraw||decorated){
            PaintLayer(frame,pt);decorated=false;
        }else if(Location!=pt)Location=pt;
    }
    void TickPet(){
        if(!testing && !held && !menu.Visible && Now>=nextVisibilityCheck){
            if(restoreRequest!=null && restoreRequest.WaitOne(0))Recover();
            CheckVisibility();
        }
        if(folded)return;
        if(settings!=null && !settings.IsDisposed){settings.UpdateMatch();settings.UpdateDaily();}
        if(!held && pendingTap && Now>=tapDue)CommitTap();
        if(pendingTap){
            // Keep the pose animated while waiting for a possible second click.
            if(Playing && IdleIndex()!=seq)Repaint();else Position(false);
            return;
        }
        if(!testing)TickCompanion();
        if(menu.Visible || !Visible)return;
        if(held){
            if(drag && Playing && seq!=IdleIndex())Repaint();
            return;
        }
        var now=Now;
        if(tossing){double dt=Math.Max(0,Math.Min(.08,now-lastStep));lastStep=now;StepToss(dt);return;}
        timer.Interval=FrameInterval();
        if(Sliding)StepSlide(now,Cursor.Position);
        else if(flight>0){
            double t=Math.Min(1,(now-start)/flight);
            px=fromX+(int)Math.Round((toX-fromX)*(.5-.5*Math.Cos(t*Math.PI)));
            if(t>=1){StopMotion();Repaint();return;}
        }else if(until>0 && now>=until){EndAction();return;}
        else if(DoingDaily && AdvanceDaily(now))return;
        else if(roundPlaying && AdvanceHand(now))return;
        else if(Reacting && AdvanceReaction(now-start))return;
        else if(!quiet && !sleep && until==0 && now>=next && !BubbleVisible && !pendingTap){
            if(DailyDue())StartDaily(PickDaily(),true);
            else if(bottomRoam && rnd.Next(4)!=0)Slide();
            else if(roam && form!=2 && rnd.Next(3)!=0) Fly();
            else if(rnd.Next(3)==0)Act(3,6,false);
            else Act(form==0 && rnd.Next(2)==0?5:1,1.65,false);
            return;
        }
        if(Playing && IdleIndex()!=seq)Repaint();else Position(false);
    }
    void CommitTap(){
        if(!pendingTap)return;
        pendingTap=false;
        if(sleep||pose==3){Rest(false);Respond(WakeLines);}
        else if(pendingHead)PetHead();
        else if(DoingDaily)AnswerDaily();
        else Wave();
    }
    void Press(Point p){
        var size=SystemInformation.DoubleClickSize;
        if(pendingTap && (Now>=tapDue || Math.Abs(p.X-lastTap.X)>size.Width ||
            Math.Abs(p.Y-lastTap.Y)>size.Height))CommitTap();
        headHit=OnHead(p);samples.Clear();Track(p,Now);lastPoint=p;lastMove=Now;held=true;down=p;origin=new Point(px,py);drag=false;
    }
    void Motion(Point p){
        if(!held)return;
        int dx=p.X-down.X,dy=p.Y-down.Y;
        if(!drag && dx*dx+dy*dy<25)return;
        if(p!=lastPoint){lastMove=Now;lastPoint=p;Track(p,lastMove);}
        var newArea=Screen.FromPoint(p).WorkingArea;
        bool changed=area!=newArea;
        area=newArea;if(changed)ResizePet();
        px=origin.X+dx;py=origin.Y+dy;Clamp();
        if(!drag){DismissBubble();drag=true;StopMotion();pose=2;timer.Interval=20;Repaint();}
        else if(changed)Repaint();else Position(false);
    }
    void ReleasePet(){
        if(!held)return;
        held=false;
        if(drag){
            drag=false;pendingTap=false;
            if(bottomRoam && Math.Abs(py-area.Bottom)>=28){bottomRoam=false;SyncPanel();}
            if(TryToss(Now)){PulseMood(3);return;}
            if(Math.Abs(py-area.Bottom)<28)py=area.Bottom;
            StopMotion();Repaint();
        }else{
            if(pendingTap){SetForm((form+1)%3);return;}
            lastTap=down;pendingHead=headHit;pendingTap=true;
            tapDue=Now+SystemInformation.DoubleClickTime/1000.0;timer.Interval=25;
        }
    }
    protected override void OnMouseDown(MouseEventArgs e){
        if(testing || folded)return;
        if(!held && Shortcut(e.Button,ModifierKeys))return;
        if(e.Button==MouseButtons.Left){Capture=true;Press(Cursor.Position);}
    }
    protected override void OnMouseMove(MouseEventArgs e){if(!testing)Motion(Cursor.Position);}
    protected override void OnMouseUp(MouseEventArgs e){
        if(testing)return;
        if(e.Button==MouseButtons.Left){
            if(folded){ExpandPet();return;}
            ReleasePet();Capture=false;
        }
        if(e.Button==MouseButtons.Right){pendingTap=false;menu.Show(Cursor.Position);}
    }
    protected override void OnMouseCaptureChanged(EventArgs e){if(!testing && held && !Capture)ReleasePet();}
    protected override void OnMouseWheel(MouseEventArgs e){if(!testing && !held && !folded)ScaleBy(perc[form]+Math.Sign(e.Delta)*10);}
    ToolStripMenuItem Item(string name,Action run,bool check=false){
        var item=new ToolStripMenuItem(name);item.Checked=check;
        item.Click+=delegate{run();if(!IsDisposed)SyncPanel();};return item;
    }
    void Populate(){
        while(menu.Items.Count>0)menu.Items[0].Dispose();
        var title=new ToolStripLabel("琪亚娜   ·   终焉之律者");
        title.ForeColor=Color.FromArgb(102,57,147);title.Padding=new Padding(6,6,10,6);
        menu.Items.Add(title);
        if(folded){
            menu.Items.Add(Item("展开桌宠",ExpandPet));
            menu.Items.Add(Item("回到右下角",Recover));
            menu.Items.Add(Item("退出桌宠",Close));
            return;
        }
        var foldItem=Item("贴边收起",Fold);foldItem.Enabled=Visible && !held;
        menu.Items.Add(foldItem);
        menu.Items.Add(Item("桌宠设置…",OpenSettings));
        menu.Items.Add(Item("陪伴设置…",OpenCompanion));
        menu.Items.Add(Item("相伴手记…",OpenJournal));
        menu.Items.Add(new ToolStripSeparator());
        for(int i=0;i<3;i++){int n=i;menu.Items.Add(Item(forms[n],delegate{SetForm(n);},form==n));}
        var scale=Item("大小    "+perc[form]+"%",delegate{});
        foreach(int percent in new int[]{50,75,100,125,150,180}){
            int n=percent;scale.DropDownItems.Add(Item(n+"%",delegate{ScaleBy(n);},n==perc[form]));
        }
        menu.Items.Add(scale);menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(Item("日常陪伴…",OpenDaily));
        menu.Items.Add(Item("表情与投喂…",OpenReactions));
        menu.Items.Add(Item("和她猜拳…",OpenMatch));
        var actions=Item("互动动作",delegate{});
        actions.DropDownItems.Add(Item("摸摸头",PetHead));
        actions.DropDownItems.Add(Item("拎起来",delegate{Act(2,4.5,false);}));
        actions.DropDownItems.Add(Item("挥手",delegate{Contact(2,Now);Act(1,2,true);Respond(bonding && Rank>=1?CloseLines:WaveLines);}));
        actions.DropDownItems.Add(Item("惊讶",delegate{PulseMood(3);Surprise();}));
        if(form==0)actions.DropDownItems.Add(Item("比耶",delegate{Act(5,2,true);}));
        actions.DropDownItems.Add(Item("打个盹",delegate{Act(3,6,false);}));
        AddExpressions(actions);
        menu.Items.Add(actions);
        if(idle!=null)menu.Items.Add(Item("动态待机",delegate{animated=!animated;Repaint();},animated));
        menu.Items.Add(Item(sleep?"叫醒她":"休息一下",delegate{Rest(!sleep);if(!sleep)Respond(WakeLines);}));
        if(form!=2){
            menu.Items.Add(Item("飞一段",Fly));
            menu.Items.Add(Item("甩出反弹",delegate{allowThrow=!allowThrow;},allowThrow));
            menu.Items.Add(Item(quiet?"自动漫游（已暂停）":"自动漫游",ToggleFlightRoam,roam));
        }
        var edge=Item("任务栏互动",delegate{});
        edge.DropDownItems.Add(Item("贴到任务栏",DockPet));
        var once=Item("沿底边滑行一次",Slide);once.Enabled=!sleep;
        edge.DropDownItems.Add(once);
        edge.DropDownItems.Add(Item(quiet?"底边漫游（已暂停）":"底边漫游",delegate{SetBottomRoam(!bottomRoam);},bottomRoam));
        menu.Items.Add(edge);
        menu.Items.Add(Item("总在最前",delegate{TopMost=!TopMost;},TopMost));
        menu.Items.Add(Item("鼠标穿透",delegate{SetThrough(!through);},through));
        menu.Items.Add(Item("回到右下角",Recover));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(Item(manualHidden?"显示桌宠":"暂时隐藏",delegate{SetManualHidden(!manualHidden);}));
        menu.Items.Add(Item("退出桌宠",Close));
    }


    Pet(bool test){
        testing=test;
        FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;
        StartPosition=FormStartPosition.Manual;AutoScaleMode=AutoScaleMode.None;
        TopMost=true;Text="琪亚娜 · 桌宠";Cursor=Cursors.Hand;
        Icon=new Icon(Resource("crown"),32,32);
        LoadArt();LoadReactions();LoadGameArt();LoadDailyArt();LoadIdle();ResetHome();
        if(!test)Restore();
        ResizePet();StopMotion();
        menu.Font=new Font("Microsoft YaHei UI",10);
        menu.ShowImageMargin=false;menu.ShowCheckMargin=true;
        menu.Opening+=delegate(object s,System.ComponentModel.CancelEventArgs e){Populate();e.Cancel=false;};
        timer.Tick+=delegate{TickPet();};
        if(!test){
            tray=new NotifyIcon{Icon=Icon,Text="琪亚娜 · 右键设置 / 双击恢复互动",ContextMenuStrip=menu,Visible=true};
            tray.DoubleClick+=delegate{Recover();};
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged+=Displays;
        }
    }
    void Displays(object sender,EventArgs e){
        if(IsHandleCreated&&!IsDisposed)BeginInvoke((Action)delegate{DismissBubble();StopMotion();ResetHome();Repaint();});
    }
    protected override void OnShown(EventArgs e){
        base.OnShown(e);Act(1,1.5,true);timer.Start();
        if(tray!=null && settingsWarning!=null)
            tray.ShowBalloonTip(4000,"琪亚娜桌宠",settingsWarning,ToolTipIcon.Warning);
    }
    protected override void OnFormClosed(FormClosedEventArgs e){
        DismissBubble();
        if(settings!=null)settings.Close();
        if(!testing){Save();Microsoft.Win32.SystemEvents.DisplaySettingsChanged-=Displays;}
        if(tray!=null){tray.Visible=false;tray.Dispose();}
        ClearFrames();
        foreach(var item in clips)if(item!=null)item.Dispose();
        foreach(var image in reactionArt)image.Dispose();
        foreach(var image in gameArt)image.Dispose();
        foreach(var image in dailyArt)image.Dispose();
        timer.Dispose();menu.Dispose();base.OnFormClosed(e);
    }
    void TestInteraction(){
        for(int j=0;j<3;j++){
            SetForm(j);
            Point p=new Point(px,py-height/2);
            Press(p);ReleasePet();
            if(!pendingTap || pose!=0)throw new Exception("premature single tap");
            Press(p);ReleasePet();
            if(form!=(j+1)%3)throw new Exception("double click");
            SetForm(j);
            Point hair=new Point(px,py-(int)(height*.87));
            Press(hair);ReleasePet();tapDue=Now-1;TickPet();
            if(!petting || ActionCode!=1 || !Playing)throw new Exception("head hit: "+j);
            Press(hair);Motion(new Point(hair.X-15,hair.Y));
            if(!drag || !Playing || ActionCode!=2)throw new Exception("lift: "+j);
            lastMove=Now-1;ReleasePet();
            if(drag || tossing || pose!=0)throw new Exception("release");
            Rest(true);
            if(!Playing || ActionCode!=3)throw new Exception("sleep clip: "+j);
            ScaleBy(100);
            if(!sleep)throw new Exception("resizing woke pet");
            Press(hair);ReleasePet();CommitTap();
            if(sleep || pose!=0)throw new Exception("wake");
            Surprise();
            if(Playing || !surprised)throw new Exception("surprise reused lift");
            Rest(false);
            foreach(int index in new[]{3+j*3,4+j*3,5+j*3}){
                var clip=clips[index];
                using(var first=clip.Get(0))
                using(var last=clip.Get(clip.Count-1)){
                    if(first.Size!=last.Size || first.GetPixel(0,0).A>64)throw new Exception("matte: "+index);
                }
            }
            SetForm(j);samples.Clear();Track(new Point(0,0),0);lastPoint=new Point(80,0);Track(lastPoint,.05);lastMove=.05;
            if(TryToss(.3))throw new Exception("stationary release");
            allowThrow=false;if(TryToss(.055))throw new Exception("disabled toss");
            allowThrow=true;if(TryToss(.055)!=(j!=2))throw new Exception("flick gesture");
            if(j==2)continue;
            px=area.Right-Half-1;py=area.Top+height+13;
            Toss(1200,-600);StepToss(.02);
            if(vx>=0 || vy<=0)throw new Exception("wall rebound");
            bool bounced=false;
            for(int k=0;k<500 && tossing;k++){
                double before=vy;StepToss(1.0/60);
                if(before>0 && vy<0)bounced=true;
                if(px<area.Left+Half || px>area.Right-Half || py>area.Bottom || py<area.Top+height+12)
                    throw new Exception("out of bounds");
            }
            if(!bounced || tossing || py!=area.Bottom)throw new Exception("floor bounce");
        }
    }
    void Check(){
        var h=Handle;
        CheckSettings();
        CheckCompanion();
        CheckBond();
        CheckDesktop();
        CheckReactions();
        CheckMatch();
        CheckDaily();
        using(var grid=new Bitmap(1320,830))
        using(var g=Graphics.FromImage(grid)){
            g.Clear(Color.FromArgb(39,36,60));
            animated=false;for(int j=0;j<3;j++){
                SetForm(j);Populate();ScaleBy(75);ScaleBy(100);
                for(int i=0;i<art[j].Length;i++){
                    pose=i;Repaint();
                    int w=1320/art[j].Length;
                    double s=Math.Min(w*.99/frame.Width,(j==1?335:227.0)/frame.Height);
                    var rect=new Rectangle((int)(w*(i+.5)-s*frame.Width/2),(int)((j==0?239:j==1?585:816)-s*frame.Height),(int)(s*frame.Width),(int)(s*frame.Height));
                    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                    g.DrawImage(frame,rect);
                }
                Rest(false);Press(new Point(px,py));ReleasePet();CommitTap();if(pose!=1)throw new Exception("tap");
                Press(new Point(px,py));Motion(new Point(px-60,py-60));if(pose!=2)throw new Exception("drag");
                ReleasePet();if(j==2 && py!=area.Bottom)throw new Exception("floating desk");
                Rest(true);if(pose!=3)throw new Exception("sleep");
                Rest(false);Fly();if(j!=2&&flight<=0)throw new Exception("fly");
                SetThrough(true);if((GetWindowLong(Handle,-20)&32)==0)throw new Exception("pass through");
                SetThrough(false);
            }
            grid.Save("check.png",ImageFormat.Png);TestInteraction();
        }
    }
    void WindowTest(){
        int step=0,changes=0,prev=-1;var tick=new Timer();tick.Interval=250;
        tick.Tick+=delegate{
            try{
                step++;
                if(step==1){
                    if(!Visible || Width!=frame.Width || Height!=frame.Height)throw new Exception("size "+Size+" vs "+frame.Size);
                    menu.Show(this,new Point(Width/2,Height/2));
                }else if(step==2){
                    if(!menu.Visible || menu.Items.Count<12)throw new Exception("menu");
                    foreach(ToolStripItem item in menu.Items){
                        if(item.Text==forms[1]){item.PerformClick();break;}
                    }
                    menu.Close();
                    if(form!=1)throw new Exception("switch");
                    Fly();
                }else if(step==3){
                    if(px==fromX)throw new Exception("flight not moving");
                    SetForm(2);Rest(true);
                }else if(step==4){
                    if(!sleep || pose!=3)throw new Exception("sleep");
                    menu.Show(this,new Point(Width/2,Height/2));
                }else if(step==5){
                    menu.Close();SetForm(0);prev=seq;
                }else {
                    int index=(step-6)/5;
                    if(!Playing || ActionCode!=index%4 || form!=index/4)throw new Exception("clip "+index+" form="+form+" action="+ActionCode+" pose="+pose+" frames="+(active==null?0:active.Count));
                    if(seq!=prev)changes++;
                    prev=seq;
                    if((step-5)%5!=0)return;
                    if(changes<4)throw new Exception("animation stopped "+index);
                    if(index==11){CheckVisibilityControls();CheckLiveCompanion();CheckLiveGreetings();CheckLiveDesktop();CheckLiveReactions();CheckLiveMatch();CheckLiveDaily();tick.Stop();Close();return;}
                    if(index%4==0)PetHead();
                    if(index%4==1){
                        Point p=new Point(px,py-height/3);
                        Press(p);Motion(new Point(p.X-12,p.Y));
                    }
                    if(index%4==2){ReleasePet();Rest(true);}
                    if(index%4==3)SetForm(form+1);
                    changes=0;prev=seq;
                }
            }catch(Exception error){File.WriteAllText("live-error.txt",error.ToString());Environment.ExitCode=1;tick.Stop();Close();}
        };tick.Start();Application.Run(this);
    }
    static System.Threading.EventWaitHandle restoreRequest;
    [STAThread] static void Main(string[] args){
        SetProcessDPIAware();Application.EnableVisualStyles();
        bool live=args.Length==1 && args[0]=="--window-test"; bool test=live || (args.Length==1 && args[0]=="--check");
        try{
            if(!test){
                bool first;
                restoreRequest=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,
                    @"Local\SelYio666.KianaDesktopPet.Show",out first);
                if(!first){restoreRequest.Set();return;}
            }
            using(var pet=new Pet(test)){
                if(live)pet.WindowTest();else if(test)pet.Check();else Application.Run(pet);
            }
        }catch(Exception ex){
            if(test)File.WriteAllText("test-error.txt",ex.ToString());
            else MessageBox.Show(ex.Message,"琪亚娜桌宠");
            Environment.ExitCode=1;
        }finally{if(restoreRequest!=null)restoreRequest.Dispose();}
    }
}
