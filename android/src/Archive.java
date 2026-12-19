package io.github.selyio666.kianapet;

import android.content.*;
import android.graphics.*;
import android.graphics.drawable.AnimatedImageDrawable;
import android.net.Uri;
import org.json.JSONObject;
import java.io.*;
import java.util.*;
import java.util.zip.*;

final class Archive {
    static File folder(Context c){return new File(c.getFilesDir(),"moves");}
    static int installed(Context c){
        int n=0;
        for(String key:Life.KEYS)for(String form:PetView.TYPES)if(has(c,form+"-"+key+".webp"))n++;
        return n;
    }
    static boolean has(Context c,String name){
        if(new File(folder(c),name).isFile())return true;
        try(InputStream in=c.getAssets().open(name)){return true;}
        catch(IOException ex){return false;}
    }
    static final String[] NUM={"bondPoints","contacts","pats","gifts","seen","wear","form","quota","rpsLoss"};
    static final int[] MAX={420,100000000,100000000,100000000,4095,5,2,12,1000};
    static void save(Context c,Uri u)throws Exception{
        SharedPreferences p=c.getSharedPreferences("pet",0);
        JSONObject j=new JSONObject().put("version",1);
        for(String k:NUM)j.put(k,p.getInt(k,0));
        j.put("days",new org.json.JSONArray(p.getStringSet("days",Collections.<String>emptySet())));
        for(String k:new String[]{"birthday","quotaDay"})j.put(k,p.getString(k,""));
        j.put("lastPoint",p.getLong("lastPoint",0));
        try(OutputStream out=c.getContentResolver().openOutputStream(u,"wt")){out.write(j.toString(2).getBytes("UTF-8"));}
    }
    static void copy(InputStream in,OutputStream out,int limit)throws IOException{
        byte[] b=new byte[16384];int n;
        while((n=in.read(b))!=-1){if((limit-=n)<0)throw new IOException();out.write(b,0,n);}
    }
    static void restore(Context c,Uri u)throws Exception{
        ByteArrayOutputStream buffer=new ByteArrayOutputStream();
        try(InputStream in=c.getContentResolver().openInputStream(u)){copy(in,buffer,262144);}
        JSONObject j=new JSONObject(buffer.toString("UTF-8"));
        if(j.getInt("version")!=1)throw new IOException();
        SharedPreferences.Editor e=c.getSharedPreferences("pet",0).edit();
        for(int i=0;i<NUM.length;i++){
            int v=j.getInt(NUM[i]);if(v<0||v>MAX[i])throw new IOException();e.putInt(NUM[i],v);
        }
        Set<String> ds=new HashSet<>();
        org.json.JSONArray dates=j.getJSONArray("days");
        for(int i=0;i<dates.length();i++){
            String d=dates.getString(i);if(!d.matches("[0-9]{8}"))throw new IOException();ds.add(d);
        }
        String birthday=j.optString("birthday"),quota=j.optString("quotaDay");
        if(!birthday.matches("([0-9]{4})?")||!quota.matches("([0-9]{8})?"))throw new IOException();
        e.putStringSet("days",ds).putString("birthday",birthday).putString("quotaDay",quota)
         .putLong("lastPoint",Math.min(System.currentTimeMillis(),Math.max(0,j.optLong("lastPoint"))))
         .remove("moodTime").remove("pinned").apply();
    }
    static int install(Context c,Uri u)throws Exception{
        Set<String> valid=new HashSet<>();
        for(String key:Life.KEYS)for(String form:PetView.TYPES)valid.add(form+"-"+key+".webp");
        valid.add("wardrobe.png");
        File folder=folder(c);folder.mkdirs();
        File tmp=new File(c.getCacheDir(),"pack-"+System.nanoTime());
        if(!tmp.mkdir())throw new IOException();
        try{
            try(ZipInputStream in=new ZipInputStream(c.getContentResolver().openInputStream(u))){
                ZipEntry z;
                while((z=in.getNextEntry())!=null){
                    String name=z.getName();
                    if(!valid.remove(name))throw new IOException();
                    File f=new File(tmp,name);
                    try(OutputStream out=new FileOutputStream(f)){copy(in,out,6000000);}
                    BitmapFactory.Options opts=new BitmapFactory.Options();opts.inJustDecodeBounds=true;
                    BitmapFactory.decodeFile(f.toString(),opts);
                    if(name.equals("wardrobe.png")){
                        if(!"image/png".equals(opts.outMimeType)||opts.outWidth!=1536||opts.outHeight!=1024)throw new IOException();
                        continue;
                    }
                    if(!"image/webp".equals(opts.outMimeType)||opts.outWidth<1||opts.outWidth>1024||opts.outHeight<1||opts.outHeight>1024)throw new IOException();
                    if(!(ImageDecoder.decodeDrawable(ImageDecoder.createSource(f)) instanceof AnimatedImageDrawable))throw new IOException();
                }
            }
            File[] files=tmp.listFiles();if(files==null||files.length==0)throw new IOException();
            for(File f:files)if(!f.renameTo(new File(folder,f.getName())))throw new IOException();
            PetView.pictures.evictAll();return files.length;
        }finally{
            File[] files=tmp.listFiles();if(files!=null)for(File f:files)f.delete();tmp.delete();
        }
    }
}
