using System;
using System.Drawing;
using System.Windows.Forms;

partial class Pet {
    sealed partial class SettingsWindow {
        readonly Panel dailyPage=new Panel();
        readonly Choice[] activities=new Choice[4];
        readonly Button[] frequency=new Button[3];
        Label dailyStatus,dailyHint;
        Button pin,finishDaily;
        T DailyControl<T>(T c,int x,int y,int width,int height) where T:Control{
            c.SetBounds(U(x),U(y),U(width),U(height));
            dailyPage.Controls.Add(c);return c;
        }
        Button DailyButton(string name,int x,int y,int width){
            var b=DailyControl(new Button{Text=name,FlatStyle=FlatStyle.Flat,BackColor=Lavender,
                Cursor=Cursors.Hand,ForeColor=Accent},x,y,width,38);
            b.FlatAppearance.BorderSize=0;return b;
        }
        void CreateDailyPage(){
            dailyPage.Dock=DockStyle.Fill;
            dailyPage.Visible=false;
            Controls.Add(dailyPage);
            DailyControl(new Label{Text="日常陪伴",Font=Type(22,true),ForeColor=Ink,
                TextAlign=ContentAlignment.MiddleLeft},24,15,184,36);
            dailyStatus=DailyControl(new Label{Font=Type(14),ForeColor=Accent,
                TextAlign=ContentAlignment.MiddleRight},211,16,263,36);
            for(int i=0;i<4;i++){
                int index=i;
                var card=activities[i]=DailyControl(new Choice(DailyNames[i],pet.dailyArt[2,i*2]){
                    Font=Type(16,true),AccessibleDescription=DailyHints[i]},24+(i%2)*232,61+(i/2)*158,220,150);
                card.Click+=delegate{
                    if(pet.DoingDaily && (int)pet.Activity==index){
                        if(!pet.breakShowing)pet.DismissBubble();
                        pet.StopMotion();pet.Repaint();
                    }else pet.StartDaily((Daily)index,false);
                    UpdateDaily();
                };
            }
            dailyHint=DailyControl(new Label{Font=Type(14),ForeColor=Accent,
                TextAlign=ContentAlignment.MiddleCenter},14,376,472,34);
            DailyControl(new Panel{BackColor=Lavender},26,421,448,1);
            DailyControl(new Label{Text="自动日常",Font=Type(16,true),ForeColor=Ink,
                TextAlign=ContentAlignment.MiddleLeft},26,441,122,38);
            string[] labels={"关闭","偶尔","经常"};
            for(int i=0;i<3;i++){
                int rate=i;
                frequency[i]=DailyButton(labels[i],160+i*108,441,98);
                frequency[i].Click+=delegate{pet.SetDailyRate(rate);UpdateDaily();};
            }
            var back=DailyButton("‹  陪伴设置",26,505,130);
            back.Click+=delegate{ShowCompanion(true);};
            pin=DailyButton("保持动作",185,505,130);
            pin.Click+=delegate{pet.PinDaily();UpdateDaily();};
            finishDaily=DailyButton("完成",356,505,118);
            finishDaily.BackColor=Accent;finishDaily.ForeColor=Color.White;
            finishDaily.Click+=delegate{Close();};
        }
        public void ShowDaily(){
            matchPage.Visible=reactionPage.Visible=companionPage.Visible=journal.Visible=Surface.Visible=false;
            dailyPage.Visible=true;dailyPage.BringToFront();
            AcceptButton=CancelButton=finishDaily;
            lastDailyState=-1;UpdateDaily();
        }
        int lastDailyState=-1;
        public void UpdateDaily(){
            if(!dailyPage.Visible)return;
            int current=pet.DoingDaily?(int)pet.Activity:-1;
            int state=pet.dailyRate+4*(current+1)+(pet.DailyPinned?32:0)+(pet.quiet?64:0)+
                (pet.Visible?128:0)+(pet.held?256:0)+(pet.sleep || pet.pose==3?512:0);
            if(lastDailyState==state)return;
            lastDailyState=state;
            bool ready=pet.CanPlay;
            for(int i=0;i<4;i++){
                activities[i].Enabled=ready;
                activities[i].Selected=i==current;
                activities[i].Invalidate();
            }
            SelectInterval(frequency,new[]{0,1,2},pet.dailyRate);
            pin.Enabled=ready && current>=0;
            pin.Text=pet.DailyPinned?"解除保持":"保持动作";
            dailyStatus.Text=!pet.Visible?"请先显示桌宠":pet.held?"松开后可互动":!ready?"请先叫醒她":
                current>=0?DailyNames[current]+(pet.DailyPinned?"   ·   保持中":"   ·   再点结束"):
                pet.quiet?"安静模式下仅可点播":"点击图片，陪她玩一会儿";
            dailyHint.Text=current>=0?"点一下她的身体，"+DailyHints[current]+"。":
                "选好动作后，点她的身体看看有什么回应。";
        }
    }
}
