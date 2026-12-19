package io.github.selyio666.kianapet;

import android.app.*;
import android.content.*;
import android.graphics.*;
import android.graphics.drawable.*;
import android.net.Uri;
import android.os.*;
import android.provider.Settings;
import android.util.TypedValue;
import android.view.*;
import android.widget.*;
import java.util.Random;

public final class Home extends Activity implements PetView.Host {
    private static final int INK=0xff302847,PURPLE=0xff6744b9,MUTED=0xff6e6683,PAPER=0xfff9f7ff;
    static Home current;
    private ScrollView screen;
    private SharedPreferences prefs;
    private PetView pet;
    private TextView launch,note,gameScore,gameLine;
    private final TextView[] forms=new TextView[3],tabs=new TextView[5];
    private TextView title,mood,progress,reward;
    private ProgressBar meter;
    private LinearLayout content;
    private int tab=-1,player,kiana;
    private final Random random=new Random();
    private int opponent=random.nextInt(3);
    private boolean needGrant,waiting;
    private final Handler main=new Handler(Looper.getMainLooper());
    private int dp(int n){return Math.round(n*getResources().getDisplayMetrics().density);}
    private GradientDrawable shape(int color,int radius){
        GradientDrawable d=new GradientDrawable();d.setColor(color);d.setCornerRadius(dp(radius));return d;
    }
    private TextView label(String s,int size,int color,boolean bold){
        TextView t=new TextView(this);t.setText(s);t.setGravity(Gravity.CENTER);t.setTextColor(color);
        t.setTextSize(size);if(bold)t.setTypeface(Typeface.DEFAULT,Typeface.BOLD);
        return t;
    }
    private LinearLayout stack(boolean horizontal){
        LinearLayout l=new LinearLayout(this);
        l.setOrientation(horizontal?LinearLayout.HORIZONTAL:LinearLayout.VERTICAL);
        l.setGravity(Gravity.CENTER);return l;
    }
    private void line(LinearLayout dest,View v,int height,int top){
        LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(-1,height<0?height:dp(height));
        p.topMargin=dp(top);dest.addView(v,p);
    }
    private void cell(LinearLayout dest,View v,int gap){
        LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(0,-1,1);
        p.leftMargin=p.rightMargin=dp(gap);dest.addView(v,p);
    }
    private void place(FrameLayout dest,View v,int width,int height,int gravity,int x,int y){
        FrameLayout.LayoutParams p=new FrameLayout.LayoutParams(width<0?width:dp(width),height<0?height:dp(height),gravity);
        if((gravity&Gravity.HORIZONTAL_GRAVITY_MASK)==Gravity.RIGHT)p.rightMargin=dp(x);else p.leftMargin=dp(x);
        if((gravity&Gravity.BOTTOM)==Gravity.BOTTOM)p.bottomMargin=dp(y);else p.topMargin=dp(y);
        dest.addView(v,p);
    }
    protected void onCreate(Bundle saved){
        super.onCreate(saved);
        prefs=getSharedPreferences("pet",0);
        if(saved!=null){
            player=saved.getInt("player");kiana=saved.getInt("kiana");
            needGrant=saved.getBoolean("needGrant");
        }
        getWindow().setStatusBarColor(0xff292554);
        getWindow().getDecorView().setSystemUiVisibility(View.SYSTEM_UI_FLAG_LIGHT_NAVIGATION_BAR);
        if(Build.VERSION.SDK_INT>=30)getWindow().setDecorFitsSystemWindows(false);
        ScrollView scroll=screen=new ScrollView(this);scroll.setFillViewport(true);
        scroll.setVerticalScrollBarEnabled(false);
        scroll.setBackgroundColor(0xff292554);
        if(Build.VERSION.SDK_INT>=30)scroll.setOnApplyWindowInsetsListener((v,w)->{
            Insets b=w.getInsets(WindowInsets.Type.systemBars()|WindowInsets.Type.displayCutout());
            v.setPadding(b.left,b.top,b.right,b.bottom);return w;
        });
        LinearLayout root=stack(false);root.setGravity(Gravity.TOP);root.setBackgroundColor(PAPER);
        scroll.addView(root,new ScrollView.LayoutParams(-1,-2));
        int hero=Math.max(270,Math.min(361,(int)(getResources().getConfiguration().screenHeightDp*.395f)));
        FrameLayout stage=new FrameLayout(this);
        line(root,stage,hero,0);
        stage.addView(new Sky(this),new FrameLayout.LayoutParams(-1,-1));
        TextView name=label("琪亚娜",23,Color.WHITE,true);
        place(stage,name,-2,42,Gravity.LEFT|Gravity.TOP,21,9);
        TextView caption=label("终焉  /  相伴日常",12,0xffe4dcff,false);
        place(stage,caption,-2,27,Gravity.LEFT|Gravity.TOP,22,46);
        TextView help=label("手势说明",13,Color.WHITE,false);help.setBackground(shape(0x28ffffff,20));
        help.setOnClickListener(v->help());
        place(stage,help,88,37,Gravity.RIGHT|Gravity.TOP,18,15);
        pet=new PetView(this,this,false);
        place(stage,pet,-1,hero-83,Gravity.TOP|Gravity.CENTER_HORIZONTAL,0,42);
        note=label("",14,0xff4a3767,true);
        note.setBackground(shape(0xf5ffffff,18));note.setPadding(dp(15),0,dp(15),0);
        note.setVisibility(View.GONE);
        place(stage,note,-2,34,Gravity.BOTTOM|Gravity.CENTER_HORIZONTAL,0,27);
        LinearLayout panel=stack(false);
        panel.setPadding(dp(17),dp(16),dp(17),dp(24));
        panel.setBackground(shape(PAPER,26));
        line(root,panel,-2,-18);
        LinearLayout segmented=stack(true);segmented.setBackground(shape(0xffeae6f7,17));
        segmented.setPadding(dp(4),dp(4),dp(4),dp(4));
        line(panel,segmented,49,0);
        for(int i=0;i<3;i++){
            int j=i;forms[i]=label(PetView.NAMES[i],15,PURPLE,true);
            forms[i].setOnClickListener(v->{pet.changeForm(j);say("已切换到"+PetView.NAMES[j]);});
            cell(segmented,forms[i],1);
        }
        launch=label("",16,Color.WHITE,true);launch.setOnClickListener(v->toggle());
        line(panel,launch,54,13);
        LinearLayout nav=stack(true);line(panel,nav,46,15);
        String[] sections={"互动","日常","猜拳","手记","设置"};
        for(int i=0;i<tabs.length;i++){
            int j=i;tabs[i]=label(sections[i],15,MUTED,true);
            tabs[i].setOnClickListener(v->{
                select(j);
                if(j!=4 && getResources().getConfiguration().screenHeightDp>=740)scroll.scrollTo(0,0);
            });
            cell(nav,tabs[i],3);
        }
        content=stack(false);line(panel,content,-2,8);
        setContentView(scroll);select(saved==null?0:saved.getInt("tab"));changed();refresh();
    }
    protected void onSaveInstanceState(Bundle b){
        super.onSaveInstanceState(b);b.putInt("player",player);b.putInt("kiana",kiana);
        b.putInt("tab",tab);b.putBoolean("needGrant",needGrant);
    }
    public void resize(float scale){}
    private final Runnable refreshClock=this::updateClock;
    private TextView clockLabel,pinLabel;
    private void updateClock(){
        main.removeCallbacks(refreshClock);
        if(current==this&&tab==1&&clockLabel!=null){
            clockLabel.setText("专注  "+Life.left(prefs,"focus")+"      喝水  "+Life.left(prefs,"water"));
            main.postDelayed(refreshClock,1000);
        }
    }
    private void times(boolean focus){
        String key=focus?"focus":"water";
        int[] mins=focus?new int[]{1,15,25,45,0}:new int[]{1,30,45,60,0};
        String[] items=new String[mins.length];
        for(int i=0;i<mins.length;i++)items[i]=mins[i]==0?"取消提醒":(focus?"专注 ":"每隔 ")+mins[i]+" 分钟";
        new AlertDialog.Builder(this).setTitle(focus?"专注番茄钟":"喝水提醒").setItems(items,(d,i)->{
            if(!focus)prefs.edit().putInt("waterMins",mins[i]).apply();
            Life.timer(prefs,key,mins[i]);updateClock();screen.smoothScrollTo(0,0);
            say(mins[i]==0?"已取消提醒":"在应用或悬浮窗中提醒你");
        }).show();
    }
    private void library(boolean album){
        int mask=prefs.getInt("seen",0);
        String[] names=Life.NAMES.clone();
        if(!Archive.has(this,PetView.TYPES[pet.form]+"-yawn.webp")){
            new AlertDialog.Builder(this).setTitle("动作剧场").setMessage("基础包保留原版动作。请到设置底部导入离线资源包，解锁衣柜和十二个新动作。")
            .setPositiveButton("选择资源包",(d,i)->files(43)).setNegativeButton("返回",null).show();return;
        }
        String heading=album?"回忆相册 · "+Integer.bitCount(mask)+" / 12":"动作剧场 · "+PetView.NAMES[pet.form];
        LinearLayout grid=stack(false);grid.setPadding(dp(10),dp(8),dp(10),dp(6));
        ScrollView container=new ScrollView(this);container.addView(grid);
        AlertDialog dialog=new AlertDialog.Builder(this).setTitle(heading).setView(container).setNegativeButton("返回",null).create();
        for(int r=0;r<4;r++){
            LinearLayout row=stack(true);line(grid,row,102,7);
            for(int k=0;k<3;k++){
                int id=r*3+k;boolean played=(mask&(1<<id))!=0;
                LinearLayout slot=stack(false);slot.setBackground(shape(played?0xffebe5ff:0xfff7f5fc,15));
                if(!album||played){
                    ImageView preview=new ImageView(this);preview.setScaleType(ImageView.ScaleType.FIT_CENTER);
                    String file=PetView.TYPES[pet.form]+"-"+Life.KEYS[id]+".preview.webp";
                    try(java.io.InputStream in=getAssets().open(file)){
                        preview.setImageBitmap(BitmapFactory.decodeStream(in));
                    }catch(Exception e){preview.setImageBitmap(PetView.picture(this,"q-mini"));}
                    line(slot,preview,68,4);
                }else line(slot,label("◇",26,0xffaa95d6,false),68,4);
                line(slot,label(album&&!played?"未收集":names[id],13,played?PURPLE:INK,true),26,0);
                slot.setOnClickListener(v->{
                    if(album&&!played){dialog.setTitle("在动作剧场点播即可收集");return;}
                    dialog.dismiss();screen.smoothScrollTo(0,0);pet.special(id,true);
                });cell(row,slot,3);
            }
        }
        dialog.show();
    }
    private void wardrobe(){
        if(!Archive.has(this,"wardrobe.png")){say("请先在设置里导入资源包");return;}
        LinearLayout col=stack(false);col.setPadding(dp(14),dp(10),dp(14),dp(10));
        TextView info=label("三种形态都能换装，互动时暂时换回原装",13,MUTED,false);
        line(col,info,-2,2);
        AlertDialog dlg=new AlertDialog.Builder(this).setTitle("衣柜 · "+Life.WEAR[Life.outfit(prefs)]).setNegativeButton("返回",null).create();
        for(int n=0;n<2;n++){
            LinearLayout row=stack(true);line(col,row,145,9);
            for(int k=n*3;k<n*3+3;k++){
                int id=k;LinearLayout slot=stack(false);
                slot.setBackground(shape(id==Life.outfit(prefs)?0xffe6dcff:0xfff7f4fc,14));
                ImageView icon=new ImageView(this);icon.setScaleType(ImageView.ScaleType.FIT_CENTER);
                icon.setImageBitmap(id==0?PetView.picture(this,"q-base"):Life.costume(this,0,id));
                line(slot,icon,103,5);line(slot,label(Life.WEAR[id],12,PURPLE,true),30,2);
                slot.setOnClickListener(v->{
                    prefs.edit().putInt("wear",id).putBoolean("pajamas",false).apply();
                    pet.idle();screen.smoothScrollTo(0,0);say("换上了"+Life.WEAR[id]);dlg.dismiss();
                });cell(row,slot,3);
            }
        }
        Switch s=new Switch(this);s.setText("夜间自动换睡衣");s.setChecked(prefs.getBoolean("pajamas",false));
        s.setOnCheckedChangeListener((v,on)->{prefs.edit().putBoolean("pajamas",on).apply();pet.idle();});
        line(col,s,48,4);ScrollView inner=new ScrollView(this);inner.addView(col);dlg.setView(inner);dlg.show();
    }
    private void gifts(){
        new AlertDialog.Builder(this).setTitle("今天送她什么？").setItems(Life.GIFTS,(d,i)->{
            screen.smoothScrollTo(0,0);pet.gift(i);
        }).show();
    }
    private void calendar(){
        TextView report=label(Life.report(prefs),14,INK,false);
        report.setTypeface(Typeface.MONOSPACE);report.setPadding(dp(16),dp(12),dp(16),dp(16));
        ScrollView s=new ScrollView(this);s.addView(report);
        new AlertDialog.Builder(this).setTitle("相伴日历").setView(s).setPositiveButton("知道了",null)
         .setNeutralButton("生日设置",(d,i)->{
            java.util.Calendar cal=java.util.Calendar.getInstance();
            DatePickerDialog date=new DatePickerDialog(this,(view,y,m,day)->{
                prefs.edit().putString("birthday",String.format(java.util.Locale.US,"%02d%02d",m+1,day)).apply();
                say("已记住 "+(m+1)+" 月 "+day+" 日");
            },2000,cal.get(java.util.Calendar.MONTH),cal.get(java.util.Calendar.DAY_OF_MONTH));
            date.setTitle("生日 · 仅保存月和日");date.setButton(-3,"清除",(dialog,which)->prefs.edit().remove("birthday").apply());date.show();
         }).show();
    }
    private void files(int mode){
        Intent intent=new Intent(mode==41?Intent.ACTION_CREATE_DOCUMENT:Intent.ACTION_OPEN_DOCUMENT);
        intent.addCategory(Intent.CATEGORY_OPENABLE);
        intent.setType(mode==41?"application/json":"*/*");
        if(mode==41)intent.putExtra(Intent.EXTRA_TITLE,"Kiana-"+Life.today()+".json");
        try{startActivityForResult(intent,mode);}catch(ActivityNotFoundException e){say("请先安装系统文件选择器");}
    }
    private static final java.util.concurrent.ExecutorService io=java.util.concurrent.Executors.newSingleThreadExecutor();
    protected void onActivityResult(int mode,int result,Intent data){
        super.onActivityResult(mode,result,data);
        if(result!=RESULT_OK||data==null||data.getData()==null||mode<41||mode>43)return;
        Uri uri=data.getData();
        Runnable run=()->{
            say(mode==43?"正在检查资源包…":"正在处理存档…");
            io.execute(()->{
                String msg;
                try{
                    if(mode==41){Archive.save(this,uri);msg="存档已导出";}
                    else if(mode==42){Archive.restore(this,uri);msg="已恢复存档";}
                    else msg="已导入 "+Archive.install(this,uri)+" 项资源";
                }catch(Exception e){msg="操作失败，请检查文件格式和可用空间";}
                String text=msg;
                main.post(()->{if(!isDestroyed()&&!isFinishing()){if(current==this){pet.activate();changed();select(tab);screen.smoothScrollTo(0,0);}say(text);}});
            });
        };
        if(mode==41)run.run();
        else new AlertDialog.Builder(this).setTitle(mode==42?"覆盖现有成长记录？":"安装资源包？")
            .setMessage(mode==42?"将替换好感度、相伴日历、成就、形态及衣服。建议先导出备份。":"只导入可信来源的 ZIP。包内的同名动作会替换本机版本。")
            .setNegativeButton("返回",null).setPositiveButton("继续",(d,i)->run.run()).show();
    }
    private void section(String s){
        TextView t=label(s,16,PURPLE,true);t.setGravity(Gravity.START|Gravity.CENTER_VERTICAL);
        line(content,t,38,12);
    }
    public void changed(){
        if(pinLabel!=null)pinLabel.setText(pet.pinned?"解除保持":"保持动作");
        updateJournal();
        for(int i=0;i<3;i++){
            boolean on=i==pet.form;
            forms[i].setTextColor(on?PURPLE:MUTED);
            forms[i].setSelected(on);
            forms[i].setBackground(shape(on?Color.WHITE:0,14));
        }
    }
    public void say(String text){
        if(screen.getScrollY()>dp(265))screen.smoothScrollTo(0,0);
        note.removeCallbacks(clearNote);note.setText(text);note.setVisibility(View.VISIBLE);
        note.postDelayed(clearNote,2200);
    }
    private final Runnable clearNote=()->note.setVisibility(View.GONE);
    public void drag(float dx,float dy,boolean end){}
    public void menu(){
        new AlertDialog.Builder(this).setTitle("快捷互动").setItems(new String[]{
            "摸摸头","喂饭团","比心","抱橘猫",pet.asleep?"叫醒她":"休息一下"},(d,i)->{
            if(i==0)pet.tap(true);else if(i==1)pet.react(3);else if(i==2)pet.react(0);
            else if(i==3)pet.daily(3);else pet.sleep(!pet.asleep);
        }).show();
    }
    private void help(){
        new AlertDialog.Builder(this).setTitle("怎么和琪亚娜玩？")
            .setMessage("轻点头顶摸摸头，点身体打招呼。隔一秒连点三次，她会害羞或鼓脸。鼓脸后八秒内喂饭团，她会回你一个比心。\n\n双击切换形态。悬浮时双指缩放，拖动到边缘会收起，轻点头像展开。长按打开菜单。日常里可保持动作，手记里可设置生日。\n\n开启悬浮后，回到桌面或其他应用就能看到她。回到这里时会暂时收起。")
            .setPositiveButton("知道了",null).show();
    }
    private void select(int index){
        main.removeCallbacks(tick);main.removeCallbacks(refreshClock);
        tab=index;content.removeAllViews();
        for(int i=0;i<tabs.length;i++){
            tabs[i].setBackground(shape(i==tab?0xffe9dfff:0,15));
            tabs[i].setTextColor(i==tab?PURPLE:MUTED);tabs[i].setSelected(i==tab);
        }
        if(tab==0){
            tiles(PetView.REACT,"reactions",4);
            shortcuts(new String[]{"摸摸头","挥手","睡觉","叫醒"},i->{
                if(i==0)pet.tap(true);else if(i==1)pet.tap(false);else pet.sleep(i==2);
            });
            shortcuts(new String[]{"动作剧场","换装","送礼物"},i->{if(i==0)library(false);else if(i==1)wardrobe();else gifts();});
        }else if(tab==1){
            tiles(PetView.DAILY,"daily",0);
            LinearLayout options=stack(true);line(content,options,46,9);
            pinLabel=label(pet.pinned?"解除保持":"保持动作",14,PURPLE,true);
            pinLabel.setOnClickListener(v->pet.pin());pinLabel.setBackground(shape(0xffeee9fc,14));cell(options,pinLabel,3);
            TextView prompt=label("听她回应",14,PURPLE,true);prompt.setBackground(shape(0xffeee9fc,14));
            prompt.setOnClickListener(v->{if(pet.day>=0)pet.answer();else say("先点一个日常动作吧");});cell(options,prompt,3);
            section("此刻  ·  "+Life.routine(Life.hour()));
            clockLabel=label("",14,INK,true);line(content,clockLabel,34,0);updateClock();
            shortcuts(new String[]{"番茄钟","喝水提醒"},i->times(i==0));
            line(content,label("仅在应用或悬浮窗可见时提醒，锁屏后顺延。",12,MUTED,false),44,5);
        }else if(tab==2){
            gameScore=label("",18,INK,true);line(content,gameScore,33,0);
            gameLine=label("",14,MUTED,false);line(content,gameLine,32,0);
            score(player==2||kiana==2?"比赛结束，点再来一场":"先赢两回合获胜，平局重来");
            tiles(PetView.HAND,"guess",1);
            shortcuts(new String[]{"再来一场"},i->{player=kiana=0;opponent=random.nextInt(3);score("新一场开始啦！");pet.idle();});
        }else if(tab==3){
            journal();
        }else{
            section("悬浮陪伴");
            slider("悬浮大小","size",86,220,142," dp");
            slider("不透明度","opacity",35,100,100,"%");
            option("拖到边缘自动吸附","snap");option("吸附时只露半个头像","peek");
            option("悬浮台词气泡","bubble");option("横屏自动缩小","landscape");
            option("沿屏幕底部漫游","roam");option("闲置 30 秒后省电","eco");
            section("生活与动画");option("作息、节日与电量互动","routine");
            option("动态待机","motion");option("偶尔做日常动作","auto");
            option("连续互动动画","movies");option("爱心与星光特效","effects");
            shortcuts(new String[]{"重置悬浮位置","手势说明"},i->{
                if(i==0){prefs.edit().remove("x").remove("y").apply();
                    if(FloatPet.active!=null)FloatPet.active.resetPosition();say("已重置到右下方");}
                else help();
            });
            section("离线资源与迁移");
            line(content,label("可用 "+Archive.installed(this)+" / 36 段扩展动画 · 存档不含素材",13,MUTED,false),30,0);
            shortcuts(new String[]{"导出存档","恢复存档","导入资源包"},i->files(41+i));
            line(content,label("安卓 1.0 Beta 1   ·   离线运行   ·   非官方同人",12,MUTED,false),40,10);
        }
    }
    private final Runnable tick=this::updateJournal;
    private void journal(){
        LinearLayout card=stack(false);
        card.setBackground(shape(Color.WHITE,19));
        card.setPadding(dp(16),dp(9),dp(16),dp(12));line(content,card,-2,0);
        LinearLayout row=stack(true);line(card,row,34,0);
        title=label("",16,INK,true);title.setGravity(Gravity.START|Gravity.CENTER_VERTICAL);cell(row,title,0);
        mood=label("",13,PURPLE,true);mood.setBackground(shape(0xfff3edff,16));
        row.addView(mood,new LinearLayout.LayoutParams(dp(110),dp(30)));
        progress=label("",13,MUTED,false);progress.setGravity(Gravity.START|Gravity.CENTER_VERTICAL);
        line(card,progress,26,2);
        meter=new ProgressBar(this,null,android.R.attr.progressBarStyleHorizontal);
        meter.setProgressTintList(android.content.res.ColorStateList.valueOf(0xff9662df));
        meter.setProgressBackgroundTintList(android.content.res.ColorStateList.valueOf(0xffebe5fa));
        line(card,meter,12,0);
        reward=label("",13,PURPLE,false);reward.setGravity(Gravity.START|Gravity.CENTER_VERTICAL);
        line(card,reward,28,2);
        shortcuts(new String[]{"和她击掌","送个比心"},i->{if(i==0)pet.highFive();else pet.react(0);});
        shortcuts(new String[]{"相伴日历","回忆相册","送礼物"},i->{if(i==0)calendar();else if(i==1)library(true);else gifts();});
        option("记录好感度和心情","bond");
        updateJournal();
    }
    private void updateJournal(){
        if(tab!=3 || meter==null)return;
        Bond b=pet.bond;
        int l=b.level(),points=b.points();
        boolean max=points==Bond.MAX;
        int goal=max?Bond.MAX:Bond.MARKS[l+1];
        title.setText("Lv. "+(l+1)+"   "+Bond.TITLES[l]);
        mood.setText(!b.enabled()?b.mood():"心情 · "+(pet.asleep?"熟睡":b.mood()));
        progress.setText("好感度   "+points+" / "+goal+(b.enabled()&&!max?"     每日最多 +12":""));
        meter.setMax(goal);meter.setProgress(points);
        reward.setText(!b.enabled()?"已保留进度，重新开启后继续记录":max?"已解锁全部奖励 · 彩虹星愿":
            "再得 "+(goal-points)+" 点解锁「"+Bond.REWARDS[l+1]+"」");
        main.removeCallbacks(tick);
        if(current==this && b.enabled())main.postDelayed(tick,1000);
    }
    private void score(String line){
        gameScore.setText("你   "+player+"    :    "+kiana+"   琪亚娜");gameLine.setText(line);
    }
    private void play(int hand){
        long now=SystemClock.uptimeMillis();
        if(now<locked || player==2 || kiana==2)return;
        locked=now+1450;
        int other=opponent;opponent=random.nextInt(3);
        boolean draw=other==hand,win=(hand+1)%3==other;
        if(win)player++;else if(!draw)kiana++;
        String result=draw?"平局":win?"你赢了":"她赢了";
        score("她出"+PetView.HAND[other]+"   ·   "+result+(player==2||kiana==2?"整场！":"！"));
        pet.hand(other,draw?6:win?(player==2?7:5):4);
    }
    private long locked;
    private void tiles(String[] names,String sheet,int offset){
        LinearLayout row=stack(true);line(content,row,tab==2?100:118,3);
        for(int i=0;i<names.length;i++){
            int j=i;
            LinearLayout card=stack(false);
            GradientDrawable base=shape(Color.WHITE,17);base.setStroke(dp(1),0xffede8f7);
            card.setBackground(base);card.setClipToOutline(true);
            card.setForeground(getDrawable(android.R.drawable.list_selector_background));
            ImageView img=new ImageView(this);img.setImageBitmap(PetView.picture(this,"desk-"+sheet+"-"+(i+offset)));
            img.setScaleType(ImageView.ScaleType.FIT_CENTER);
            line(card,img,69,0);line(card,label(names[i],14,INK,true),28,0);
            card.setContentDescription(names[i]);
            card.setOnClickListener(v->{if(tab==0)pet.react(j);else if(tab==1)pet.daily(j);else play(j);});
            cell(row,card,3);
        }
    }
    private interface Pick{void click(int index);}
    private void shortcuts(String[] names,Pick run){
        LinearLayout row=stack(true);line(content,row,48,tab==2?6:12);
        for(int i=0;i<names.length;i++){
            int j=i;TextView button=label(names[i],14,PURPLE,true);button.setBackground(shape(0xffeee9fc,14));
            button.setOnClickListener(v->run.click(j));cell(row,button,3);
        }
    }
    private void slider(String name,String key,int min,int max,int fallback,String unit){
        TextView t=label("",14,INK,true);t.setGravity(Gravity.CENTER_VERTICAL);line(content,t,32,1);
        SeekBar s=new SeekBar(this);s.setMax(max-min);s.setProgress(prefs.getInt(key,fallback)-min);
        t.setText(name+"    "+(min+s.getProgress())+unit);s.setContentDescription(name);
        s.setOnSeekBarChangeListener(new SeekBar.OnSeekBarChangeListener(){
            public void onStartTrackingTouch(SeekBar bar){}
            public void onStopTrackingTouch(SeekBar bar){prefs.edit().putInt(key,bar.getProgress()+min).apply();}
            public void onProgressChanged(SeekBar bar,int value,boolean user){t.setText(name+"    "+(min+value)+unit);}
        });
        line(content,s,40,0);
    }
    private void option(String name,String key){
        Switch s=new Switch(this);s.setText(name);s.setTextSize(15);s.setTextColor(INK);
        s.setChecked(prefs.getBoolean(key,!key.equals("roam")&&!key.equals("eco")));
        s.setOnCheckedChangeListener((b,on)->{
            prefs.edit().putBoolean(key,on).apply();
            if(key.equals("bond"))updateJournal();else if(!pet.pinned&&!pet.asleep)pet.idle();
        });
        line(content,s,48,0);
    }
    private void toggle(){
        if(FloatPet.active!=null){
            stopService(new Intent(this,FloatPet.class));return;
        }
        if(!Settings.canDrawOverlays(this)){
            new AlertDialog.Builder(this).setTitle("允许悬浮显示")
                .setMessage("请在系统列表中选择「琪亚娜桌宠」，允许显示在其他应用上层，然后返回这里。\n\n只在应用内互动无需此权限。开启后可长按角色或从通知里关闭。")
                .setNegativeButton("仅在应用内玩",null).setPositiveButton("去设置",(d,w)->{
                    needGrant=true;
                    try{startActivity(new Intent(Settings.ACTION_MANAGE_OVERLAY_PERMISSION,Uri.parse("package:"+getPackageName())));}
                    catch(ActivityNotFoundException | SecurityException e){
                        needGrant=false;say("请在系统设置手动授权悬浮窗");
                    }
                }).show();
        }else requestStart();
    }
    private void requestStart(){
        if(Build.VERSION.SDK_INT>=33 && checkSelfPermission(android.Manifest.permission.POST_NOTIFICATIONS)!=0 &&
                !prefs.getBoolean("asked",false)){
            prefs.edit().putBoolean("asked",true).apply();
            requestPermissions(new String[]{android.Manifest.permission.POST_NOTIFICATIONS},41);
        }else begin();
    }
    public void onRequestPermissionsResult(int code,String[] permissions,int[] result){
        super.onRequestPermissionsResult(code,permissions,result);
        if(code==41)begin();
    }
    private void begin(){
        if(waiting || !Settings.canDrawOverlays(this))return;
        waiting=true;refresh();
        try{startForegroundService(new Intent(this,FloatPet.class));}
        catch(RuntimeException ex){waiting=false;refresh();say("启动失败，请检查系统权限");}
        main.postDelayed(()->{waiting=false;refresh();},3000);
    }
    static void update(){if(current!=null){current.waiting=false;current.refresh();}}
    private void refresh(){
        boolean on=FloatPet.active!=null;
        launch.setEnabled(!waiting);
        launch.setText(on?"关闭悬浮陪伴":waiting?"正在开启…":"开启悬浮陪伴");
        GradientDrawable bg=new GradientDrawable(GradientDrawable.Orientation.LEFT_RIGHT,
                on?new int[]{0xff4b4169,0xff635388}:new int[]{0xff7956d7,0xff9a65e3});
        bg.setCornerRadius(dp(18));launch.setBackground(bg);
        if(on)say("已开启，回到桌面就能看到我！");
    }
    protected void onStart(){
        super.onStart();current=this;FloatPet.homeVisible=true;
        if(FloatPet.active!=null)FloatPet.active.sync();
        pet.activate();refresh();updateJournal();updateClock();Life.visit(pet);
    }
    protected void onResume(){
        super.onResume();
        if(needGrant){
            needGrant=false;
            main.postDelayed(()->{
                if(current!=this)return;
                if(Settings.canDrawOverlays(this))requestStart();else say("仍可在应用内互动");
            },320);
        }
    }
    protected void onStop(){
        if(current==this){
            current=null;FloatPet.homeVisible=false;
            if(FloatPet.active!=null)FloatPet.active.sync();
        }
        main.removeCallbacks(tick);
        main.removeCallbacks(refreshClock);pet.deactivate();super.onStop();
    }
    protected void onDestroy(){main.removeCallbacksAndMessages(null);super.onDestroy();}
}
