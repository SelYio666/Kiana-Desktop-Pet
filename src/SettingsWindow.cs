using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

partial class Pet {
    sealed partial class SettingsWindow : Form {
        static readonly Color Ink=Color.FromArgb(42,33,61);
        static readonly Color Accent=Color.FromArgb(106,67,171);
        static readonly Color Muted=Color.FromArgb(101,93,118);
        static readonly Color Lavender=Color.FromArgb(237,229,253);
        static readonly Color Paper=Color.FromArgb(252,251,255);
        readonly Pet pet;
        readonly Choice[] cards=new Choice[3];
        readonly Switch[] options=new Switch[8];
        readonly Slider scale,alpha;
        readonly float ratio;
        bool syncing;
        public readonly Panel Surface=new Panel();

        int U(int n){return (int)Math.Round(n*ratio);}
        Font Type(int px,bool bold=false){
            return new Font("Microsoft YaHei UI",U(px),bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
        }
        T Place<T>(T c,int x,int y,int w,int h) where T:Control{
            c.SetBounds(U(x),U(y),U(w),U(h));
            Surface.Controls.Add(c);
            return c;
        }
        Label Caption(string text,int x,int y,int width,int size,bool bold=false){
            return Place(new Label{Text=text,TextAlign=ContentAlignment.MiddleLeft,AutoSize=false,
                Font=Type(size,bold),ForeColor=bold?Ink:Muted},x,y,width,30);
        }
        static GraphicsPath Rounded(float x,float y,float w,float h,float r){
            float d=2*r;
            var p=new GraphicsPath();
            p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);
            p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);
            p.CloseFigure();
            return p;
        }
        static void DrawCaption(Graphics g,string s,Font f,Color color,Rectangle bounds,TextFormatFlags align){
            TextRenderer.DrawText(g,s,f,bounds,color,align|TextFormatFlags.VerticalCenter|
                TextFormatFlags.SingleLine|TextFormatFlags.NoPadding);
        }

        sealed class Choice : Button {
            readonly Image art;
            readonly Rectangle crop;
            public bool Selected;
            public Choice(string caption,Image image,Rectangle? source=null){
                crop=source??new Rectangle(Point.Empty,image.Size);
                Text=caption;art=image;Cursor=Cursors.Hand;DoubleBuffered=true;
                AccessibleName=caption;
            }
            protected override void OnPaint(PaintEventArgs e){
                var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                var border=Selected?Accent:Focused?Muted:Color.FromArgb(225,220,236);
                using(var box=Rounded(2,2,Width-5,Height-5,Width*.09f))
                using(var brush=new LinearGradientBrush(ClientRectangle,Selected?Lavender:Color.White,
                        Selected?Color.FromArgb(248,245,255):Color.FromArgb(247,245,251),90f))
                using(var pen=new Pen(border,Selected?Math.Max(2,Width/75f):1)){
                    g.FillPath(brush,box);g.DrawPath(pen,box);
                }
                double f=Math.Min(Width*.86/crop.Width,Height*.70/crop.Height);
                int w=(int)(crop.Width*f),h=(int)(crop.Height*f);
                g.DrawImage(art,new Rectangle((Width-w)/2,(int)(Height*.76)-h,w,h),crop,GraphicsUnit.Pixel);
                DrawCaption(g,Text,Font,Selected?Accent:Ink,new Rectangle(0,Height*77/100,Width,Height/5),TextFormatFlags.HorizontalCenter);
                if(Selected){
                    float r=Width*.059f,x=Width*.87f,y=Width*.13f;
                    using(var brush=new SolidBrush(Accent))
                    using(var pen=new Pen(Color.White,Math.Max(1.5f,r*.2f))){
                        g.FillEllipse(brush,x-r,y-r,2*r,2*r);
                        g.DrawLines(pen,new PointF[]{new PointF(x-.52f*r,y),new PointF(x-.13f*r,y+.38f*r),new PointF(x+.55f*r,y-.39f*r)});
                    }
                }
                if(Focused && ShowFocusCues)ControlPaint.DrawFocusRectangle(g,new Rectangle(8,8,Width-16,Height-16));
            }
        }

