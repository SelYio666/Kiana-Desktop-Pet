using System;
using System.Drawing;
using System.Windows.Forms;

partial class Pet {
    // Rock beats scissors, scissors beat paper, paper beats rock.
    enum Hand { Rock, Scissors, Paper }
    enum Gesture { Ready, Rock, Scissors, Paper, Cheer, Tears, Shrug, Praise }
    static readonly string[] HandNames={"石头","剪刀","布"};
    static readonly string[] GestureNames={"欢呼","揉眼睛","摊手","点赞"};
    static readonly string[][] GestureLines={
        new[]{"耶！本小姐赢啦！","嘿嘿，看到我的实力了吧！"},
        new[]{"呜，再来一局嘛！","就差那么一点点……"},
        new[]{"咦？我们想到一起了！","怎么这么有默契呀？"},
        new[]{"舰长，干得漂亮！","厉害！这回我服啦。"}
    };
    const int GestureBase=20;
    readonly Bitmap[,] gameArt=new Bitmap[3,8];
    bool Gesturing {get{return pose>=GestureBase && pose<DailyBase;}}
    readonly Match match=new Match();
    bool roundPlaying;
    sealed class Match {
        readonly Random picks=new Random();
        public Hand Next {get;private set;}
        public Hand Player {get;private set;}
        public Hand Kiana {get;private set;}
        public int Wins,Losses,Rounds;
        public double Started;
        public bool Finished {get{return Wins==2 || Losses==2;}}
        public int Outcome {get{return Compare(Player,Kiana);}}
        public Match(){Reset();}
        Hand Pick(){return (Hand)picks.Next(3);}
        public void Reset(){
            Wins=Losses=Rounds=0;
            Next=Pick();
        }
        public static int Compare(Hand player,Hand kiana){
            if(player==kiana)return 0;
            return ((int)player+1)%3==(int)kiana?1:-1;
        }
        public bool Play(Hand hand,double now){
            if(Finished || Busy(now))return false;
            Started=now;
            Player=hand;Kiana=Next;Rounds++;
            if(Outcome>0)Wins++;
            if(Outcome<0)Losses++;
            Next=Pick();
            return true;
        }
        public bool Busy(double now){return Rounds!=0 && now-Started<1.8;}
        public Gesture At(double now){
            double t=now-Started;
            if(Rounds==0 || t<.65)return Gesture.Ready;
            if(t<1.8)return Gesture.Rock+(int)Kiana;
            if(Outcome==0)return Gesture.Shrug;
            if(Outcome<0)return Gesture.Cheer;
            return Finished && t>=2.8?Gesture.Praise:Gesture.Tears;
        }
    }

    void LoadGameArt(){
        string[] sheets={"q-guess","full-guess","desk-guess"};
        for(int j=0;j<3;j++)
        using(var b=new Bitmap(Resource(sheets[j]))){
            for(int k=0;k<8;k++){
                int col=k%4,row=k/4;
                gameArt[j,k]=j==0?Cut(b,384*col+10,512*row+2,365,497):
                    j==1?Cut(b,314*col+5,627*row+6,306,612):
                    Cut(b,543*col+30,362*row,485,354);
            }
        }
    }
    void OpenMatch(){OpenSettings();settings.ShowMatch();}
    bool CanPlay {get{return Visible && !held && !folded && !sleep && pose!=3;}}
    bool PlayHand(Hand hand){
        if(!CanPlay || !match.Play(hand,Now))return false;
        if(!breakShowing)DismissBubble();
        Contact(7,Now);
        Act(GestureBase,match.Finished?4.5:3.5,false);
        roundPlaying=true;timer.Interval=FrameInterval();
        return true;
    }
    void RestartMatch(){
        if(match.Busy(Now))return;
        if(roundPlaying){StopMotion();Repaint();}
        match.Reset();
    }
    void Express(Gesture gesture){
        if(held || folded || !Visible)return;
        Contact(8,Now,GestureMood(gesture));
        Act(GestureBase+(int)gesture,2.5,gesture==Gesture.Cheer || gesture==Gesture.Praise);
        Respond(GestureLines[gesture-Gesture.Cheer]);
    }
    static int GestureMood(Gesture gesture){
        return gesture==Gesture.Cheer?5:gesture==Gesture.Tears?9:gesture==Gesture.Shrug?3:1;
    }
    bool AdvanceHand(double now){
        Gesture gesture=match.At(now);
        if(gesture<=((Gesture)(pose-GestureBase)))return false;
        pose=GestureBase+(int)gesture;
        if(gesture>=Gesture.Cheer){
            PulseMood(GestureMood(gesture));
            if(gesture==Gesture.Cheer || gesture==Gesture.Praise)fxEnd=now+.95;
            if(!(gesture==Gesture.Tears && match.Finished))Respond(GestureLines[gesture-Gesture.Cheer]);
        }
        Repaint();return true;
    }
    void AddExpressions(ToolStripMenuItem actions){
        actions.DropDownItems.Add(new ToolStripSeparator());
        for(int i=0;i<4;i++){
            Gesture gesture=Gesture.Cheer+i;
            var command=Item(GestureNames[i],delegate{Express(gesture);});
            command.Enabled=Visible && !held;
            actions.DropDownItems.Add(command);
        }
    }
}
