using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;

partial class Pet {
    void OpenReactions(){OpenSettings();settings.ShowReactions();}
    sealed partial class SettingsWindow {
        readonly Panel reactionPage=new Panel();
        readonly Choice[] gestures=new Choice[4];
        Label reactionStatus,reactionHint;
        Button reactionDone;
        void CreateReactionPage(){
            reactionPage.Dock=DockStyle.Fill;reactionPage.Visible=false;
            Controls.Add(reactionPage);
            reactionPage.Controls.Add(new Label{Text="表情与投喂",Font=Type(22,true),ForeColor=Ink,
                Bounds=new Rectangle(U(24),U(20),U(240),U(36))});
            reactionStatus=new Label{ForeColor=Accent,Font=Type(14),TextAlign=ContentAlignment.MiddleRight,
                Bounds=new Rectangle(U(215),U(19),U(258),U(34))};
            reactionPage.Controls.Add(reactionStatus);
            string[] hints={"Shift + 左键","连续摸头三次","连续点身体三次","按下鼠标滚轮"};
            for(int i=0;i<4;i++){
                int index=i,x=24+232*(i%2),y=64+201*(i/2);
                var card=gestures[i]=new Choice(ReactionNames[i],pet.reactionArt[2,2*i+1]){
                    Font=Type(16,true),AccessibleDescription=hints[i]};
                card.SetBounds(U(x),U(y),U(219),U(164));
                card.Click+=delegate{pet.React((Reaction)index);UpdateReactions();};
                reactionPage.Controls.Add(card);
                reactionPage.Controls.Add(new Label{Text=hints[i],Font=Type(13),ForeColor=Muted,
                    TextAlign=ContentAlignment.MiddleCenter,Bounds=new Rectangle(U(x),U(y+163),U(219),U(28))});
            }
            reactionHint=new Label{Font=Type(13),ForeColor=Accent,TextAlign=ContentAlignment.MiddleCenter,
                Bounds=new Rectangle(U(20),U(459),U(460),U(30))};
            reactionPage.Controls.Add(reactionHint);
            var back=new Button{Text="‹  相伴手记",FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,
                BackColor=Lavender,ForeColor=Accent,Bounds=new Rectangle(U(26),U(505),U(130),U(40))};
            back.FlatAppearance.BorderSize=0;
            back.Click+=delegate{ShowJournal();};
            reactionPage.Controls.Add(back);
            var play=new Button{Text="和她猜拳",FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,
                BackColor=Lavender,ForeColor=Accent,Bounds=new Rectangle(U(185),U(505),U(130),U(40))};
            play.FlatAppearance.BorderSize=0;
            play.Click+=delegate{ShowMatch();};
            reactionPage.Controls.Add(play);
            reactionDone=new Button{Text="完成",FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,
                BackColor=Accent,ForeColor=Color.White,Bounds=new Rectangle(U(356),U(505),U(118),U(40))};
            reactionDone.FlatAppearance.BorderSize=0;
            reactionDone.Click+=delegate{Close();};
            reactionPage.Controls.Add(reactionDone);
        }
        public void ShowReactions(){
            dailyPage.Visible=matchPage.Visible=companionPage.Visible=journal.Visible=Surface.Visible=false;
            reactionPage.Visible=true;reactionPage.BringToFront();
            AcceptButton=CancelButton=reactionDone;
            UpdateReactions();
        }
        public void UpdateReactions(){
            if(!reactionPage.Visible)return;
            reactionHint.Text=pet.bonding?"她鼓脸后，试试在 8 秒内喂她一个饭团。":"在相伴手记开启连续互动，就能用三次轻点触发表情。";
            bool ready=pet.Visible && !pet.folded && !pet.held;
            reactionStatus.Text=!pet.Visible?"请先显示桌宠":pet.folded?"请先展开桌宠":
                pet.held?"松开后可互动":pet.forms[pet.form]+"   /   "+(pet.Reacting?
                ReactionNames[(int)pet.CurrentReaction]:pet.bonding?"点击图片互动":"连续互动已暂停");
            for(int i=0;i<4;i++){
                gestures[i].Enabled=ready;
                bool active=pet.Reacting && (int)pet.CurrentReaction==i;
                if(gestures[i].Selected!=active){gestures[i].Selected=active;gestures[i].Invalidate();}
            }
        }
        public void TestReactionsLive(){
            ShowReactions();
            for(int i=0;i<4;i++){
                gestures[i].PerformClick();
                if(!pet.Reacting || (int)pet.CurrentReaction!=i || !gestures[i].Selected)
                    throw new Exception("reaction button "+i);
            }
            using(var preview=new Bitmap(ClientSize.Width,ClientSize.Height)){
                reactionPage.DrawToBitmap(preview,ClientRectangle);
                preview.Save("reaction-page.png",ImageFormat.Png);
            }
            ShowJournal();
            if(reactionPage.Visible || portrait.Image!=pet.reactionArt[2,6])throw new Exception("reaction journal");
            ShowCompanion(false);
            if(!Surface.Visible || journal.Visible || reactionPage.Visible)throw new Exception("reaction navigation");
        }
    }
}