        sealed class Switch : CheckBox {
            public Switch(string title){
                Text=title;AccessibleName=title;AutoSize=false;Cursor=Cursors.Hand;DoubleBuffered=true;
            }
            protected override void OnPaint(PaintEventArgs e){
                var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
                int h=Height/2,w=(int)(1.82*h),x=Width-w-3,y=(Height-h)/2;
                using(var pill=Rounded(x,y,w,h,h/2f))
                using(var b=new SolidBrush(Checked?Accent:Color.FromArgb(200,196,212))){
                    g.FillPath(b,pill);
                    int inset=Math.Max(2,h/8);
                    g.FillEllipse(Brushes.White,(Checked?x+w-h:x)+inset,y+inset,h-2*inset,h-2*inset);
                }
                DrawCaption(g,Text,Font,Ink,new Rectangle(1,0,x-2,Height),TextFormatFlags.Left);
                if(Focused && ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle);
            }
        }

        sealed class Slider : Control {
            readonly int min,max;
            int value;
            public event Action<int> Changed;
            public Slider(string title,int minValue,int maxValue){
                Text=title;AccessibleName=title;AccessibleRole=AccessibleRole.Slider;
                min=minValue;max=maxValue;value=min;Cursor=Cursors.Hand;DoubleBuffered=true;TabStop=true;
                SetStyle(ControlStyles.Selectable,true);
            }
            public int Value {
                get{return value;}
                set{
                    int n=Bound(value,min,max);
                    if(n==this.value)return;
                    this.value=n;AccessibleDescription=n+"%";Invalidate();
                    if(Changed!=null)Changed(n);
                }
            }
            void At(int x){
                double t=(x-Width*.24)/(Width*.58);
                Value=min+(int)Math.Round(t*(max-min)/5)*5;
            }
            protected override void OnMouseDown(MouseEventArgs e){
                if(e.Button!=MouseButtons.Left || e.X<Width*.20 || e.X>Width*.86)return;
                Focus();Capture=true;At(e.X);
            }
            protected override void OnMouseMove(MouseEventArgs e){if(Capture && e.Button==MouseButtons.Left)At(e.X);}
            protected override void OnMouseUp(MouseEventArgs e){Capture=false;}
            protected override bool IsInputKey(Keys key){
                return key==Keys.Left || key==Keys.Right || key==Keys.Home || key==Keys.End || base.IsInputKey(key);
            }
            protected override void OnKeyDown(KeyEventArgs e){
                if(e.KeyCode==Keys.Left)Value-=5;
                if(e.KeyCode==Keys.Right)Value+=5;
                if(e.KeyCode==Keys.Home)Value=min;
                if(e.KeyCode==Keys.End)Value=max;
            }
            protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
            protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
            protected override void OnPaint(PaintEventArgs e){
                var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
                float x=Width*.24f,w=Width*.58f,y=Height*.5f,r=Height*.19f;
                float knob=x+w*(Value-min)/(max-min);
                using(var empty=new Pen(Color.FromArgb(221,215,235),Height*.11f))
                using(var fill=new Pen(Accent,Height*.11f))
                using(var rim=new Pen(Accent,Height*.065f)){
                    g.DrawLine(empty,x,y,x+w,y);
                    g.DrawLine(fill,x,y,knob,y);
                    g.FillEllipse(Brushes.White,knob-r,y-r,r*2,r*2);
                    g.DrawEllipse(rim,knob-r,y-r,r*2,r*2);
                }
                DrawCaption(g,Text,Font,Ink,ClientRectangle,TextFormatFlags.Left);
                DrawCaption(g,Value+"%",Font,Accent,ClientRectangle,TextFormatFlags.Right);
                if(Focused && ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle);
            }
        }

