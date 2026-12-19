using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;

partial class Pet {
    sealed partial class SettingsWindow {
        readonly Panel journal=new Panel();
        Panel progress;
        Label rankLabel,scoreLabel,statusLabel,perkLabel,clockTip;
        PictureBox portrait;
        Switch growth,daytime;
        Button five,journalFinish;

        T PageControl<T>(T c,int x,int y,int w,int h) where T:Control{
            c.SetBounds(U(x),U(y),U(w),U(h));
            journal.Controls.Add(c);
            return c;
        }
        Label PageText(string caption,int x,int y,int width,int size,bool bold){
            return PageControl(new Label{Text=caption,Font=Type(size,bold),
                TextAlign=ContentAlignment.MiddleLeft,ForeColor=bold?Ink:Muted},x,y,width,30);
        }
        Button PageButton(string text,int x,int width){
            var b=PageControl(new Button{Text=text,Cursor=Cursors.Hand,FlatStyle=FlatStyle.Flat,
                ForeColor=Accent,BackColor=Lavender},x,505,width,40);
            b.FlatAppearance.BorderSize=0;return b;
        }
        void CreateJournal(){
            journal.Dock=DockStyle.Fill;journal.Visible=false;Controls.Add(journal);
            var header=PageControl(new Panel{BackColor=Lavender},0,0,500,145);
            portrait=new PictureBox{SizeMode=PictureBoxSizeMode.Zoom,Left=U(275),Top=U(11),
                Width=U(210),Height=U(134)};
            header.Controls.Add(portrait);
            header.Controls.Add(new Label{Text="相伴手记",Font=Type(23,true),ForeColor=Ink,
                Left=U(24),Top=U(30),Width=U(230),Height=U(40)});
            statusLabel=new Label{Font=Type(15),ForeColor=Accent,Left=U(25),Top=U(85),
                Width=U(245),Height=U(30)};
            header.Controls.Add(statusLabel);
            rankLabel=PageText("",25,163,293,18,true);
            scoreLabel=PageText("",315,163,158,14,false);
            scoreLabel.TextAlign=ContentAlignment.MiddleRight;scoreLabel.ForeColor=Accent;
            var track=PageControl(new Panel{BackColor=Lavender},27,207,446,9);
            progress=new Panel{BackColor=Accent,Height=track.Height};track.Controls.Add(progress);
            perkLabel=PageText("",26,224,450,14,false);
            PageControl(new Panel{BackColor=Color.FromArgb(227,222,238)},27,270,446,1);
            growth=PageControl(new Switch("好感度与连续互动"){Font=Type(16,true)},27,282,447,41);
            PageText("摸头、投喂或击掌都能增进好感。离线不会扣分。",26,323,450,13,false);
            growth.CheckedChanged+=delegate{
                if(syncing)return;
                pet.bonding=growth.Checked;pet.lastKind=-1;pet.streak=0;
                UpdateJournal();
            };
            daytime=PageControl(new Switch("分时问候"){Font=Type(16,true)},27,366,447,41);
            clockTip=PageText("",26,407,450,13,false);
            daytime.CheckedChanged+=delegate{if(!syncing)pet.clockGreetings=daytime.Checked;};
            var reactions=PageButton("表情与投喂",26,122);
            reactions.SetBounds(U(26),U(450),U(447),U(38));
            reactions.Click+=delegate{ShowReactions();};
            var back=PageButton("‹  桌宠设置",26,130);
            back.Click+=delegate{ShowCompanion(false);};
            five=PageButton("和她击掌",185,130);
            five.Click+=delegate{pet.HighFive();UpdateJournal();};
            journalFinish=PageButton("完成",356,118);
            journalFinish.ForeColor=Color.White;journalFinish.BackColor=Accent;
            journalFinish.Click+=delegate{Close();};
        }
        public void ShowJournal(){
            dailyPage.Visible=matchPage.Visible=reactionPage.Visible=companionPage.Visible=Surface.Visible=false;
            journal.Visible=true;journal.BringToFront();
            AcceptButton=CancelButton=journalFinish;
            UpdateJournal();
        }
        public void UpdateJournal(){
            if(!journal.Visible)return;
            bool old=syncing;syncing=true;
            try{
                int tier=pet.Rank;bool max=tier==Marks.Length-1;
                int goal=Marks[max?tier:tier+1];
                bool asleep=pet.sleep || pet.pose==3;
                statusLabel.Text="琪亚娜   /   "+pet.MoodText;
                int emotion=pet.bonding && pet.Now<pet.moodEnd?pet.mood:0;
                int gesture=Array.IndexOf(ReactionMoods,emotion);
                portrait.Image=asleep?pet.art[2][3]:pet.DoingDaily?pet.dailyArt[2,pet.pose-DailyBase]:
                    pet.Gesturing?pet.gameArt[2,pet.pose-GestureBase]:
                    emotion==9 && !pet.Reacting?pet.gameArt[2,(int)Gesture.Tears]:pet.Reacting?pet.reactionArt[2,pet.pose-ReactionBase]:
                    gesture>=0?pet.reactionArt[2,gesture*2+1]:
                    pet.art[2][emotion==0?0:emotion==1 || emotion==5?1:2];
                rankLabel.Text="Lv. "+(tier+1)+"    "+Titles[tier];
                scoreLabel.Text="好感度   "+pet.points+" / "+goal;
                progress.Width=(int)Math.Round(progress.Parent.Width*pet.points/(double)goal);
                perkLabel.Text=max?"已解锁全部互动特效":String.Format("再获 {0} 点，解锁「{1}」",goal-pet.points,Perks[tier+1]);
                growth.Checked=pet.bonding;daytime.Checked=pet.clockGreetings;
                clockTip.Text=pet.quiet?"安静模式已开启，分时问候已暂停。":"清晨、午间、下午、傍晚和深夜各问候一次，睡着时不打扰。";
                five.Enabled=pet.Visible && !asleep && !pet.held;
                five.Text=asleep?"她睡着啦":!pet.Visible?"桌宠已隐藏":"和她击掌";
            }finally{syncing=old;}
        }
        void TestJournal(){
            ShowJournal();
            growth.Checked=false;
            if(pet.bonding)throw new Exception("pause bonding");
            growth.Checked=true;daytime.Checked=true;
            pet.points=22;pet.PulseMood(1);UpdateJournal();
            if(!pet.clockGreetings || !rankLabel.Text.Contains(Titles[2]))throw new Exception("journal options");
        }
        public void TestJournalLive(){
            ShowJournal();
            pet.points=21;pet.lastPointAt=-100;
            daytime.Checked=true;UpdateJournal();
            five.PerformClick();
            if(pet.points!=22 || pet.mood!=5 || !pet.BubbleVisible ||
                !scoreLabel.Text.Contains("22 / 30") || !statusLabel.Text.Contains("兴奋"))
                throw new Exception("high five");
            using(var preview=new Bitmap(ClientSize.Width,ClientSize.Height)){
                journal.DrawToBitmap(preview,ClientRectangle);
                preview.Save("journal-preview.png",ImageFormat.Png);
            }
        }
    }
}
