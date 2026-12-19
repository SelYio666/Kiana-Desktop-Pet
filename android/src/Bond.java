package io.github.selyio666.kianapet;

import android.content.SharedPreferences;

/** The activity and overlay share a single local progress record. */
final class Bond {
    static final int[] MARKS={0,5,15,30,60,100,155,225,310,420};
    static final String[] TITLES={"初次见面","渐渐熟悉","值得信赖","最好的搭档","永远的陪伴","星月同行","默契满分","心意相通","并肩逐光","星海挚友"};
    static final String[] REWARDS={"互动爱心","专属问候","双倍爱心","紫晶星光","星光与爱心","薄荷星光","晚霞爱心","流星雨","金色星光","彩虹星愿"};
    static final int MAX=420;
    private final SharedPreferences prefs;
    Bond(SharedPreferences prefs){this.prefs=prefs;}
    boolean enabled(){return prefs.getBoolean("bond",true);}
    int points(){return Math.max(0,Math.min(MAX,prefs.getInt("bondPoints",0)));}
    int level(){
        int level=0;
        while(level+1<MARKS.length && points()>=MARKS[level+1])level++;
        return level;
    }
    String mood(){
        if(!enabled())return "成长已暂停";
        long age=System.currentTimeMillis()-prefs.getLong("moodTime",0);
        return age>=0 && age<45000?prefs.getString("mood","自在"):"自在";
    }
    boolean contact(String feeling){
        if(!enabled())return false;
        long now=System.currentTimeMillis();
        long age=now-prefs.getLong("lastPoint",0);
        SharedPreferences.Editor edit=prefs.edit().putString("mood",feeling).putLong("moodTime",now);
        int before=level();
        String day=Life.today();
        int count=day.equals(prefs.getString("quotaDay",""))?prefs.getInt("quota",0):0;
        edit.putInt("contacts",prefs.getInt("contacts",0)+1);
        if(points()<MAX && count<12 && (age>=20000 || age<0))
            edit.putString("quotaDay",day).putInt("quota",count+1)
                .putInt("bondPoints",points()+1).putLong("lastPoint",now);
        edit.apply();
        return level()>before;
    }
}
