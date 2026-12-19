using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

partial class Pet {
    void CheckReactions(){
        string saved=Preferences();
        bonding=true;points=0;lastPointAt=-100;
        using(var preview=new Bitmap(1120,950))
        using(var g=Graphics.FromImage(preview))
        using(var font=new Font("Microsoft YaHei UI",23,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var center=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center}){
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.Clear(Color.FromArgb(36,30,57));
            for(int i=0;i<4;i++){
                int x=i*280;
                using(var bg=new LinearGradientBrush(new Rectangle(x,0,280,950),
                    Color.FromArgb(75,58,105),Color.FromArgb(43,35,68),90f))
                    g.FillRectangle(bg,x+4,5,272,940);
                g.DrawString(ReactionNames[i],font,Brushes.Lavender,new RectangleF(x,10,280,53),center);
            }
            for(int j=0;j<3;j++){
                SetForm(j);ScaleBy(100);
                for(int i=0;i<4;i++){
                    React((Reaction)i);
                    if(!Reacting || Playing!=(i==0) || (Playing && active.Count!=80) || pose!=ReactionBase+i*2 || mood!=ReactionMoods[i] ||
                        AdvanceReaction(.15) || !AdvanceReaction(.9))throw new Exception("reaction "+i);
                    if(frame.GetPixel(0,0).A!=0 || cachedPose!=pose || frame.Width-height/3>2*Half+4)
                        throw new Exception("reaction bounds "+j);
                    using(var layer=(Bitmap)frame.Clone()){
                        using(var fx=Graphics.FromImage(layer))DrawReaction(fx,.9);
                        int floor=j==0?299:j==1?716:931;
                        double scale=Math.Min(267.0/layer.Width,(j==0?235:j==1?412:206.0)/layer.Height);
                        int w=(int)(layer.Width*scale),h=(int)(layer.Height*scale);
                        g.DrawImage(layer,i*280+(280-w)/2,floor-h,w,h);
                    }
                    if(i==3 && (!AdvanceReaction(1.36) || !AdvanceReaction(2)))throw new Exception("second bite");
                    if(i==1 && !AdvanceReaction(2.23))throw new Exception("peek");
                }
                PetHead();PetHead();PetHead();
                if(!Reacting || CurrentReaction!=Reaction.Shy || mood!=2)throw new Exception("blush");
                Wave();Wave();Wave();
                if(!Reacting || CurrentReaction!=Reaction.Pout || mood!=4)throw new Exception("pout");
                Rest(true);
                if(Reacting || !Playing || !sleep)throw new Exception("reaction sleep");
            }
            preview.Save("reactions.png",ImageFormat.Png);
        }
        if(points!=1)throw new Exception("reaction cooldown");
        ReadPreferences(saved);lastContact=lastPointAt=-100;SetForm(form);ResetHome();
    }
    void CheckLiveReactions(){
        SetQuiet(true);SetForm(0);chatBubbles=true;bonding=false;
        int score=points;
        if(Shortcut(MouseButtons.Left,Keys.None) || !Shortcut(MouseButtons.Left,Keys.Shift) ||
            !Reacting || CurrentReaction!=Reaction.Heart || BubbleVisible)throw new Exception("heart shortcut");
        if(!Shortcut(MouseButtons.Middle,Keys.None) || CurrentReaction!=Reaction.Snack ||
            points!=score || BubbleVisible)throw new Exception("feed shortcut");
        start=Now-.81;TickPet();
        if(pose!=ReactionBase+7 || previousFrame!=null)throw new Exception("snack keyframe");
        until=Now-.1;TickPet();
        if(pose!=0 || !Playing)throw new Exception("reaction exit");
        SetQuiet(false);bonding=true;
        using(var panel=new SettingsWindow(this)){
            panel.ShowInTaskbar=false;
            panel.Location=new Point(SystemInformation.VirtualScreen.Left-panel.Width-10,0);
            panel.Show();panel.TestReactionsLive();
        }
        if(!BubbleVisible || mood!=8 || !makeUp)throw new Exception("snack response");
        score=points;lastPointAt=-100;
        until=Now-.01;TickPet();
        if(!Reacting || CurrentReaction!=Reaction.Heart || makeUp || points!=score || mood!=7)
            throw new Exception("make up");
        React(Reaction.Pout);lastContact=Now-9;React(Reaction.Snack);
        if(makeUp)throw new Exception("expired combo");
        React(Reaction.Pout);React(Reaction.Snack);
        Point p=new Point(px,py-height/2);
        Press(p);Motion(new Point(px-15,p.Y));
        if(Reacting || makeUp || !drag || ActionCode!=2)throw new Exception("interrupt gesture");
        lastMove=Now-1;ReleasePet();
        React(Reaction.Heart);SetForm(2);
        if(Reacting || BubbleVisible)throw new Exception("interrupt form");
    }
}
