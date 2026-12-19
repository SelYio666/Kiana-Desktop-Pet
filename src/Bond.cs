using System;

partial class Pet {
    static readonly int[] Marks={0,5,15,30,60};
    static readonly string[] Titles={"初次见面","渐渐熟悉","值得信赖","最好的搭档","永远的陪伴"};
    static readonly string[] Perks={"轻触回应","专属问候","双倍爱心","紫晶星光","星光与爱心"};
    static readonly string[] Moods={"自在","开心","害羞","惊讶","小生气","兴奋","困倦","甜蜜","满足","委屈"};
    static readonly string[] MorePats={"再摸一下，就一下！","唔，舰长的手好暖。"};
    static readonly string[] ShyLines={"好啦好啦，头冠要歪啦！","舰长，我会不好意思的。"};
    static readonly string[] PokeLines={"哎呀，怎么又戳我！","再戳就换我来啦。"};
    static readonly string[] CloseLines={"今天想和舰长多待一会儿。","有你在，去月球也不怕！","嘿，我们可是最佳搭档！"};
    static readonly string[] Greetings={
        "夜深啦，我把月亮留给你。","早呀！一起去吃早餐吧！","到饭点了，今天吃什么？",
        "下午好！分你一口小蛋糕。","晚上好，今天辛苦啦！"
    };
    bool bonding=true,clockGreetings;
    int points,mood,lastSlot=-1,lastKind=-1,streak;
    double moodEnd,lastContact=-100,lastPointAt=-100;
    int Rank {get{return RankOf(points);}}
    static int RankOf(int value){
        int rank=0;
        while(rank+1<Marks.Length && value>=Marks[rank+1])rank++;
        return rank;
    }
    string MoodText {
        get{
            if(sleep || pose==3)return "睡梦中";
            if(!bonding)return "成长已暂停";
            return Moods[Now<moodEnd?mood:0];
        }
    }
    static int Slot(DateTime time){
        int h=time.Hour;
        return (int)(time.Date.Ticks/TimeSpan.TicksPerDay)*5+
            (h<6?0:h<11?1:h<14?2:h<18?3:4);
    }
    void ReadBond(int[] n){
        points=n.Length>=23?Bound(n[18],0,60):0;
        bonding=n.Length<23 || n[19]!=0;
        clockGreetings=n.Length>=23 && n[20]==1;
        lastSlot=n.Length>=23?n[21]:-1;
        mood=n.Length>=23?Bound(n[22],0,Moods.Length-1):0;
        moodEnd=mood==0?0:Now+45;
    }
    void OpenJournal(){OpenSettings();settings.ShowJournal();}
    void PulseMood(int value){
        if(!bonding)return;
        mood=value;moodEnd=Now+45;
    }
    int Contact(int kind,double now,int emotion=5){
        if(!bonding)return 1;
        streak=lastKind==kind && now-lastContact<=5?Math.Min(3,streak+1):1;
        lastKind=kind;lastContact=now;
        PulseMood(kind==0?(streak>=3?2:1):kind==1?(streak>=3?4:streak==2?3:1):emotion);
        if(now-lastPointAt>=20 && points<60){
            points++;lastPointAt=now;Save();
        }
        return streak;
    }
    void GreetByTime(DateTime local){
        if(!clockGreetings || !Visible || quiet || menu.Visible || pendingTap || held ||
            sleep || pose!=0 || flight>0 || Sliding || folded || tossing || BubbleVisible || manualHidden || hiddenForFullscreen)return;
        int slot=Slot(local);
        if(slot==lastSlot)return;
        lastSlot=slot;
        int part=slot%5;
        PulseMood(part==0?6:1);
        if(part!=0)Act(1,2,false);
        Say(Greetings[part],6,false);
        Save();
    }
    void Wave(){
        int count=Contact(1,Now);
        if(count>=3){
            React(Reaction.Pout,true);
        }else{
            Act(form==0 && (++taps%2==0)?5:1,1.65,true);
            Respond(bonding && Rank>=1?CloseLines:WaveLines);
        }
    }
    void HighFive(){
        if(!Visible || sleep || pose==3 || held)return;
        Contact(2,Now);
        Act(form==0?5:1,1.9,true);
        Respond(bonding && Rank>=1?CloseLines:WaveLines);
    }
    void CheckBond(){
        string saved=Preferences();
        ReadPreferences("0,100,100,100,250,350,0,1,4,1,1,100,0,0,0,0,0,0");
        if(!bonding || points!=0 || clockGreetings)throw new Exception("bond migration");
        if(Contact(0,0)!=1 || Contact(0,2)!=2 || Contact(0,5)!=3 || mood!=2 || points!=1)
            throw new Exception("pat streak");
        if(Contact(0,12)!=1 || Contact(1,13)!=1)throw new Exception("streak reset");
        SetForm(1);
        if(Contact(1,14)!=1 || points!=1)throw new Exception("streak across forms");
        for(int i=1;i<=65;i++)Contact(2,20*i);
        if(points!=60 || Rank!=4 || RankOf(14)!=1 || RankOf(30)!=3)throw new Exception("levels");
        points=15;bonding=false;Contact(0,2000);
        if(points!=15)throw new Exception("paused bonding");
        clockGreetings=true;
        DateTime date=new DateTime(2026,1,1);
        int[] hours={0,6,11,14,18};
        for(int i=0;i<5;i++)if(Slot(date.AddHours(hours[i]))%5!=i)throw new Exception("clock slot");
        lastSlot=Slot(date);string state=Preferences();ReadPreferences(saved);ReadPreferences(state);
        if(points!=15 || Rank!=2 || bonding || !clockGreetings || lastSlot!=Slot(date))throw new Exception("bond save");
        ReadPreferences(saved);lastContact=lastPointAt=-100;lastKind=-1;streak=0;ResetHome();
    }
    void CheckLiveGreetings(){
        Rest(false);clockGreetings=true;DateTime morning=new DateTime(2026,1,1,8,0,0);
        GreetByTime(morning);
        if(BubbleVisible)throw new Exception("quiet greeting");
        SetQuiet(false);GreetByTime(morning);
        if(!BubbleVisible || lastSlot!=Slot(morning))throw new Exception("missing greeting");
        Rest(false);GreetByTime(morning.AddMinutes(20));
        if(BubbleVisible)throw new Exception("duplicate greeting");
        GreetByTime(morning.AddHours(4));
        if(!BubbleVisible)throw new Exception("next greeting");
        Rest(false);
        using(var panel=new SettingsWindow(this)){
            panel.ShowInTaskbar=false;
            panel.Location=new System.Drawing.Point(System.Windows.Forms.SystemInformation.VirtualScreen.Left-panel.Width-10,0);
            panel.Show();panel.TestJournalLive();
        }
    }
}
