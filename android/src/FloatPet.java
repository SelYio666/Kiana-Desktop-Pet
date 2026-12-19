package io.github.selyio666.kianapet;

import android.app.*;
import android.content.*;
import android.content.res.Configuration;
import android.graphics.*;
import android.graphics.drawable.GradientDrawable;
import android.os.*;
import android.provider.Settings;
import android.view.*;
import android.widget.*;

public final class FloatPet extends Service implements PetView.Host {
    static FloatPet active;
    static boolean homeVisible;
    static final String CHANNEL="companion";
    private static final String STOP="pet.stop";
    private final Handler main=new Handler(Looper.getMainLooper());
    private WindowManager wm;
    private WindowManager.LayoutParams lp;
    private FrameLayout box;
    private PetView pet;
    private SharedPreferences prefs;
    private boolean panel,attached,dragging,registered,screenOn=true,closing;
    private float posX,posY;
    private int originX,originY;
    private float scaleDp;
    private boolean edge,cruising;
    private int direction=1;
    private long pauseUntil,nextStop;
    private TextView bubble;
    private WindowManager.LayoutParams bp;
    private android.animation.ValueAnimator snap;
    private final Runnable clearBubble=()->{
        if(bubble!=null){try{wm.removeViewImmediate(bubble);}catch(IllegalArgumentException ignored){}bubble=null;}
    };
    private final Runnable walk=this::step;
    private void step(){
        if(!attached||closing)return;
        long now=SystemClock.uptimeMillis();
        boolean moving=!panel&&!dragging&&!pet.compact&&pet.resting&&!pet.economy()&&!pet.asleep
           &&(snap==null||!snap.isRunning())&&prefs.getBoolean("roam",false)&&now>pauseUntil&&bubble==null;
        main.postDelayed(walk,moving?42:900);
        if(!moving){if(pet.walking)pet.idle();return;}
        if(!cruising){cruising=true;nextStop=now+9000;}
        lp.y=Math.min(maxY,lp.y+dp(4));
        if(lp.y==maxY){
            pet.step(direction,now);
            lp.x=Math.min(maxX,Math.max(0,lp.x+direction*dp(2)));
            if(lp.x==0||lp.x==maxX)direction=-direction;
            if(now>=nextStop){
                pauseUntil=now+6500;nextStop=now+18000;pet.special(10,false);
            }
        }
        posX=(float)lp.x/Math.max(1,maxX);posY=(float)lp.y/Math.max(1,maxY);layout();
    }
    public void resize(float factor){
        if(panel||pet.compact)return;
        if(snap!=null&&snap.isRunning())snap.cancel();
        if(scaleDp==0)scaleDp=prefs.getInt("size",142);
        if(factor>0)scaleDp=Math.min(220,Math.max(86,scaleDp*factor));
        else{prefs.edit().putInt("size",Math.round(scaleDp)).apply();scaleDp=0;}
        changed();
    }
    private final BroadcastReceiver screen=new BroadcastReceiver(){
        public void onReceive(Context c,Intent i){
            screenOn=!Intent.ACTION_SCREEN_OFF.equals(i.getAction());
            sync();
        }
    };
    private final Runnable check=new Runnable(){
        public void run(){
            if(closing)return;
            if(!Settings.canDrawOverlays(FloatPet.this)){end();return;}
            main.postDelayed(this,5000);
        }
    };
    public IBinder onBind(Intent intent){return null;}
    public void onCreate(){
        super.onCreate();
        wm=getSystemService(WindowManager.class);
        prefs=getSharedPreferences("pet",0);
        posX=prefs.getFloat("x",.96f);posY=prefs.getFloat("y",.82f);
        lp=new WindowManager.LayoutParams(1,1,WindowManager.LayoutParams.TYPE_APPLICATION_OVERLAY,
            WindowManager.LayoutParams.FLAG_NOT_FOCUSABLE|WindowManager.LayoutParams.FLAG_NOT_TOUCH_MODAL,
            PixelFormat.TRANSLUCENT);
        lp.gravity=Gravity.TOP|Gravity.LEFT;
        lp.setTitle("Kiana companion");
        box=new FrameLayout(this);
        pet=new PetView(this,this,true);
        box.addView(pet,new FrameLayout.LayoutParams(-1,-1));
    }
    private void notifyRunning(){
        NotificationManager n=getSystemService(NotificationManager.class);
        n.createNotificationChannel(new NotificationChannel(CHANNEL,"悬浮陪伴",NotificationManager.IMPORTANCE_LOW));
        PendingIntent open=PendingIntent.getActivity(this,1,new Intent(this,Home.class),PendingIntent.FLAG_IMMUTABLE);
        PendingIntent stop=PendingIntent.getService(this,2,new Intent(this,FloatPet.class).setAction(STOP),PendingIntent.FLAG_IMMUTABLE);
        Notification notice=new Notification.Builder(this,CHANNEL)
            .setSmallIcon(R.drawable.notification).setContentTitle("琪亚娜正在陪伴你")
            .setContentText("长按角色打开菜单，轻点通知返回设置")
            .setOngoing(true).setContentIntent(open).setOnlyAlertOnce(true)
            .addAction(new Notification.Action.Builder(null,"关闭悬浮",stop).build()).build();
        startForeground(19,notice);
    }
    public int onStartCommand(Intent intent,int flags,int id){
        if(intent==null || STOP.equals(intent.getAction()) || !Settings.canDrawOverlays(this)){
            end();return START_NOT_STICKY;
        }
        try{
            notifyRunning();
            if(!registered){
                IntentFilter f=new IntentFilter(Intent.ACTION_SCREEN_OFF);
                f.addAction(Intent.ACTION_SCREEN_ON);f.addAction(Intent.ACTION_USER_PRESENT);
                if(Build.VERSION.SDK_INT>=33)registerReceiver(screen,f,Context.RECEIVER_NOT_EXPORTED);
                else registerReceiver(screen,f);
                registered=true;
            }
            active=this;main.removeCallbacks(check);main.post(check);
            sync();
            Home.update();
        }catch(RuntimeException e){fail(e);}
        return START_NOT_STICKY;
    }
    private void fail(RuntimeException e){
        android.util.Log.e("KianaPet","Overlay stopped",e);
        Toast.makeText(this,"悬浮窗未能启动，请检查显示在其他应用上层的权限。",Toast.LENGTH_LONG).show();
        end();
    }
    private void end(){
        closing=true;main.removeCallbacksAndMessages(null);detach();
        if(active==this)active=null;
        stopForeground(STOP_FOREGROUND_REMOVE);stopSelf();Home.update();
    }
    public void onDestroy(){
        if(registered)unregisterReceiver(screen);
        closing=true;main.removeCallbacksAndMessages(null);detach();
        if(active==this)active=null;
        Home.update();super.onDestroy();
    }
    private void detach(){
        main.removeCallbacks(hideMenu);main.removeCallbacks(walk);main.removeCallbacks(clearBubble);clearBubble.run();
        if(snap!=null)snap.cancel();
        if(attached){
            attached=false;dragging=false;
            try{wm.removeViewImmediate(box);}catch(IllegalArgumentException ignored){}
        }
        pet.deactivate();
    }
    void sync(){
        if(closing)return;
        if(!Settings.canDrawOverlays(this)){end();return;}
        if(homeVisible || !screenOn || getSystemService(KeyguardManager.class).isKeyguardLocked()){
            detach();return;
        }
        try{
            if(!attached){
                panel=false;box.removeAllViews();box.addView(pet,new FrameLayout.LayoutParams(-1,-1));
                pet.activate();size();wm.addView(box,lp);attached=true;
                pauseUntil=SystemClock.uptimeMillis()+4500;main.post(walk);
            }else changed();
        }catch(RuntimeException e){fail(e);}
    }
    private int dp(int value){return Math.round(value*getResources().getDisplayMetrics().density);}
    private int maxX,maxY;
    private void size(){
        Rect frame=new Rect();
        if(Build.VERSION.SDK_INT>=30)frame.set(wm.getMaximumWindowMetrics().getBounds());
        else wm.getDefaultDisplay().getRectSize(frame);
        int w=frame.width(),h=frame.height();
        int base=dp(scaleDp>0?Math.round(scaleDp):prefs.getInt("size",142));
        if(w>h&&prefs.getBoolean("landscape",true))base=Math.round(base*.68f);
        int width=pet.form==0?(int)(base*.90f):pet.form==1?(int)(base*.98f):(int)(base*1.32f);
        int height=pet.form==0?base:pet.form==1?(int)(base*1.60f):(int)(base*.91f);
        if(pet.compact){height=dp(58);width=edge?dp(33):height;}
        if(!panel && pet.getParent()==box){
            FrameLayout.LayoutParams p=(FrameLayout.LayoutParams)pet.getLayoutParams();
            int target=pet.compact&&edge?height:-1;
            int gravity=posX<.5?Gravity.RIGHT:Gravity.LEFT;
            if(p.width!=target||p.gravity!=gravity){p.width=target;p.gravity=gravity;pet.setLayoutParams(p);}
        }
        if(panel){width=dp(238);height=dp(295);}
        lp.width=Math.min(width,w);lp.height=Math.min(height,Math.max(dp(90),h-dp(72)));
        maxX=Math.max(0,w-lp.width);maxY=Math.max(0,h-dp(76)-lp.height);
        lp.x=Math.round(posX*maxX);lp.y=Math.round(posY*maxY);
        lp.alpha=panel?1f:prefs.getInt("opacity",100)*.01f;
    }
    private void layout(){
        if(attached)try{wm.updateViewLayout(box,lp);}catch(RuntimeException e){fail(e);}
    }
    void resetPosition(){edge=false;pet.compact=false;posX=.96f;posY=.82f;cruising=false;changed();}
    public void changed(){
        if(!pet.compact)edge=false;
        pauseUntil=SystemClock.uptimeMillis()+5000;size();layout();
    }
    public void onConfigurationChanged(Configuration config){
        super.onConfigurationChanged(config);dragging=false;changed();
    }
    public void say(String text){
        if(!attached||panel||(!prefs.getBoolean("bubble",true)&&!text.startsWith("喝口水")&&!text.startsWith("专注结束")))return;
        main.removeCallbacks(clearBubble);clearBubble.run();
        bubble=new TextView(this);bubble.setText(text);bubble.setGravity(Gravity.CENTER);bubble.setTextSize(14);
        bubble.setTextColor(0xff49366d);bubble.setPadding(dp(12),dp(8),dp(12),dp(8));
        bubble.setMaxWidth(dp(225));GradientDrawable bg=new GradientDrawable();bg.setColor(0xfaf9f5ff);
        bg.setCornerRadius(dp(17));bubble.setBackground(bg);
        bubble.measure(0,0);
        bp=new WindowManager.LayoutParams(-2,-2,lp.type,lp.flags|WindowManager.LayoutParams.FLAG_NOT_TOUCHABLE,PixelFormat.TRANSLUCENT);
        bp.gravity=lp.gravity;bp.setTitle("Kiana reply");
        bp.x=Math.max(0,Math.min(maxX+lp.width-bubble.getMeasuredWidth(),lp.x+(lp.width-bubble.getMeasuredWidth())/2));
        bp.y=lp.y>bubble.getMeasuredHeight()+dp(4)?lp.y-bubble.getMeasuredHeight()-dp(3):lp.y+lp.height;
        try{wm.addView(bubble,bp);main.postDelayed(clearBubble,2650);}catch(RuntimeException e){bubble=null;}
    }
    public void drag(float dx,float dy,boolean finish){
        if(!attached || panel)return;
        if(!dragging){if(snap!=null)snap.cancel();clearBubble.run();originX=lp.x;originY=lp.y;dragging=true;}
        lp.x=Math.max(0,Math.min(maxX,originX+Math.round(dx)));
        lp.y=Math.max(0,Math.min(maxY,originY+Math.round(dy)));
        if(finish){
            dragging=false;
            if(maxX>0)posX=(float)lp.x/maxX;
            if(maxY>0)posY=(float)lp.y/maxY;
            pauseUntil=SystemClock.uptimeMillis()+8000;
            if(prefs.getBoolean("snap",true)&&Math.min(lp.x,maxX-lp.x)<dp(35)){
                int from=lp.x;
                posX=lp.x<maxX/2?0f:1f;
                if(prefs.getBoolean("peek",true)&&!pet.compact){
                    edge=true;pet.compact(true);
                    from=posX==0?Math.min(maxX,dp(20)):Math.max(0,maxX-dp(20));
                }
                snap=android.animation.ValueAnimator.ofInt(from,(int)(posX*maxX));
                snap.setDuration(290);snap.setInterpolator(new android.view.animation.BounceInterpolator());
                snap.addUpdateListener(a->{lp.x=(int)a.getAnimatedValue();layout();});snap.start();
            }
            prefs.edit().putFloat("x",posX).putFloat("y",posY).apply();
        }
        layout();
    }
    private final Runnable hideMenu=()->closeMenu();
    private void closeMenu(){
        main.removeCallbacks(hideMenu);
        if(!panel || !attached)return;
        panel=false;box.removeAllViews();box.addView(pet,new FrameLayout.LayoutParams(-1,-1));
        pet.activate();changed();
    }
    public void menu(){
        if(!attached || panel)return;
        clearBubble.run();if(snap!=null)snap.cancel();panel=true;box.removeAllViews();
        LinearLayout list=new LinearLayout(this);list.setOrientation(LinearLayout.VERTICAL);
        GradientDrawable bg=new GradientDrawable();bg.setColor(0xfff8f5ff);bg.setCornerRadius(dp(20));
        list.setBackground(bg);list.setPadding(dp(6),dp(5),dp(6),dp(5));
        String[] names={"比心","喂饭团","抱橘猫","听歌","读星图","喝热饮",
            pet.asleep?"叫醒她":"睡觉",pet.compact?"展开":"收成头像","返回","关闭悬浮",pet.pinned?"解除保持":"保持动作","随机动作"};
        LinearLayout row=null;
        for(int i=0;i<names.length;i++){
            if(i%2==0){row=new LinearLayout(this);list.addView(row,new LinearLayout.LayoutParams(-1,0,1));}
            int action=i;
            TextView b=new TextView(this);b.setText(names[i]);b.setGravity(Gravity.CENTER);
            b.setTextSize(15);b.setTextColor(i==9?0xffbd4665:0xff533680);
            b.setBackgroundResource(android.R.drawable.list_selector_background);
            b.setOnClickListener(v->{
                if(action==9){end();return;}
                closeMenu();
                if(action==8)return;
                if(action==7){pet.compact(!pet.compact);return;}
                if(pet.compact)pet.compact(false);
                if(action==10){if(pet.day<0)pet.daily(pet.lastDaily());pet.pin();return;}
                if(action==11){pet.special(new java.util.Random().nextInt(12),true);return;}
                if(action<2)pet.react(action==0?0:3);
                else if(action<4)pet.daily(action==2?3:2);
                else if(action<6)pet.daily(action-4);
                else pet.sleep(!pet.asleep);
            });
            row.addView(b,new LinearLayout.LayoutParams(0,-1,1));
        }
        box.addView(list,new FrameLayout.LayoutParams(-1,-1));changed();
        main.postDelayed(hideMenu,10000);
    }
}
