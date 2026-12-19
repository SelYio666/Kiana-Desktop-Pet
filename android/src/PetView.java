package io.github.selyio666.kianapet;

import android.content.*;
import android.graphics.*;
import android.graphics.drawable.*;
import android.util.LruCache;
import android.os.SystemClock;
import android.view.*;
import android.widget.ImageView;
import java.io.*;
import java.util.Random;

final class PetView extends ImageView {
    static final String[] TYPES={"q","full","desk"};
    static final String[] NAMES={"Q 版","全身","半身"};
    static final String[] DAILY={"读星图","喝热饮","听歌","抱橘猫"};
    static final String[] REACT={"比心","害羞","鼓脸","喂饭团"};
    static final String[] HAND={"石头","剪刀","布"};
    static final String[] ANSWERS={"看，这一页是月亮！","给你，别烫着啦！","分你一边耳机！","它在打呼噜呢。"};
    static final LruCache<String,Bitmap> pictures=new LruCache<String,Bitmap>(10*1024*1024){
        protected int sizeOf(String key,Bitmap image){return image.getByteCount();}
    };
    static Bitmap picture(Context c,String name){
        Bitmap b=pictures.get(name);
        if(b==null){
            try(InputStream stream=c.getAssets().open(name+(name.equals("walk")?".png":".static.webp"))){
                b=BitmapFactory.decodeStream(stream);
                if(b!=null)pictures.put(name,b);
            }catch(IOException ignored){}
        }
        return b;
    }
    interface Host {
        void changed();
        void say(String line);
        void drag(float dx,float dy,boolean finish);
        void menu();
        void resize(float scale);
    }
    private final ScaleGestureDetector pinch;
    final Host host;
    final SharedPreferences prefs;
    final Bond bond;
    private final Random random=new Random();
    int form,day=-1;
    boolean asleep,compact;
    private String shown="";
    private final GestureDetector detector;
    private int streak,lastHit=-1,lastDay=-1;
    private long lastTap,poutTime=-10000;
    private boolean dragging;
    private float firstX,firstY;
    private final boolean floating;
    private int phase;
    private final Runnable idleTask=this::idle;
    private final Runnable phaseTask=this::advanceDay;
    private final Runnable autoTask=this::startAuto;
    boolean pinned,resting,walking;
    void step(int direction,long now){
        if(form==2)return;
        int phase=(int)((now/174)%4);
        String next="walk"+form+phase;
        setScaleX(direction);
        if(!next.equals(shown)){
            stopMovie();walking=true;shown=next;setImageBitmap(Life.step(getContext(),form,phase));
        }
    }
    private boolean scaling;
    private int phasePower=-2,sequence=-1;
    private int snack=-1;
    private final Paint giftPaint=new Paint(Paint.ANTI_ALIAS_FLAG);
    private long lastTouch=SystemClock.uptimeMillis();
    private final Runnable settle=()->{if(resting && economy())show("base");};
    private final Runnable celebrate=()->special(3,false);
    private final Runnable lose=()->special(4,false);
    private final Runnable heartbeat=this::pulse;
    boolean economy(){return prefs.getBoolean("eco",false) && SystemClock.uptimeMillis()-lastTouch>30000;}
    private void pulse(){
        if(!isAttachedToWindow())return;
        postDelayed(heartbeat,2000);
        if(!isShown()||getWindowVisibility()!=VISIBLE)return;
        long now=System.currentTimeMillis();
        for(String key:new String[]{"focus","water"}){
            long due=prefs.getLong(key,0);
            if(due>0 && now>=due){
                boolean drink=key.equals("water");
                Life.timer(prefs,key,drink?prefs.getInt("waterMins",45):0);
                if(!compact&&!dragging&&!pinned&&!asleep&&resting){
                    if(drink)startDay(1);else special(1,false);
                }
                host.say(drink?"喝口水吧，舰长！":"专注结束，起来活动一下吧！");
                return;
            }
        }
        if(!compact&&resting&&!dragging&&prefs.getBoolean("routine",true)){
            if(prefs.getBoolean("pajamas",false)&&Archive.has(getContext(),"wardrobe.png")&&!walking
                && !shown.equals("wear"+Life.outfit(prefs))&&(Life.outfit(prefs)>0||shown.startsWith("wear")))idle();
            int h=Life.hour();
            if(!prefs.getString("dayMark","").equals(Life.today()+h)){
                prefs.edit().putString("dayMark",Life.today()+h).apply();
                if(h==12||h==7||h==15||h==19||h==23){
                    if(h==12)reaction(3,false);else if(h==7)special(1,false);
                    else if(h==23)special(7,false);else startDay(h==15?1:3);
                    host.say(Life.routine(h));return;
                }
            }
            if(now>=nextPower&&!economy()){
                nextPower=now+30000;
                int power=Life.battery(getContext());
                if(power!=phasePower){
                    boolean changed=phasePower!=-2;phasePower=power;
                    if(power<0){special(0,false);host.say("快没电啦，我也困了……");}
                    if(power==1&&changed){spark(false);host.say("充电中，能量补给！");}
                    invalidate();
                }
            }
        }
    }
    private long nextPower;
    void special(int index,boolean manual){
        cancel();asleep=false;sequence=index;lastTouch=SystemClock.uptimeMillis();
        if(!moviesEnabled()||!movie(Life.KEYS[index],false)){
            show(Life.FALL[index]);
            if(index==6){secondName="daily-6";postDelayed(second,760);}
        }
        Life.remember(prefs,index);
        if(manual)respond(index==4?"委屈":index==2?"小生气":"开心",Life.WORDS[index],index==3);
        else if(index==3||index==11)spark(index==3);
        postDelayed(idleTask,4450);host.changed();
    }
    void pin(){
        if(day<0){host.say("先选择一个日常动作");return;}
        pinned=!pinned;
        prefs.edit().putInt("pinned",pinned?day:-1).apply();
        removeCallbacks(idleTask);if(!pinned)postDelayed(idleTask,12000);
        host.say(pinned?"已保持当前动作":"已解除保持");host.changed();
    }
    private void startAuto(){
        if(!prefs.getBoolean("auto",true) || !isShown() || compact || asleep)return;
        if(economy()){if(!shown.startsWith("wear"))show("base");postDelayed(autoTask,120000);return;}
        if(prefs.getBoolean("routine",true)){
            int h=Life.hour();
            if(Life.night()){special(random.nextBoolean()?0:7,false);return;}
            String feeling=bond.mood();
            if(feeling.equals("小生气")){special(2,false);return;}
            if(feeling.equals("甜蜜")){startDay(3);return;}
            if(feeling.equals("兴奋")){special(11,false);return;}
            if(random.nextBoolean()){
                if(h<10)special(random.nextBoolean()?1:9,false);
                else if(h<14)special(random.nextBoolean()?10:11,false);
                else if(h<18)startDay(random.nextInt(3));
                else if(random.nextBoolean())startDay(3);else special(10,false);
                return;
            }
        }
        int choice=random.nextInt(4);
        if(choice==lastDay)choice=(choice+1)%4;
        startDay(choice);
    }
    private String secondName;
    private final Runnable second=()->show(secondName);
    private final Runnable afterMeal=()->reaction(0,false);
    PetView(Context context,Host h,boolean overlay){
        super(context);
        host=h;floating=overlay;
        prefs=context.getSharedPreferences("pet",0);
        bond=new Bond(prefs);
        form=prefs.getInt("form",0);
        setContentDescription("琪亚娜，单击互动，双击换形态，长按打开菜单");
        setScaleType(ScaleType.FIT_CENTER);
        setClickable(true);
        pinch=new ScaleGestureDetector(context,new ScaleGestureDetector.SimpleOnScaleGestureListener(){
            public boolean onScale(ScaleGestureDetector d){host.resize(d.getScaleFactor());return true;}
        });
        pinch.setQuickScaleEnabled(false);
        detector=new GestureDetector(context,new GestureDetector.SimpleOnGestureListener(){
            public boolean onDown(MotionEvent e){return true;}
            public boolean onSingleTapConfirmed(MotionEvent e){
                if(compact){compact(false);special(5,false);return true;}
                tap(e.getY()<getHeight()*(form==1?.25f:.48f));return true;
            }
            public boolean onDoubleTap(MotionEvent e){
                if(compact)compact(false);else changeForm((form+1)%3);
                return true;
            }
            public void onLongPress(MotionEvent e){if(!dragging)host.menu();}
        });
    }
    private void cancel(){
        resting=false;sequence=-1;snack=-1;
        if(walking){walking=false;setScaleX(1f);}
        if(pinned){pinned=false;prefs.edit().remove("pinned").apply();}
        removeCallbacks(celebrate);removeCallbacks(lose);removeCallbacks(settle);
        effectStart=-1;
        removeCallbacks(idleTask);removeCallbacks(phaseTask);removeCallbacks(autoTask);
        removeCallbacks(second);removeCallbacks(afterMeal);day=-1;
    }
    private void clear(){
        removeCallbacks(heartbeat);pinned=false;cancel();stopMovie();shown="";setImageDrawable(null);
    }
    void activate(){
        removeCallbacks(heartbeat);postDelayed(heartbeat,2000);
        int selected=prefs.getInt("form",0);
        if(selected!=form){form=selected;streak=0;poutTime=-10000;}
        int keep=prefs.getInt("pinned",-1);
        if(compact)compact(true);else if(keep>=0&&keep<4){
            startDay(keep);pinned=true;removeCallbacks(idleTask);prefs.edit().putInt("pinned",keep).apply();
        }else if(asleep)sleep(true);else idle();
    }
    void deactivate(){clear();}
    protected void onDetachedFromWindow(){clear();super.onDetachedFromWindow();}
    private void stopMovie(){
        Drawable d=getDrawable();
        if(d instanceof AnimatedImageDrawable)((AnimatedImageDrawable)d).stop();
    }
    private boolean movie(String pose,boolean loop){
        String key=TYPES[form]+"-"+pose;
        Drawable current=getDrawable();
        if(key.equals(shown) && current instanceof AnimatedImageDrawable){
            AnimatedImageDrawable running=(AnimatedImageDrawable)current;
            if(!loop)running.stop();
            if(!running.isRunning())running.start();
            return true;
        }
        try{
            File file=new File(Archive.folder(getContext()),key+".webp");
            String path=key+".webp";
            Drawable d=ImageDecoder.decodeDrawable(file.isFile()?ImageDecoder.createSource(file):ImageDecoder.createSource(getResources().getAssets(),path));
            if(!(d instanceof AnimatedImageDrawable))return false;
            AnimatedImageDrawable clip=(AnimatedImageDrawable)d;
            clip.setRepeatCount(loop?AnimatedImageDrawable.REPEAT_INFINITE:0);
            stopMovie();shown=key;setImageDrawable(clip);clip.start();return true;
        }catch(IOException | RuntimeException ex){return false;}
    }
    private void show(String pose){
        if(pose.equals("idle") || pose.equals("sleep") || pose.equals("lift") || pose.equals("pat")){
            if(movie(pose,!pose.equals("pat")))return;
            pose="base";
        }
        String key=TYPES[form]+"-"+pose;
        if(key.equals(shown))return;
        stopMovie();shown=key;setImageBitmap(picture(getContext(),key));
    }
    void changeForm(int value){
        form=value;lastHit=-1;poutTime=-10000;
        prefs.edit().putInt("form",form).apply();activate();host.changed();
    }
    void compact(boolean value){
        compact=value;
        if(value){clear();postDelayed(heartbeat,2000);setImageBitmap(picture(getContext(),"q-mini"));}
        else activate();
        host.changed();
    }
    void idle(){
        cancel();asleep=false;
        resting=true;
        int wear=Life.outfit(prefs);
        if(wear>0&&Archive.has(getContext(),"wardrobe.png")){stopMovie();shown="wear"+wear;setImageBitmap(Life.costume(getContext(),form,wear));}
        else{
            show(prefs.getBoolean("motion",true)&&!economy()?"idle":"base");
            if(prefs.getBoolean("eco",false))postDelayed(settle,31000);
        }
        if(prefs.getBoolean("auto",true))postDelayed(autoTask,24000+random.nextInt(15000));
    }
    void sleep(boolean on){
        cancel();asleep=on;
        if(on){if(!moviesEnabled()||!movie("pillow",true))show("sleep");}else idle();
        host.changed();
    }
    void action(String pose,long duration){
        cancel();asleep=false;show(pose);postDelayed(idleTask,duration);host.changed();
    }
    void react(int i){reaction(i,true);}
    private void reaction(int i,boolean manual){
        boolean peace=i==3 && SystemClock.uptimeMillis()-poutTime<=8000;
        poutTime=i==2?SystemClock.uptimeMillis():-10000;
        streak=0;cancel();asleep=false;
        if((i==0||i==2) && moviesEnabled() && movie(i==0?"heart":"stomp",false)){
            postDelayed(idleTask,4400);
        }else{
            show("reactions-"+i);
            secondName="reactions-"+(4+i);postDelayed(second,550);postDelayed(idleTask,3000);
        }
        if(i==2)Life.remember(prefs,2);
        if(peace)postDelayed(afterMeal,2500);
        if(manual)respond(new String[]{"甜蜜","害羞","小生气","满足"}[i],
            new String[]{"舰长，接好啦！","不许偷看……","哼，快来哄哄我！","好吃！再来一个！"}[i],i==0 || i==1);
        else if(i==0){spark(true);host.say("好啦，不生气啦！");}
    }
    private boolean moviesEnabled(){return prefs.getBoolean("movies",true);}
    void hand(int move,int result){
        action("guess-"+(1+move),3200);
        secondName="guess-"+result;postDelayed(second,1150);
        int losses=(result==5||result==7)?prefs.getInt("rpsLoss",0)+1:0;
        prefs.edit().putInt("rpsLoss",losses).apply();
        if(losses>=2)postDelayed(lose,2200);
        bond.contact(result==4?"兴奋":result==5?"委屈":result==6?"惊讶":"开心");
        host.changed();
    }
    void daily(int i){
        startDay(i);
        respond(i==3?"甜蜜":i==2?"兴奋":"开心",
            new String[]{"一起找找月亮吧。","来杯热可可？","这首歌你也听听！","嘘，它要睡着啦。"}[i],i==3);
    }
    private void startDay(int i){
        cancel();asleep=false;lastDay=day=i;phase=0;
        if(i==2)Life.remember(prefs,6);
        if(!((i==3||i==2) && moviesEnabled() && movie(i==3?"cat":"music",true))){
            show("daily-"+i);postDelayed(phaseTask,2400);
        }
        host.changed();postDelayed(idleTask,12000);
    }
    void answer(){
        if(day<0)return;
        removeCallbacks(phaseTask);removeCallbacks(idleTask);
        if(!shown.endsWith("-cat")&&!shown.endsWith("-music")){
            phase=1;show("daily-"+(day+4));postDelayed(phaseTask,2600);
        }
        respond(day==3?"甜蜜":day==2?"兴奋":"开心",ANSWERS[day],day==3);
        if(!pinned)postDelayed(idleTask,8500);
    }
    private void advanceDay(){
        if(day<0)return;
        phase=1-phase;show("daily-"+(day+4*phase));postDelayed(phaseTask,phase==0?2900:1650);
    }
    void tap(boolean head){
        if(asleep){special(1,false);host.say("睡饱啦，出发！");return;}
        if(!head && day>=0){answer();return;}
        long t=SystemClock.uptimeMillis();
        if(head)Life.count(prefs,"pats");
        int kind=head?0:1;
        streak=(kind==lastHit && t-lastTap<5000)?streak+1:1;
        lastHit=kind;lastTap=t;
        if(streak>=3){react(head?1:2);streak=0;return;}
        if(head)action("pat",4400);
        else special(8,false);
        String line=head?"嘿嘿，再摸一下？":"舰长，今天也一起加油吧！";
        if(bond.enabled() && bond.level()>=1 && !head)line="嘿，我们可是最佳搭档！";
        respond("开心",line,head);
    }
    int lastDaily(){return lastDay<0?3:lastDay;}
    void gift(int i){
        Life.count(prefs,"gifts");
        if(i==0)reaction(3,true);
        else{
            if(i==1)startDay(1);else if(i==2)special(7,false);else special(3,false);
            respond("甜蜜",new String[]{"","奶茶是我的最爱！","今晚要抱着它睡！","花好香，谢谢舰长！"}[i],true);
        }
        snack=i;invalidate();
        host.say("收到"+Life.GIFTS[i]+"啦，谢谢舰长！");
    }
    void highFive(){
        action("guess-3",2000);respond("兴奋","击掌！说好了，一起加油！",false);
    }
    private void respond(String mood,String words,boolean hearts){
        boolean promoted=bond.contact(mood);
        if(promoted && !pinned && sequence!=3){
            removeCallbacks(idleTask);
            postDelayed(celebrate,sequence>=0||shown.endsWith("-heart")||shown.endsWith("-pat")?4430:2400);
        }
        host.changed();
        host.say(promoted?"Lv. "+(bond.level()+1)+" · "+Bond.TITLES[bond.level()]:words);
        if(!mood.equals("小生气"))spark(hearts);
    }
    private final Paint effect=new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Path path=new Path();
    private long effectStart=-1;
    private boolean pink;
    private int tier;
    private void spark(boolean hearts){
        if(!prefs.getBoolean("effects",true))return;
        tier=bond.enabled()?bond.level():0;pink=hearts;
        effectStart=SystemClock.uptimeMillis();invalidate();
    }
    protected void onDraw(Canvas canvas){
        super.onDraw(canvas);
        if(snack>=0){
            giftPaint.setTextSize(getHeight()*.15f);
            canvas.drawText(new String[]{"🍙","🧋","🧸","💐"}[snack],getWidth()*.6f,getHeight()*.38f,giftPaint);
        }
        if(resting&&!walking&&phasePower==1&&prefs.getBoolean("routine",true)){
            float x=getWidth()*.5f+Math.min(getWidth(),getHeight())*(form==1?.26f:.39f),y=getHeight()*.47f,r=getHeight()*.05f;
            effect.setStyle(Paint.Style.FILL);effect.setColor(0x4496f9ff);
            canvas.drawCircle(x,y,1.5f*r,effect);
            path.rewind();path.moveTo(x,y-r);path.lineTo(x+r*.68f,y);path.lineTo(x,y+r);path.lineTo(x-r*.68f,y);path.close();
            effect.setStyle(Paint.Style.FILL);effect.setColor(0xee96f9ff);canvas.drawPath(path,effect);
            effect.setStyle(Paint.Style.STROKE);effect.setStrokeWidth(2);effect.setColor(Color.WHITE);canvas.drawPath(path,effect);
        }
        if(effectStart<0)return;
        float t=(SystemClock.uptimeMillis()-effectStart)/1000f;
        if(t>=1.65f){effectStart=-1;return;}
        int count=(pink && tier>=2) || (!pink && tier>=3)?8:4;
        float w=getWidth(),h=getHeight(),u=Math.min(w,h);
        for(int i=0;i<count;i++){
            float p=(t-i*.64f/count);
            if(p<0 || p>1)continue;
            float x=w*.5f+(i%2==0?-1:1)*u*((form==1?.23f:.34f)+.054f*(float)Math.sin(5*p+i));
            float y=h*(form==1?.34f:.52f)-p*h*.32f;
            float r=u*.044f*(float)Math.sin(3.14159*p);
            boolean heart=tier>=4?i%2==0:pink;
            path.rewind();
            if(heart){
                path.moveTo(x,y+r);path.cubicTo(x-2*r,y-r*.33f,x-r*.65f,y-1.47f,x,y-r*.33f);
                path.cubicTo(x+r*.65f,y-1.47f,x+2*r,y-r*.33f,x,y+r);
            }else{
                for(int k=0;k<8;k++){
                    float a=k*.7854f+p*.35f,len=k%2==0?r:r*.26f;
                    float xx=x+len*(float)Math.cos(a),yy=y+len*(float)Math.sin(a);
                    if(k==0)path.moveTo(xx,yy);else path.lineTo(xx,yy);
                }
            }
            path.close();
            effect.setStyle(Paint.Style.FILL);effect.setColor(heart?0xfff077ac:tier>=3?0xffa16aea:0xffffcf63);
            if(tier>=5)effect.setColor(tier==9?Color.HSVToColor(new float[]{(i*48+t*100)%360,.58f,1f}):tier==8?0xffffcc52:tier==7?0xff95bbff:tier==6?0xffff8a89:0xff6ef1d5);
            canvas.drawPath(path,effect);effect.setStyle(Paint.Style.STROKE);effect.setStrokeWidth(r*.16f);
            effect.setColor(Color.WHITE);canvas.drawPath(path,effect);
        }
        postInvalidateDelayed(33);
    }
    public boolean performClick(){super.performClick();tap(false);return true;}
    public boolean onTouchEvent(MotionEvent e){
        int a=e.getActionMasked();
        lastTouch=SystemClock.uptimeMillis();
        if(floating&&!compact){
            pinch.onTouchEvent(e);
            if(e.getPointerCount()>1||scaling){
                if(!scaling){
                    MotionEvent reset=MotionEvent.obtain(e);reset.setAction(MotionEvent.ACTION_CANCEL);
                    detector.onTouchEvent(reset);reset.recycle();
                    if(dragging){host.drag(0,0,true);idle();dragging=false;}
                }
                scaling=a!=MotionEvent.ACTION_UP && a!=MotionEvent.ACTION_CANCEL;
                if(!scaling)host.resize(0);return true;
            }
        }
        if(a==MotionEvent.ACTION_DOWN){firstX=e.getRawX();firstY=e.getRawY();dragging=false;}
        float dx=e.getRawX()-firstX,dy=e.getRawY()-firstY;
        if(floating && a==MotionEvent.ACTION_MOVE && !dragging &&
                Math.hypot(dx,dy)>ViewConfiguration.get(getContext()).getScaledTouchSlop()){
            dragging=true;
            MotionEvent cancelEvent=MotionEvent.obtain(e);
            cancelEvent.setAction(MotionEvent.ACTION_CANCEL);detector.onTouchEvent(cancelEvent);cancelEvent.recycle();
            if(!compact){cancel();asleep=false;show("lift");}
        }
        if(dragging){
            boolean end=a==MotionEvent.ACTION_UP || a==MotionEvent.ACTION_CANCEL;
            host.drag(dx,dy,end);
            if(end){dragging=false;if(!compact)idle();}
        }else detector.onTouchEvent(e);
        return true;
    }
}