        public SettingsWindow(Pet owner){
            pet=owner;Icon=pet.Icon;Text="琪亚娜  ·  桌宠设置";BackColor=Paper;
            StartPosition=FormStartPosition.Manual;
            FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;
            AutoScaleMode=AutoScaleMode.None;KeyPreview=true;
            var screen=Screen.FromPoint(new Point(pet.px,pet.py-1)).WorkingArea;
            using(var g=CreateGraphics()){
                ratio=Math.Min(g.DpiX/96f,Math.Min((screen.Height-88)/566f,(screen.Width-34)/500f));
            }
            ClientSize=new Size(U(500),U(566));
            Location=new Point(screen.Left+(screen.Width-Width)/2,screen.Top+(screen.Height-Height)/2);
            Font=Type(15);
            Surface.Dock=DockStyle.Fill;Controls.Add(Surface);
            Caption("选择形态",26,18,175,19,true);
            Caption("琪亚娜  /  终焉之律者",237,18,236,13).TextAlign=ContentAlignment.MiddleRight;
            for(int i=0;i<3;i++){
                int j=i;
                cards[i]=Place(new Choice(pet.forms[i],pet.art[i][0]){Font=Type(15,true)},25+153*i,59,144,153);
                cards[i].Click+=delegate{pet.SetForm(j);RefreshValues();};
            }
            scale=Place(new Slider("角色大小",50,180),28,225,444,41);
            alpha=Place(new Slider("不透明度",25,100),28,268,444,41);
            scale.Changed+=delegate(int n){if(!syncing)pet.ScaleBy(n);};
            alpha.Changed+=delegate(int n){if(!syncing){pet.opacityPercent=n;pet.Repaint();}};
            Place(new Panel{BackColor=Color.FromArgb(227,222,238)},28,319,444,1);
            string[] labels={"总在最前","动态待机","安静模式","省电模式","全屏自动隐藏","鼠标穿透","紫晶切换特效","底边漫游"};
            for(int i=0;i<labels.Length;i++){
                int j=i;
                options[i]=Place(new Switch(labels[i]),28+240*(i%2),326+42*(i/2),205,40);
                options[i].CheckedChanged+=delegate{
                    if(syncing)return;
                    bool check=options[j].Checked;
                    switch(j){
                        case 0:pet.TopMost=check;break;
                        case 1:pet.animated=check;pet.Repaint();break;
                        case 2:pet.SetQuiet(check);break;
                        case 3:pet.eco=check;break;
                        case 4:pet.hideFullscreen=check;pet.nextVisibilityCheck=0;break;
                        case 5:pet.SetThrough(check);break;
                        case 6:pet.SetCrystals(check);break;
                        case 7:pet.SetBottomRoam(check);break;
                    }
                };
            }
            var home=Place(new Button{Text="回到右下角",FlatStyle=FlatStyle.Flat,ForeColor=Accent,
                Cursor=Cursors.Hand},25,505,103,40);
            home.FlatAppearance.BorderSize=0;
            home.Click+=delegate{pet.Recover();RefreshValues();};
            var companion=Place(new Button{Text="陪伴设置  ›",FlatStyle=FlatStyle.Flat,ForeColor=Accent,
                Cursor=Cursors.Hand,BackColor=Lavender},136,505,110,40);
            companion.FlatAppearance.BorderSize=0;
            companion.Click+=delegate{ShowCompanion(true);};
            var book=Place(new Button{Text="相伴手记  ›",FlatStyle=FlatStyle.Flat,ForeColor=Accent,
                Cursor=Cursors.Hand,BackColor=Lavender},254,505,110,40);
            book.FlatAppearance.BorderSize=0;
            book.Click+=delegate{ShowJournal();};
            var done=Place(new Button{Text="完成",FlatStyle=FlatStyle.Flat,ForeColor=Color.White,
                BackColor=Accent,Cursor=Cursors.Hand},372,505,102,40);
            done.FlatAppearance.BorderSize=0;
            done.Click+=delegate{Close();};AcceptButton=done;CancelButton=done;
            CreateCompanionPage();
            CreateReactionPage();
            CreateMatchPage();
            CreateDailyPage();
            RefreshValues();
        }

        public void RefreshValues(){
            syncing=true;
            try {
                for(int i=0;i<3;i++){cards[i].Selected=pet.form==i;cards[i].Invalidate();}
                scale.Value=pet.perc[pet.form];alpha.Value=pet.opacityPercent;
                bool[] values={pet.TopMost,pet.animated,pet.quiet,pet.eco,pet.hideFullscreen,pet.through,pet.crystals,pet.bottomRoam};
                for(int i=0;i<values.Length;i++)options[i].Checked=values[i];
                RefreshCompanionPage();
                UpdateJournal();
                UpdateReactions();
            }finally{syncing=false;}
        }

        public void TestControls(){
            var handle=Handle;
            Surface.CreateControl();
            scale.Value=125;alpha.Value=65;
            options[2].Checked=true;options[3].Checked=true;options[4].Checked=true;
            if(pet.perc[0]!=125 || pet.opacityPercent!=65 || !pet.quiet || !pet.eco || !pet.hideFullscreen)
                throw new Exception("settings bindings");
            cards[1].PerformClick();
            if(scale.Value!=100 || !cards[1].Selected)throw new Exception("switch form");
            cards[0].PerformClick();
            if(scale.Value!=125 || !cards[0].Selected)throw new Exception("scale memory");
            alpha.Value=90;options[2].Checked=false;
            options[6].Checked=false;options[7].Checked=true;
            Rectangle workArea=pet.area;
            if(pet.crystals || !pet.bottomRoam || pet.py!=workArea.Bottom)throw new Exception("desktop settings");
            options[7].Checked=false;options[6].Checked=true;options[3].Checked=false;
        }
    }
}
