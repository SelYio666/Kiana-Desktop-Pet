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
        main.removeCallbacks(hideMenu);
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
        int base=dp(prefs.getInt("size",142));
        int width=pet.form==0?(int)(base*.90f):pet.form==1?(int)(base*.98f):(int)(base*1.32f);
        int height=pet.form==0?base:pet.form==1?(int)(base*1.60f):(int)(base*.91f);
        if(pet.compact)width=height=dp(54);
        if(panel){width=dp(238);height=dp(250);}
        lp.width=Math.min(width,w);lp.height=Math.min(height,Math.max(dp(90),h-dp(72)));
        maxX=Math.max(0,w-lp.width);maxY=Math.max(0,h-dp(76)-lp.height);
        lp.x=Math.round(posX*maxX);lp.y=Math.round(posY*maxY);
        lp.alpha=panel?1f:prefs.getInt("opacity",100)*.01f;
    }
    private void layout(){
        if(attached)try{wm.updateViewLayout(box,lp);}catch(RuntimeException e){fail(e);}
    }
    void resetPosition(){posX=.96f;posY=.82f;changed();}
    public void changed(){size();layout();}
    public void onConfigurationChanged(Configuration config){
        super.onConfigurationChanged(config);dragging=false;changed();
    }
    public void say(String text){} // No system toasts during normal interactions.
    public void drag(float dx,float dy,boolean finish){
        if(!attached || panel)return;
        if(!dragging){originX=lp.x;originY=lp.y;dragging=true;}
        lp.x=Math.max(0,Math.min(maxX,originX+Math.round(dx)));
        lp.y=Math.max(0,Math.min(maxY,originY+Math.round(dy)));
        if(finish){
            dragging=false;
            if(maxX>0)posX=(float)lp.x/maxX;
            if(maxY>0)posY=(float)lp.y/maxY;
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
        panel=true;box.removeAllViews();
        LinearLayout list=new LinearLayout(this);list.setOrientation(LinearLayout.VERTICAL);
        GradientDrawable bg=new GradientDrawable();bg.setColor(0xfff8f5ff);bg.setCornerRadius(dp(20));
        list.setBackground(bg);list.setPadding(dp(6),dp(5),dp(6),dp(5));
        String[] names={"比心","喂饭团","抱橘猫","听歌","读星图","喝热饮",
            pet.asleep?"叫醒她":"睡觉",pet.compact?"展开":"收成头像","返回","关闭悬浮"};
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
