using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

partial class Pet {
    void CheckDaily(){
        string saved=Preferences();
        ReadPreferences("0,100,100,100,250,350,0,1,6,1,1,100,0,0,0,0,0,0,22,1,0,-1,0,1,0");
        if(dailyRate!=1 || points!=22)throw new Exception("daily migration");
        for(int i=0;i<3;i++){
            SetDailyRate(i);string value=Preferences();ReadPreferences(saved);ReadPreferences(value);
            if(dailyRate!=i)throw new Exception("daily rate");
            for(int j=1;j<=6;j++)
                if(DailyDue()!=(i==1?j%3==0:i==2 && j%2==0))throw new Exception("daily cadence");
        }
        using(var preview=new Bitmap(1120,935))
        using(var g=Graphics.FromImage(preview))
        using(var font=new Font("Microsoft YaHei UI",23,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var center=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center}){
            g.Clear(Color.FromArgb(35,27,57));
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            for(int i=0;i<4;i++){
                int x=i*280;
                using(var bg=new LinearGradientBrush(new Rectangle(x,0,280,935),Color.FromArgb(75,58,105),
                    Color.FromArgb(43,35,68),90f))g.FillRectangle(bg,x+4,4,272,927);
                g.DrawString(DailyNames[i],font,Brushes.Lavender,new RectangleF(x,9,280,52),center);
                for(int j=0;j<3;j++){
                    SetForm(j);ScaleBy(100);
                    StartDaily((Daily)i,false);
                    if(!DoingDaily || Gesturing || Reacting || Playing!=(i==3) || (Playing && active.Count!=80) || pose!=DailyBase+2*i ||
                        frame.GetPixel(0,0).A!=0 || frame.Width-height/3>2*Half+4)
                        throw new Exception("daily art "+j);
                    bool changed=false;
                    for(int step=0;step<8;step++)changed|=AdvanceDaily(start+step);
                    if(!changed)throw new Exception("daily loop");
                    AnswerDaily();
                    if(pose!=DailyBase+i*2+1 || !DailyEffects)throw new Exception("daily answer");
                    using(var layer=(Bitmap)frame.Clone()){
                        using(var fx=Graphics.FromImage(layer))DrawDaily(fx,replyEnd-1.85);
                        double f=Math.Min(267.0/layer.Width,(j==0?228.0:j==1?415:205)/layer.Height);
                        int w=(int)(layer.Width*f),h=(int)(layer.Height*f);
                        if(w<80 || h<80)throw new Exception("missing preview sprite");
                        g.DrawImage(layer,x+(280-w)/2,(j==0?287:j==1?703:918)-h,w,h);
                    }
                    AdvanceDaily(replyEnd+.12);
                    if(pose!=DailyBase+i*2)throw new Exception("daily return");
                }
            }
            preview.Save("daily.png",ImageFormat.Png);
        }
        ReadPreferences(saved);SetForm(form);ResetHome();
        lastContact=lastPointAt=-100;lastDaily=-1;idleTurns=0;
    }
    void CheckLiveDaily(){
        SetForm(0);SetQuiet(false);bonding=true;chatBubbles=true;
        SetDailyRate(2);points=0;lastPointAt=-100;
        idleTurns=1;next=Now-1;TickPet();
        if(!DoingDaily || !dailyAuto || points!=0 || BubbleVisible || PickDaily()==Activity)
            throw new Exception("automatic daily");
        SetQuiet(true);
        if(DoingDaily)throw new Exception("quiet daily");
        using(var panel=new SettingsWindow(this)){
            panel.ShowInTaskbar=false;
            panel.Location=new Point(SystemInformation.VirtualScreen.Left-panel.Width-10,0);
            panel.Show();panel.TestDailyPage();
        }
        for(int j=0;j<3;j++){
            if(!DailyPinned || form!=j || Activity!=Daily.Cat)throw new Exception("daily pin");
            ScaleBy(110);
            Point p=new Point(px,py-height/4);
            Press(p);ReleasePet();Press(p);ReleasePet();
            if(pendingTap || replyEnd!=0 || points!=0 || !DailyPinned || form!=(j+1)%3)
                throw new Exception("pinned double click");
        }
        Point body=new Point(px,py-height/3);
        Press(body);ReleasePet();CommitTap();
        if(!DailyPinned || points!=1 || BubbleVisible || pose!=DailyBase+7)
            throw new Exception("daily body tap");
        PinDaily();until=Now-.1;TickPet();
        if(DoingDaily || !Playing || replyEnd!=0)throw new Exception("daily timeout");
        SetQuiet(false);SetDailyRate(1);StartDaily(Daily.Book,true);SetDailyRate(0);
        if(DoingDaily)throw new Exception("disable automatic");
        StartDaily(Daily.Cup,false);PinDaily();AnswerDaily();
        if(!BubbleVisible || !DailyPinned || points!=1)throw new Exception("daily dialogue");
        DismissBubble();SetNap(0);SetBreak(20);activeSeconds=1200;
        AdvanceCompanion(0,.1);
        if(!breakShowing || DoingDaily)throw new Exception("daily blocked break");
        Rest(false);SetNap(3);
        StartDaily(Daily.Music,false);PinDaily();AdvanceCompanion(181,1);
        if(DoingDaily || !autoSleeping)throw new Exception("daily blocked nap");
        Rest(false);StartDaily(Daily.Book,false);PinDaily();
        Press(body);Motion(new Point(body.X-20,body.Y));lastMove=Now-1;ReleasePet();
        if(DoingDaily || pose!=0)throw new Exception("daily drag");
    }
    sealed partial class SettingsWindow {
        public void TestDailyPage(){
            ShowDaily();
            frequency[0].PerformClick();
            if(pet.dailyRate!=0 || pin.Enabled)throw new Exception("daily settings");
            for(int i=0;i<4;i++){
                activities[i].PerformClick();
                if(!pet.DoingDaily || !activities[i].Selected || (int)pet.Activity!=i)
                    throw new Exception("daily card");
            }
            activities[3].PerformClick();
            if(pet.DoingDaily)throw new Exception("end daily");
            frequency[1].PerformClick();activities[3].PerformClick();pin.PerformClick();
            using(var preview=new Bitmap(ClientSize.Width,ClientSize.Height)){
                dailyPage.DrawToBitmap(preview,ClientRectangle);
                preview.Save("daily-page.png",ImageFormat.Png);
            }
            ShowCompanion(true);
            if(dailyPage.Visible || !companionPage.Visible || !pet.DailyPinned)
                throw new Exception("daily navigation");
        }
    }
}
