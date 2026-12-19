using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

partial class Pet {
    void CheckMatch(){
        int[,] table={{0,1,-1},{-1,0,1},{1,-1,0}};
        for(int i=0;i<3;i++)for(int j=0;j<3;j++)
            if(Match.Compare((Hand)i,(Hand)j)!=table[i,j])throw new Exception("wrong hand winner");
        for(int side=0;side<2;side++){
            var m=new Match();
            Hand tie=m.Next;
            if(!m.Play(tie,0) || m.Play(tie,.45) || m.Wins+m.Losses!=0 || m.Rounds!=1 ||
                m.At(.35)!=Gesture.Ready || m.At(.9)!=Gesture.Rock+(int)tie ||
                m.At(2)!=Gesture.Shrug)throw new Exception("draw");
            for(int i=1;i<=2;i++){
                Hand next=m.Next;
                if(!m.Play((Hand)(((int)next+(side==0?2:1))%3),3*i) || m.Kiana!=next ||
                    m.Finished!=(i==2) || m.Wins+m.Losses!=i)throw new Exception("match progress");
            }
            if(m.Play(Hand.Rock,10) || m.Rounds!=3 || m.At(8)!=(side==0?Gesture.Tears:Gesture.Cheer) ||
                m.At(10)!=(side==0?Gesture.Praise:Gesture.Cheer))throw new Exception("match end");
            m.Reset();
            if(m.Finished || m.Rounds!=0 || m.Busy(0) || m.At(10)!=Gesture.Ready)throw new Exception("rematch");
        }
        string saved=Preferences();
        using(var preview=new Bitmap(1320,715))
        using(var heading=new Font("Microsoft YaHei UI",19,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var center=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
        using(var g=Graphics.FromImage(preview)){
            g.Clear(Color.FromArgb(41,33,65));
            string[] titles={"准备","石头","剪刀","布","欢呼","揉眼睛","摊手","点赞"};
            for(int i=0;i<8;i++){
                using(var bg=new LinearGradientBrush(new Rectangle(0,0,165,715),Color.FromArgb(81,63,118),
                    Color.FromArgb(54,42,82),90f))g.FillRectangle(bg,i*165+2,2,161,711);
                g.DrawString(titles[i],heading,Brushes.Lavender,new RectangleF(i*165,9,165,37),center);
            }
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            for(int j=0;j<3;j++){
                SetForm(j);ScaleBy(100);
                for(int i=0;i<8;i++){
                    Act(GestureBase+i,2,false);
                    if(Playing || Reacting || !Gesturing || frame.GetPixel(0,0).A!=0 || frame.Width-height/3>Half*2+4)
                        throw new Exception("hand art "+i);
                    int floor=j==0?224:j==1?552:700;
                    double scale=Math.Min((j==1?260.0:184.0)/frame.Width,(j==0?192.0:j==1?343:160)/frame.Height);
                    int w=(int)(frame.Width*scale),h=(int)(frame.Height*scale);
                    g.DrawImage(frame,165*i+(165-w)/2,floor-h,w,h);
                }
            }
            preview.Save("gestures.png",ImageFormat.Png);
        }
        ReadPreferences(saved);SetForm(form);ResetHome();
    }
    void CheckLiveMatch(){
        SetForm(0);SetQuiet(true);Rest(true);
        if(PlayHand(Hand.Rock) || !sleep)throw new Exception("disturbed sleep");
        Rest(false);points=0;lastPointAt=-100;bonding=true;
        using(var panel=new SettingsWindow(this)){
            panel.ShowInTaskbar=false;
            panel.Location=new Point(SystemInformation.VirtualScreen.Left-panel.Width-10,0);
            panel.Show();panel.TestMatchPage();
        }
        if(BubbleVisible || points!=1)throw new Exception("quiet match or points");
        SetForm(1);
        if(roundPlaying || Gesturing || match.Wins!=1)throw new Exception("lost match");
        SetQuiet(false);
        if(!PlayHand(match.Next))throw new Exception("second round");
        match.Started=Now-2;TickPet();
        if(!BubbleVisible || pose!=GestureBase+(int)Gesture.Shrug)throw new Exception("draw response");
        using(var panel=new SettingsWindow(this)){
            panel.ShowInTaskbar=false;
            panel.Location=new Point(SystemInformation.VirtualScreen.Left-panel.Width-10,0);
            panel.Show();panel.TestEndMatch();
        }
        RestartMatch();
        if(match.Rounds!=0 || roundPlaying)throw new Exception("match reset");
        SetForm(2);bonding=false;
        PlayHand(Hand.Paper);
        Point p=new Point(px,py-height/2);
        Press(p);Motion(new Point(px-15,p.Y));
        if(Gesturing || !drag || points!=1 || roundPlaying)throw new Exception("drag interrupted match");
        lastMove=Now-1;ReleasePet();
        for(int i=0;i<4;i++){
            Express(Gesture.Cheer+i);TickPet();
            if(pose!=GestureBase+4+i || roundPlaying)throw new Exception("expression "+i);
        }
    }
    sealed partial class SettingsWindow {
        public void TestEndMatch(){
            ShowMatch();
            if(arena.LeftScore!=1 || arena.Portrait!=Gesture.Shrug)throw new Exception("reopen");
            hands[((int)pet.match.Next+2)%3].PerformClick();
            pet.match.Started=pet.Now-2.2;pet.TickPet();UpdateMatch();
            if(!pet.match.Finished || hands[0].Enabled || !newGame.Enabled ||
                arena.LeftScore!=2 || arena.Portrait!=Gesture.Tears)throw new Exception("finish");
            pet.match.Started=pet.Now-3.1;pet.TickPet();UpdateMatch();
            if(arena.Portrait!=Gesture.Praise || pet.pose!=GestureBase+7 || pet.mood!=1)
                throw new Exception("congratulations");
            using(var preview=new Bitmap(ClientSize.Width,ClientSize.Height)){
                matchPage.DrawToBitmap(preview,ClientRectangle);
                preview.Save("match-win.png",ImageFormat.Png);
            }
            newGame.PerformClick();
            if(arena.LeftScore!=0 || !hands[0].Enabled || pet.roundPlaying)throw new Exception("restart");
        }
        public void TestMatchPage(){
            ShowMatch();
            int hand=((int)pet.match.Next+2)%3;
            hands[hand].PerformClick();hands[hand].PerformClick();
            if(pet.match.Rounds!=1 || newGame.Enabled || arena.LeftScore!=0 || pet.pose!=GestureBase)
                throw new Exception("round locked");
            pet.match.Started=pet.Now-.95;pet.TickPet();UpdateMatch();
            if(arena.Portrait!=Gesture.Rock+(int)pet.match.Kiana || pet.pose!=GestureBase+(int)arena.Portrait)
                throw new Exception("hand reveal");
            ShowReactions();ShowMatch();
            pet.match.Started=pet.Now-2.1;pet.TickPet();UpdateMatch();
            if(!hands[0].Enabled || arena.LeftScore!=1 || arena.Portrait!=Gesture.Tears ||
                !roundTitle.Text.Contains("你赢了"))throw new Exception("score update");
            using(var preview=new Bitmap(ClientSize.Width,ClientSize.Height)){
                matchPage.DrawToBitmap(preview,ClientRectangle);
                preview.Save("match-page.png",ImageFormat.Png);
            }
            ShowCompanion(false);
            if(matchPage.Visible || !Surface.Visible)throw new Exception("match navigation");
        }
    }
}
