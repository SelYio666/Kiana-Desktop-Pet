using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

partial class Pet {
    enum Reaction { Heart, Shy, Pout, Snack }
    const int ReactionBase=10;
    static readonly string[] ReactionNames={"比心","害羞捂脸","鼓脸抱臂","投喂饭团"};
    static readonly int[] ReactionMoods={7,2,4,8};
    static readonly string[] MakeUpLines={"好啦，不生气了！","看在饭团的份上，和好啦！"};
    bool makeUp;
    static readonly string[] HeartLines={"舰长，接好啦！","嘿嘿，这颗心送给你！"};
    static readonly string[] SnackLines={"唔！再来一个！","好吃！下一个咱们一人一半。"};
    static readonly string[] BlushLines={"唔……不许偷看！","我的脸有那么红吗？"};
    static readonly string[] SulkLines={"哼，快来哄哄我！","这回得两个饭团才行！"};
    readonly Bitmap[,] reactionArt=new Bitmap[3,8];
    bool Reacting {get{return pose>=ReactionBase && pose<GestureBase;}}
    Reaction CurrentReaction {get{return (Reaction)((pose-ReactionBase)/2);}}
    void LoadReactions(){
        // Columns are gestures, rows are phases. Register both rows on the same baseline.
        string[] sheets={"q-reactions","full-reactions","desk-reactions"};
        int[] fullLeft={26,327,634,941};
        for(int j=0;j<3;j++)
        using(var b=new Bitmap(Resource(sheets[j]))){
            for(int i=0;i<4;i++)for(int k=0;k<2;k++){
                reactionArt[j,2*i+k]=j==0?Cut(b,384*i+13,512*k+8,367,490):
                    j==1?Cut(b,fullLeft[i],627*k+10,292,594):
                    Cut(b,543*i+38,362*k+1,471,352);
            }
        }
    }
    bool Shortcut(MouseButtons button,Keys modifiers){
        if(button==MouseButtons.Left && modifiers==Keys.Control){pendingTap=false;OpenMatch();}
        else if(button==MouseButtons.Middle)React(Reaction.Snack);
        else if(button==MouseButtons.Left && modifiers==Keys.Shift)React(Reaction.Heart);
        else return false;
        return true;
    }
    void React(Reaction kind,bool fromStreak=false){
        if(folded || held)return;
        int index=(int)kind;
        bool peace=kind==Reaction.Snack && bonding && !sleep && mood==4 && Now-lastContact<=8 &&
            (lastKind==1 || lastKind==3+(int)Reaction.Pout);
        if(!fromStreak)Contact(3+index,Now,ReactionMoods[index]);
        Act(ReactionBase+2*index,kind==Reaction.Heart?4.45:kind==Reaction.Snack?3.2:2.65,false);
        makeUp=peace;
        timer.Interval=FrameInterval();
        switch(kind){
            case Reaction.Heart: Respond(HeartLines);break;
            case Reaction.Shy: Respond(fromStreak?ShyLines:BlushLines);break;
            case Reaction.Pout: Respond(fromStreak?PokeLines:SulkLines);break;
            case Reaction.Snack: Respond(SnackLines);break;
        }
    }
    void EndAction(){
        if(makeUp && bonding && Reacting && CurrentReaction==Reaction.Snack){
            PulseMood(7);
            Act(ReactionBase,4.45,false);
            Respond(MakeUpLines);
        }else{StopMotion();Repaint();}
    }
    bool AdvanceReaction(double t){
        // Select by elapsed time so slow frames never delay the next gesture.
        Reaction kind=CurrentReaction;
        bool second;
        switch(kind){
            case Reaction.Snack: second=(t>=.48 && t<1.17) || t>=1.74;break;
            case Reaction.Shy: second=t>=.48 && t<2.05;break;
            case Reaction.Pout: second=t>=.68;break;
            default: second=t>=.40;break;
        }
        int target=ReactionBase+2*(int)kind+(second?1:0);
        if(pose==target)return false;
        pose=target;Repaint();return true;
    }
    void DrawReaction(Graphics g,double t){
        Reaction kind=CurrentReaction;
        if(kind==Reaction.Heart){Hearts(g,t-.33);Hearts(g,t-1.08);return;}
        if(kind==Reaction.Snack){
            double bite=t<1.74?t-.48:t-1.74;
            if(bite>=0 && bite<1.25)Shine(g,bite);
            return;
        }
        g.SmoothingMode=SmoothingMode.AntiAlias;
        float x=frame.Width*.5f,y=frame.Height-height*(form==1?.88f:form==0?.74f:.69f);
        float offset=height*(form==1?.133f:form==0?.26f:.39f);
        float pulse=(float)(Math.Min(1,Math.Min(t,2.65-t)*5)*(.92+.08*Math.Cos(12*t)));
        if(pulse<=0)return;
        float r=pulse*Math.Min(22,Math.Max(9,height*(form==1?.05f:.082f)));
        bool shy=kind==Reaction.Shy;
        using(var line=new Pen(shy?Color.FromArgb(248,115,157):Color.FromArgb(229,71,108),r*.24f))
        using(var outline=new Pen(Color.White,r*.44f)){
            line.StartCap=line.EndCap=outline.StartCap=outline.EndCap=LineCap.Round;
            foreach(Pen p in new[]{outline,line}){
                if(shy){
                    for(int side=-1;side<=1;side+=2)
                    for(int i=-1;i<=1;i++){
                        float dx=x+side*offset+i*r*.47f;
                        g.DrawLine(p,dx-.14f*r,y+.28f*r,dx+.14f*r,y-.28f*r);
                    }
                }else{
                    for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2){
                        float cx=x+offset,cy=y-r;
                        g.DrawBezier(p,cx+i*r*.21f,cy+j*r,cx+i*r*.22f,cy+j*r*.28f,
                            cx+i*r*.28f,cy+j*r*.22f,cx+i*r,cy+j*r*.21f);
                    }
                }
            }
        }
    }
}
