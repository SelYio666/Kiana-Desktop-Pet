using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;

partial class Pet {
    sealed partial class SettingsWindow {
        readonly Panel companionPage=new Panel();
        readonly Button[] napButtons=new Button[NapOptions.Length];
        readonly Button[] breakButtons=new Button[BreakOptions.Length];
        Switch conversation;
        Label countdown;
        Button finish;
        IButtonControl mainFinish;

        T AddOption<T>(T control,int x,int y,int w,int h) where T:Control{
            control.SetBounds(U(x),U(y),U(w),U(h));
            companionPage.Controls.Add(control);
            return control;
        }
        Label Info(string text,int y,bool title=false){
            return AddOption(new Label{Text=text,TextAlign=ContentAlignment.MiddleLeft,AutoSize=false,
                Font=Type(title?16:13,title),ForeColor=title?Ink:Muted},26,y,448,28);
        }
        Button ActionButton(string text,int x,int y,int w){
            var result=AddOption(new Button{Text=text,FlatStyle=FlatStyle.Flat,
                ForeColor=Accent,BackColor=Lavender,Cursor=Cursors.Hand},x,y,w,40);
            result.FlatAppearance.BorderSize=0;
            return result;
        }
        void Intervals(Button[] controls,int[] choices,int y,Action<int> change){
            for(int i=0;i<choices.Length;i++){
                int minutes=choices[i];
                var item=ActionButton(minutes==0?"关闭":minutes+" 分",26+i*91,y,83);
                item.Font=Type(14);item.AccessibleName=(controls==napButtons?"自动打盹 ":"休息提醒 ")+item.Text;
                item.Click+=delegate{change(minutes);RefreshCompanionPage();};
                controls[i]=item;
            }
        }
        static void SelectInterval(Button[] controls,int[] choices,int selected){
            for(int i=0;i<choices.Length;i++){
                bool active=choices[i]==selected;
                controls[i].BackColor=active?Accent:Lavender;
                controls[i].ForeColor=active?Color.White:Accent;
                controls[i].AccessibleDescription=active?"已选中":"未选中";
            }
        }

        void CreateCompanionPage(){
            mainFinish=AcceptButton;
            companionPage.Dock=DockStyle.Fill;
            companionPage.Visible=false;
            Controls.Add(companionPage);
            var band=AddOption(new Panel{BackColor=Lavender},0,0,500,113);
            var character=new PictureBox{Image=pet.art[2][3],SizeMode=PictureBoxSizeMode.Zoom,
                Left=U(308),Top=U(11),Width=U(173),Height=U(102)};
            band.Controls.Add(character);
            band.Controls.Add(new Label{Text="陪伴设置",Font=Type(22,true),ForeColor=Ink,
                Left=U(23),Top=U(24),Width=U(260),Height=U(38)});
            band.Controls.Add(new Label{Text="打个盹，等你回来。",Font=Type(14),ForeColor=Muted,
                Left=U(24),Top=U(65),Width=U(265),Height=U(29)});
            Info("离开后自动打盹",127,true);
            Info("键鼠空闲达到所选时长后睡着，再次操作电脑时醒来。",156);
            Intervals(napButtons,NapOptions,192,pet.SetNap);
            Info("休息提醒",251,true);
            Info("按使用时间累计，离开 5 分钟后重新计时。",279);
            Intervals(breakButtons,BreakOptions,315,pet.SetBreak);
            countdown=Info("",363);
            AddOption(new Panel{BackColor=Color.FromArgb(227,222,238)},28,399,444,1);
            conversation=AddOption(new Switch("互动气泡"){Font=Type(16,true)},28,407,444,42);
            conversation.CheckedChanged+=delegate{
                if(syncing)return;
                pet.chatBubbles=conversation.Checked;
                if(!pet.chatBubbles && !pet.breakShowing)pet.DismissBubble();
            };
            Info("摸头、打招呼和醒来时显示一句话。安静模式暂停自动陪伴。",451);
            var back=ActionButton("‹  桌宠设置",26,505,108);
            var daily=ActionButton("日常陪伴",142,505,106);
            daily.Click+=delegate{ShowDaily();};
            back.Click+=delegate{ShowCompanion(false);};
            var preview=ActionButton("预览提醒",256,505,106);
            preview.Click+=delegate{
                if(!pet.Visible){
                    countdown.Text="桌宠已隐藏，先从托盘恢复显示。";return;
                }
                pet.Say(RestLines[0],6,true);
            };
            finish=ActionButton("完成",370,505,104);
            finish.BackColor=Accent;finish.ForeColor=Color.White;
            finish.Click+=delegate{Close();};
            CreateJournal();
        }
        public void ShowCompanion(bool enabled){
            dailyPage.Visible=matchPage.Visible=journal.Visible=reactionPage.Visible=false;
            Surface.Visible=!enabled;
            companionPage.Visible=enabled;
            if(enabled)companionPage.BringToFront();
            AcceptButton=enabled?finish:mainFinish;
            CancelButton=AcceptButton;
            RefreshValues();
        }
        void RefreshCompanionPage(){
            bool old=syncing;
            syncing=true;
            try{
                SelectInterval(napButtons,NapOptions,pet.napMinutes);
                SelectInterval(breakButtons,BreakOptions,pet.breakMinutes);
                conversation.Checked=pet.chatBubbles;
                UpdateCountdown();
            }finally{syncing=old;}
        }
        public void UpdateCountdown(){
            if(!companionPage.Visible)return;
            if(pet.quiet){countdown.Text="安静模式已开启，自动陪伴已暂停。";return;}
            if(pet.breakMinutes==0){countdown.Text="休息提醒已关闭。";return;}
            int remaining=Math.Max(0,(int)Math.Ceiling(pet.breakMinutes*60-pet.activeSeconds));
            string status=pet.sleep || pet.away || !pet.Visible?"已暂停，剩余 ":"距离下次提醒 ";
            countdown.Text=remaining==0?"等待合适的提醒时间。":status+String.Format("{0:00}:{1:00}",remaining/60,remaining%60);
        }
        public void TestCompanionPage(){
            ShowCompanion(true);
            napButtons[2].PerformClick();breakButtons[2].PerformClick();
            conversation.Checked=true;
            if(!pet.chatBubbles || pet.napMinutes!=5 || pet.breakMinutes!=30)
                throw new Exception("companion choices");
            using(var preview=new Bitmap(ClientSize.Width,ClientSize.Height)){
                companionPage.DrawToBitmap(preview,ClientRectangle);
                preview.Save("companion-preview.png",ImageFormat.Png);
            }
            TestJournal();
            ShowCompanion(false);
            if(!Surface.Visible || companionPage.Visible)throw new Exception("return to settings");
        }
    }
}
