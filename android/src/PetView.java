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
            try(InputStream stream=c.getAssets().open(name+".png")){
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
    }
    final Host host;
    final SharedPreferences prefs;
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
    private void startAuto(){
        if(!prefs.getBoolean("auto",true) || !isShown() || compact || asleep)return;
        int choice=random.nextInt(4);
        if(choice==lastDay)choice=(choice+1)%4;
        daily(choice);
    }
    private String secondName;
    private final Runnable second=()->show(secondName);
    private final Runnable afterMeal=()->react(0);
    PetView(Context context,Host h,boolean overlay){
        super(context);
        host=h;floating=overlay;
        prefs=context.getSharedPreferences("pet",0);
        form=prefs.getInt("form",0);
        setContentDescription("琪亚娜，单击互动，双击换形态，长按打开菜单");
        setScaleType(ScaleType.FIT_CENTER);
        setClickable(true);
        detector=new GestureDetector(context,new GestureDetector.SimpleOnGestureListener(){
            public boolean onDown(MotionEvent e){return true;}
            public boolean onSingleTapConfirmed(MotionEvent e){
                if(compact){compact(false);return true;}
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
        removeCallbacks(idleTask);removeCallbacks(phaseTask);removeCallbacks(autoTask);
        removeCallbacks(second);removeCallbacks(afterMeal);day=-1;
    }
    private void clear(){
        cancel();stopMovie();shown="";setImageDrawable(null);
    }
    void activate(){
        int selected=prefs.getInt("form",0);
        if(selected!=form){form=selected;streak=0;poutTime=-10000;}
        if(compact)compact(true);else if(asleep)sleep(true);else idle();
    }
    void deactivate(){clear();}
    protected void onDetachedFromWindow(){clear();super.onDetachedFromWindow();}
    private void stopMovie(){
        Drawable d=getDrawable();
        if(d instanceof AnimatedImageDrawable)((AnimatedImageDrawable)d).stop();
    }
    private void show(String pose){
        String key=TYPES[form]+"-"+pose;
        if(key.equals(shown))return;
        stopMovie();shown=key;
        if(pose.equals("idle") || pose.equals("sleep") || pose.equals("lift") || pose.equals("pat")){
            try{
                Drawable d=ImageDecoder.decodeDrawable(ImageDecoder.createSource(getResources().getAssets(),key+".webp"));
                setImageDrawable(d);
                if(d instanceof AnimatedImageDrawable){
                    AnimatedImageDrawable movie=(AnimatedImageDrawable)d;
                    movie.setRepeatCount(pose.equals("pat")?0:AnimatedImageDrawable.REPEAT_INFINITE);
                    movie.start();
                }
                return;
            }catch(IOException | RuntimeException ex){key=TYPES[form]+"-base";}
        }
        setImageBitmap(picture(getContext(),key));
    }
    void changeForm(int value){
        form=value;lastHit=-1;poutTime=-10000;
        prefs.edit().putInt("form",form).apply();activate();host.changed();
    }
    void compact(boolean value){
        compact=value;
        if(value){clear();setImageBitmap(picture(getContext(),"q-mini"));}
        else activate();
        host.changed();
    }
    void idle(){
        cancel();asleep=false;
        show(prefs.getBoolean("motion",true)?"idle":"base");
        if(prefs.getBoolean("auto",true))postDelayed(autoTask,24000+random.nextInt(15000));
    }
    void sleep(boolean on){
        cancel();asleep=on;
        if(on)show("sleep");else idle();
        host.changed();
    }
    void action(String pose,long duration){
        cancel();asleep=false;show(pose);postDelayed(idleTask,duration);host.changed();
    }
    void react(int i){
        boolean peace=i==3 && SystemClock.uptimeMillis()-poutTime<=8000;
        poutTime=i==2?SystemClock.uptimeMillis():-10000;
        action("reactions-"+i,3000);
        secondName="reactions-"+(4+i);postDelayed(second,550);
        if(peace)postDelayed(afterMeal,2500);
        host.say(new String[]{"舰长，接好啦！","不许偷看……","哼，快来哄哄我！","好吃！再来一个！"}[i]);
    }
    void hand(int move,int result){
        action("guess-"+(1+move),3200);
        secondName="guess-"+result;postDelayed(second,1150);
    }
    void daily(int i){
        cancel();asleep=false;lastDay=day=i;phase=0;
        show("daily-"+i);host.changed();
        postDelayed(phaseTask,2400);postDelayed(idleTask,12000);
    }
    void answer(){
        if(day<0)return;
        removeCallbacks(phaseTask);removeCallbacks(idleTask);
        phase=1;show("daily-"+(day+4));host.say(ANSWERS[day]);
        postDelayed(phaseTask,2600);postDelayed(idleTask,8500);
    }
    private void advanceDay(){
        if(day<0)return;
        phase=1-phase;show("daily-"+(day+4*phase));postDelayed(phaseTask,phase==0?2900:1650);
    }
    void tap(boolean head){
        if(asleep){sleep(false);host.say("睡饱啦，出发！");return;}
        if(!head && day>=0){answer();return;}
        long t=SystemClock.uptimeMillis();
        int kind=head?0:1;
        streak=(kind==lastHit && t-lastTap<5000)?streak+1:1;
        lastHit=kind;lastTap=t;
        if(streak>=3){react(head?1:2);streak=0;return;}
        action(head?"pat":"wave",head?4400:1800);
        host.say(head?"嘿嘿，再摸一下？":"舰长，今天也一起加油吧！");
    }
    public boolean performClick(){super.performClick();tap(false);return true;}
    public boolean onTouchEvent(MotionEvent e){
        int a=e.getActionMasked();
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
