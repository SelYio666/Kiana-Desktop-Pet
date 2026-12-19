using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

partial class Pet {
    sealed partial class SettingsWindow {
        readonly Panel matchPage=new Panel();
        readonly Choice[] hands=new Choice[3];
        Arena arena;
        Label roundTitle,roundText;
        Button newGame,matchDone;
        sealed class Arena : Control {
            readonly SettingsWindow page;
            readonly Font number;
            public Gesture Portrait;
            public int LeftScore,RightScore;
            public Arena(SettingsWindow owner){
                page=owner;DoubleBuffered=true;
                Font=page.Type(15,true);
                number=page.Type(36,true);
                AccessibleRole=AccessibleRole.Graphic;
            }
            protected override void Dispose(bool disposing){
                if(disposing)number.Dispose();
                base.Dispose(disposing);
            }
            void Score(Graphics g,int x,int value,string name){
                int w=page.U(90);
                DrawCaption(g,name,Font,Muted,new Rectangle(x-w/2,page.U(38),w,page.U(24)),TextFormatFlags.HorizontalCenter);
                DrawCaption(g,value.ToString(),number,Accent,new Rectangle(x-w/2,page.U(63),w,page.U(51)),TextFormatFlags.HorizontalCenter);
                for(int i=0;i<2;i++){
                    int cx=x+(2*i-1)*page.U(10),cy=page.U(128),r=page.U(6);
                    using(var ink=new SolidBrush(value>i?Accent:Color.White))
                    using(var line=new Pen(Color.FromArgb(167,135,217),1.2f)){
                        var gem=new Point[]{new Point(cx,cy-r),new Point(cx+r,cy),new Point(cx,cy+r),new Point(cx-r,cy)};
                        g.FillPolygon(ink,gem);g.DrawPolygon(line,gem);
                    }
                }
            }
            protected override void OnPaint(PaintEventArgs e){
                var g=e.Graphics;
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                using(var gradient=new LinearGradientBrush(ClientRectangle,Color.FromArgb(246,241,255),Color.FromArgb(222,206,251),90f))
                using(var shape=Rounded(0,0,Width-1,Height-1,page.U(19))){
                    g.FillPath(gradient,shape);
                    g.SetClip(shape);
                }
                int d=page.U(211);
                using(var moon=new SolidBrush(Color.FromArgb(122,255,255,255)))
                    g.FillEllipse(moon,(Width-d)/2,page.U(17),d,d);
                foreach(Point pt in new[]{new Point(106,39),new Point(329,87),new Point(355,29),new Point(97,125)}){
                    int x=page.U(pt.X),y=page.U(pt.Y),r=page.U(pt.Y>65?6:9);
                    g.FillPolygon(Brushes.White,new Point[]{new Point(x,y-r),new Point(x+r/4,y-r/4),
                        new Point(x+r,y),new Point(x+r/4,y+r/4),new Point(x,y+r),new Point(x-r/4,y+r/4),
                        new Point(x-r,y),new Point(x-r/4,y-r/4)});
                }
                var image=page.pet.gameArt[2,(int)Portrait];
                int h=Height-page.U(7),w=h*image.Width/image.Height;
                g.DrawImage(image,new Rectangle((Width-w)/2,Height-h,w,h));
                Score(g,page.U(54),LeftScore,"你");
                Score(g,Width-page.U(54),RightScore,"琪亚娜");
            }
        }
        T MatchControl<T>(T item,int x,int y,int w,int h) where T:Control{
            item.SetBounds(U(x),U(y),U(w),U(h));
            matchPage.Controls.Add(item);
            return item;
        }
        Button MatchButton(string text,int x,int width){
            var b=MatchControl(new Button{Text=text,FlatStyle=FlatStyle.Flat,
                ForeColor=Accent,BackColor=Lavender,Cursor=Cursors.Hand},x,505,width,40);
            b.FlatAppearance.BorderSize=0;
            return b;
        }
        void CreateMatchPage(){
            matchPage.Dock=DockStyle.Fill;matchPage.Visible=false;
            Controls.Add(matchPage);
            MatchControl(new Label{Text="和她猜拳",Font=Type(22,true),ForeColor=Ink,
                TextAlign=ContentAlignment.MiddleLeft},24,15,183,36);
            MatchControl(new Label{Text="先赢两次获胜   ·   平局重来",Font=Type(14),ForeColor=Muted,
                TextAlign=ContentAlignment.MiddleRight},202,17,274,34);
            arena=MatchControl(new Arena(this),24,63,452,178);
            roundTitle=MatchControl(new Label{Font=Type(18,true),ForeColor=Accent,
                TextAlign=ContentAlignment.MiddleCenter},18,251,464,32);
            roundText=MatchControl(new Label{Font=Type(14),ForeColor=Muted,
                TextAlign=ContentAlignment.MiddleCenter},18,284,464,26);
            for(int i=0;i<hands.Length;i++){
                int index=i;
                var card=hands[i]=MatchControl(new Choice(HandNames[i],pet.gameArt[0,i+1],new Rectangle(12,0,342,292)){
                    Font=Type(16,true)},24+i*154,327,144,154);
                card.Click+=delegate{pet.PlayHand((Hand)index);UpdateMatch();};
            }
            var back=MatchButton("‹  表情与投喂",25,137);
            back.Click+=delegate{ShowReactions();};
            newGame=MatchButton("重新开始",186,128);
            newGame.Click+=delegate{pet.RestartMatch();UpdateMatch();};
            matchDone=MatchButton("完成",357,118);
            matchDone.BackColor=Accent;matchDone.ForeColor=Color.White;
            matchDone.Click+=delegate{Close();};
        }
        public void ShowMatch(){
            dailyPage.Visible=reactionPage.Visible=companionPage.Visible=journal.Visible=Surface.Visible=false;
            matchPage.Visible=true;matchPage.BringToFront();
            CancelButton=matchDone;AcceptButton=null;
            UpdateMatch();
        }
        int lastRound=-1;
        string lastPause;
        public void UpdateMatch(){
            if(!matchPage.Visible)return;
            Match m=pet.match;
            double now=pet.Now;
            Gesture stage=m.At(now);
            bool busy=m.Busy(now),done=m.Finished && !busy;
            bool first=m.Rounds==0,waiting=stage==Gesture.Ready;
            string pause=!pet.Visible?"请先显示桌宠":pet.held?"松开她再出拳":pet.sleep || pet.pose==3?"先叫醒她，再来猜拳吧":"";
            int wins=m.Wins-(busy && m.Outcome>0?1:0),losses=m.Losses-(busy && m.Outcome<0?1:0);
            if(lastRound==m.Rounds && lastPause==pause && arena.Portrait==stage)return;
            lastRound=m.Rounds;lastPause=pause;
            if(arena.Portrait!=stage || arena.LeftScore!=wins || arena.RightScore!=losses){
                arena.Portrait=stage;arena.LeftScore=wins;arena.RightScore=losses;
                arena.Invalidate();
            }
            arena.AccessibleName=String.Format("你 {0} 分，琪亚娜 {1} 分",wins,losses);
            string title=first?"舰长，来猜拳吧！":waiting?"石头、剪刀……":busy?"出拳！":
                done?(m.Wins==2?"你赢得了比赛！":"琪亚娜赢得了比赛！"):
                m.Outcome==0?"平局，再来一次！":m.Outcome>0?"你赢了这一局！":"这一局琪亚娜赢了！";
            roundTitle.Text=pause!="" && !busy && !done?pause:title;
            roundText.Text=first?"她已经想好了。选一个手势出拳吧。":waiting?"你选了"+HandNames[(int)m.Player]:
                String.Format("第 {0} 回合     你出{1}    ·    琪亚娜出{2}",m.Rounds,HandNames[(int)m.Player],HandNames[(int)m.Kiana]);
            for(int i=0;i<3;i++){
                hands[i].Enabled=pet.CanPlay && !busy && !done;
                bool selected=!first && (int)m.Player==i;
                if(hands[i].Selected!=selected){hands[i].Selected=selected;hands[i].Invalidate();}
            }
            newGame.Text=done?"再来一场":"重新开始";
            newGame.Enabled=!busy && !first;
            newGame.ForeColor=done?Color.White:Accent;newGame.BackColor=done?Accent:Lavender;
            matchDone.ForeColor=done?Accent:Color.White;matchDone.BackColor=done?Lavender:Accent;
        }
    }
}
