using System;
using System.Drawing;
using System.Drawing.Drawing2D;

partial class Pet {
    enum Daily { Book, Cup, Music, Cat }
    const int DailyBase=30;
    static readonly string[] DailyNames={"读星图","喝热饮","听歌","抱橘猫"};
    static readonly string[] DailyHints={"她会把星月那页翻给你看","她会把杯子递给你","她会跟着节拍眨眼","她会抱紧小猫蹭一蹭"};
    static readonly string[][] DailyWords={
        new[]{"看，这一页是月亮！","下次我们一起去看星星吧。"},
        new[]{"给，舰长的那一份。","小心烫，先吹一吹。"},
        new[]{"听到这里，我就忍不住跟着唱！","来，分你一边耳机。"},
        new[]{"嘘，小家伙睡着啦。","舰长，它在打呼噜呢。"}
    };
    readonly Bitmap[,] dailyArt=new Bitmap[3,8];
    int dailyRate=1,idleTurns,lastDaily=-1;
    bool dailyAuto;
    double replyEnd;
    bool DoingDaily {get{return pose>=DailyBase;}}
    bool DailyPinned {get{return DoingDaily && double.IsPositiveInfinity(until);}}
    Daily Activity {get{return (Daily)((pose-DailyBase)/2);}}
    bool DailyEffects {get{return DoingDaily && (Now<replyEnd-.8 ||
        (Activity==Daily.Music && (pose-DailyBase)%2==1));}}

    void LoadDailyArt(){
        string[] sheets={"q-daily","full-daily","desk-daily"};
        int[] left={23,322,633,947};
        for(int j=0;j<3;j++)
        using(var b=new Bitmap(Resource(sheets[j]))){
            for(int i=0;i<4;i++)for(int k=0;k<2;k++){
                dailyArt[j,2*i+k]=j==0?Cut(b,384*i+12,512*k+7,368,491):
                    j==1?Cut(b,left[i],627*k+4,296,600):
                    Cut(b,543*i+31,362*k,485,353);
            }
        }
    }
    void OpenDaily(){OpenSettings();settings.ShowDaily();}
    void SetDailyRate(int rate){
        dailyRate=rate;idleTurns=0;
        if(rate==0 && dailyAuto){StopMotion();Repaint();}
    }
    bool DailyDue(){
        if(dailyRate==0 || ++idleTurns<(dailyRate==1?3:2))return false;
        idleTurns=0;return true;
    }
    Daily PickDaily(){
        int i=rnd.Next(lastDaily<0?4:3);
        if(lastDaily>=0 && i>=lastDaily)i++;
        return (Daily)i;
    }
    void StartDaily(Daily activity,bool automatic){
        if(folded || held || sleep || pose==3)return;
        if(automatic && (quiet || dailyRate==0 || pose!=0 || Sliding || BubbleVisible))return;
        if(!automatic && !breakShowing)DismissBubble();
        lastDaily=(int)activity;idleTurns=0;
        Act(DailyBase+2*lastDaily,automatic?8:12,false);
        dailyAuto=automatic;timer.Interval=FrameInterval();
    }
    void PinDaily(){
        if(!DoingDaily)return;
        dailyAuto=false;
        until=DailyPinned?Now+12:double.PositiveInfinity;
    }
    void AnswerDaily(){
        if(!DoingDaily)return;
        int i=(int)Activity;
        Contact(9+i,Now,Activity==Daily.Cat?7:Activity==Daily.Music?5:1);
        dailyAuto=false;
        replyEnd=Now+2.6;
        until=Math.Max(until,replyEnd+1);
        pose=DailyBase+2*i+1;
        Repaint();Respond(DailyWords[i]);
    }
    bool AdvanceDaily(double now){
        double t=now-start;
        bool second=now<replyEnd;
        if(!second && now>=replyEnd+.8){
            switch(Activity){
                case Daily.Music: second=t%3.2>=1.65;break;
                case Daily.Cup: second=t%5>=2.5;break;
                case Daily.Cat: second=t%6>=3.9;break;
                default: second=t%7>=5.4;break;
            }
        }
        int target=DailyBase+2*(int)Activity+(second?1:0);
        if(target==pose)return false;
        pose=target;Repaint();return true;
    }
    void DrawDaily(Graphics g,double now){
        double t=now-(replyEnd-2.6);
        if(Activity==Daily.Cat){Hearts(g,t);return;}
        if(Activity==Daily.Book){if(t<1.24)Shine(g,t);return;}
        bool notes=Activity==Daily.Music;
        if(notes && now>=replyEnd)t=(now-start)%3.2-1.65;
        if(t<0 || t>1.8)return;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        float r=Math.Max(7,Math.Min(16,height*(form==1?.039f:.06f)));
        for(int i=0;i<3;i++){
            double u=(t-i*.28)/1.15;
            if(u<=0 || u>=1)continue;
            int a=(int)(245*Math.Sin(Math.PI*u));
            float cx=frame.Width*.5f,cy=frame.Height;
            if(notes){
                float x=cx+(i==1?-1:1)*height*(float)((form==1?.135:form==2?.41:.27)+.045*Math.Sin(5*u+i));
                float y=cy-height*(float)((form==1?.81:.67)+.29*u);
                using(var path=new GraphicsPath())
                using(var rim=new Pen(Color.FromArgb(a,255,255,255),r*.19f))
                using(var ink=new SolidBrush(Color.FromArgb(a,125,76,206))){
                    path.AddEllipse(x-r*.53f,y-r*.22f,r*.87f,r*.65f);
                    path.AddPolygon(new PointF[]{new PointF(x,y),new PointF(x,y-r*1.39f),
                        new PointF(x+r*.9f,y-r*.96f),new PointF(x+r*.9f,y-r*.56f),
                        new PointF(x+r*.32f,y-r*.8f),new PointF(x+r*.32f,y)});
                    path.FillMode=FillMode.Winding;
                    g.DrawPath(rim,path);g.FillPath(ink,path);
                }
            }else{
                float x=cx+(i-1)*r*.5f-r*(float)u*.6f;
                float y=cy-height*(form==0?.54f:form==1?.72f:.32f)-r*(float)u*.8f;
                float size=r*(form==0?.54f:.82f);
                using(var pen=new Pen(Color.FromArgb(a,255,250,230),size*.24f)){
                    pen.StartCap=pen.EndCap=LineCap.Round;
                    g.DrawBezier(pen,x,y,x-size*.67f,y-size*.46f,x+size*.67f,y-size*.93f,x,y-size*1.42f);
                }
            }
        }
    }
}
