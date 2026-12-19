package io.github.selyio666.kianapet;

import android.content.*;
import android.os.BatteryManager;
import java.text.SimpleDateFormat;
import java.util.*;
import android.graphics.*;

final class Life {
    static final String[] KEYS={"yawn","stretch","stomp","twirl","cry","peek","music","pillow","wave","hair","sit","fly"};
    static final String[] NAMES={"揉眼哈欠","伸懒腰","跺跺脚","开心转圈","擦眼泪","探头","听歌摇头","抱枕入睡","欢迎挥手","整理头发","坐下晃腿","追蝴蝶"};
    static final String[] WORDS={"哈啊……眼睛快睁不开了。","睡饱了，出发！","哼，快来哄哄我！","好耶！我们又近了一步。","下次一定会赢的。","找到我啦！","分你一边耳机。","晚安，舰长。","舰长，欢迎回来！","头发又被风吹乱啦。","陪我坐一会儿吧。","看！一只金色的蝴蝶。"};
    static final String[] FALL={"guess-7","wave","reactions-6","guess-4","guess-7","reactions-1","daily-2","sleep","wave","base","daily-0","guess-6"};
    static final String[] WEAR={"终焉原装","猫耳日常","兔兔睡衣","圣芙蕾雅校服","冬日毛衣","夏日休闲"};
    static final String[] GIFTS={"饭团","奶茶","玩偶","鲜花"};
    static String today(){return stamp(new Date());}
    static String stamp(Date d){return new SimpleDateFormat("yyyyMMdd",Locale.US).format(d);}
    static int hour(){return Calendar.getInstance().get(Calendar.HOUR_OF_DAY);}
    static boolean night(){return hour()>=23||hour()<6;}
    static int outfit(SharedPreferences p){
        return night()&&p.getBoolean("pajamas",false)?2:p.getInt("wear",0);
    }
    static void count(SharedPreferences p,String key){
        if(p.getBoolean("bond",true))p.edit().putInt(key,p.getInt(key,0)+1).apply();
    }
    static void remember(SharedPreferences p,int index){
        if(p.getBoolean("bond",true))p.edit().putInt("seen",p.getInt("seen",0)|(1<<index)).apply();
    }
    static void visit(PetView v){
        SharedPreferences p=v.prefs;
        if(!v.bond.enabled())return;
        Set<String> dates=new HashSet<>(p.getStringSet("days",Collections.<String>emptySet()));
        String day=today();
        if(!dates.add(day))return;
        boolean away=System.currentTimeMillis()-p.getLong("visit",System.currentTimeMillis())>3*86400000L;
        p.edit().putStringSet("days",dates).putLong("visit",System.currentTimeMillis()).apply();
        if(!p.getBoolean("routine",true)||v.compact||v.asleep||v.pinned)return;
        String date=day.substring(4);
        boolean birthday=date.equals(p.getString("birthday",""));
        boolean holiday=Arrays.asList("0101","0214","1001","1225","1231").contains(date);
        v.special(birthday||holiday?3:night()?7:8,false);
        v.host.say(birthday?"生日快乐！今天的星光都送给你！":holiday?"节日快乐，舰长！":away?"好久不见，想你啦！":night()?"夜深了，早点睡吧。":hour()<10?"早安，今天也一起加油！":"舰长，欢迎回来！");
    }
    static String routine(int h){
        if(h<6||h>=23)return "夜深了，抱着星星入睡。";
        if(h<10)return "早安，一起伸伸懒腰。";
        if(h>=11&&h<14)return "别忘了吃午饭哦！";
        if(h<18)return "下午茶时间，听听歌吧。";
        return "晚上好，陪我和小猫玩吧。";
    }
    static int battery(Context c){
        Intent b=c.registerReceiver(null,new IntentFilter(Intent.ACTION_BATTERY_CHANGED));
        if(b==null)return 0;
        if(b.getIntExtra(BatteryManager.EXTRA_PLUGGED,0)>0)return 1;
        return b.getIntExtra(BatteryManager.EXTRA_LEVEL,100)*100/Math.max(1,b.getIntExtra(BatteryManager.EXTRA_SCALE,100))<=20?-1:0;
    }
    static void timer(SharedPreferences p,String key,int minutes){
        p.edit().putLong(key,minutes==0?0:System.currentTimeMillis()+minutes*60000L).apply();
    }
    static String left(SharedPreferences p,String key){
        long due=p.getLong(key,0);
        if(due==0)return "未开启";
        long seconds=Math.max(0,(due-System.currentTimeMillis()+999)/1000);
        return String.format(Locale.US,"%02d:%02d",seconds/60,seconds%60);
    }
    static String report(SharedPreferences p){
        List<String> ds=new ArrayList<>(p.getStringSet("days",Collections.<String>emptySet()));
        Collections.sort(ds);int n=ds.size(),pat=p.getInt("pats",0),gift=p.getInt("gifts",0),a=p.getInt("contacts",0);
        Calendar cal=Calendar.getInstance();
        int month=cal.get(Calendar.MONTH)+1;
        StringBuilder s=new StringBuilder("相伴 "+n+" 天    互动 "+a+" 次\n摸头 "+pat+" 次    送礼 "+gift+" 次\n\n");
        s.append(cal.get(Calendar.YEAR)+" 年 "+month+" 月   ● 已相伴\n日  一  二  三  四  五  六\n");
        cal.set(Calendar.DAY_OF_MONTH,1);int off=cal.get(Calendar.DAY_OF_WEEK)-1;
        for(int i=0;i<off;i++)s.append("    ");
        for(int i=1;i<=cal.getActualMaximum(Calendar.DAY_OF_MONTH);i++){
            cal.set(Calendar.DAY_OF_MONTH,i);
            s.append(ds.contains(stamp(cal.getTime()))?" ●  ":String.format(Locale.US,"%2d  ",i));
            if((i+off)%7==0)s.append("\n");
        }
        String[] awards={"初次相遇","百次摸头","相伴三十天","十份心意","集齐十二段回忆"};
        boolean[] got={n>0,pat>=100,n>=30,gift>=10,(p.getInt("seen",0)&4095)==4095};
        s.append("\n\n成就");
        for(int i=0;i<got.length;i++)s.append("\n"+(got[i]?"★  "+awards[i]:"☆  ？？？"));
        return s.toString();
    }
    static Bitmap step(Context c,int form,int phase){
        String key="walk"+form+phase;
        Bitmap cached=PetView.pictures.get(key);
        if(cached!=null)return cached;
        Bitmap sheet=PetView.picture(c,"walk");
        int lefts[]=form==0?new int[]{0,328,623,953}:new int[]{0,334,641,948};
        int widths[]=form==0?new int[]{326,277,325,288}:new int[]{380,296,350,301};
        int top=form==0?802:18,h=form==0?446:578,w=widths[phase];
        int[] px=new int[w*h];
        sheet.getPixels(px,0,w,lefts[phase],top,w,h);
        int width=form==0?340:384;
        for(int i=0;i<px.length;i++){
            int a=px[i]>>>24,x=i%w,y=i/w;
            if(a<57||form==1&&((phase==0&&x>319&&y<480)||(phase==2&&x>302&&y<466)
                ||(phase==1&&x<46&&y>497)||(phase==3&&x<42&&y>494)))px[i]=0;
        }
        Bitmap out=Bitmap.createBitmap(width,h,Bitmap.Config.ARGB_8888);
        out.setPixels(px,0,w,(width-w)/2,0,w,h);
        PetView.pictures.put(key,out);return out;
    }
    // Atlas regions have slightly different gutters in the two rows.
    static Bitmap costume(Context c,int form,int id){
        String key="wear"+form+"-"+id;
        Bitmap cached=PetView.pictures.get(key);
        if(cached!=null)return cached;
        int[] bounds={20,336,632,920,1213,1520};
        int l=bounds[id-1],r=bounds[id],top=form==0?552:0;
        int bottom=form==0?1024:form==1?542:226;
        java.io.File atlas=new java.io.File(Archive.folder(c),"wardrobe.png");
        try(java.io.InputStream stream=atlas.isFile()?new java.io.FileInputStream(atlas):c.getAssets().open("wardrobe.png")){
            BitmapRegionDecoder d=BitmapRegionDecoder.newInstance(stream,false);
            Bitmap tile=d.decodeRegion(new Rect(l,top,r,bottom),null);
            d.recycle();
            int w=tile.getWidth(),h=tile.getHeight();
            int[] px=new int[w*h];tile.getPixels(px,0,w,0,0,w,h);
            for(int i=0;i<px.length;i++){
                int alpha=px[i]>>>24;
                px[i]=alpha<58?0:(px[i]&0xffffff)|(Math.min(255,(alpha-58)*255/175)<<24);
            }
            Bitmap out=Bitmap.createBitmap(px,w,h,Bitmap.Config.ARGB_8888);
            tile.recycle();PetView.pictures.put(key,out);return out;
        }catch(Exception ignored){return PetView.picture(c,PetView.TYPES[form]+"-base");}
    }
}
