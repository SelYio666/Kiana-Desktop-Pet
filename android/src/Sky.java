package io.github.selyio666.kianapet;

import android.content.Context;
import android.graphics.*;
import android.view.View;
import java.util.Random;

final class Sky extends View {
    private final Paint p=new Paint(Paint.ANTI_ALIAS_FLAG);
    Sky(Context c){super(c);}
    private void star(Canvas c,float x,float y,float r,int color){
        Path path=new Path();
        for(int j=0;j<8;j++){
            float a=(float)(j*Math.PI/4),d=(j%2==0?1:.25f)*r;
            float xx=x+(float)Math.sin(a)*d*.75f, yy=y+(float)Math.cos(a)*d;
            if(j==0)path.moveTo(xx,yy);else path.lineTo(xx,yy);
        }
        path.close();p.setColor(color);c.drawPath(path,p);
    }
    protected void onDraw(Canvas c){
        float w=getWidth(),h=getHeight(),d=Math.min(w,h);
        p.setShader(new LinearGradient(0,0,w*.35f,h,new int[]{0xff282452,0xff6655a8,0xffbca7ec},null,Shader.TileMode.CLAMP));
        c.drawRect(0,0,w,h,p);
        p.setShader(new RadialGradient(w*.5f,h*.53f,d*.48f,0x99eee3ff,0x00e6dcff,Shader.TileMode.CLAMP));
        c.drawRect(0,0,w,h,p);p.setShader(null);
        Random rand=new Random(193);
        for(int i=0;i<93;i++){
            p.setColor(Color.argb(70+rand.nextInt(168),243,236,255));
            c.drawCircle(rand.nextFloat()*w,rand.nextFloat()*h,d*(.0009f+.0019f*rand.nextFloat()),p);
        }
        float r=d*.076f;
        Path moon=new Path(),cut=new Path();
        moon.addCircle(w*.16f,h*.34f,r,Path.Direction.CW);
        cut.addCircle(w*.16f+r*.45f,h*.34f-r*.23f,r*.89f,Path.Direction.CW);
        moon.op(cut,Path.Op.DIFFERENCE);
        p.setColor(0xfff9ecbf);c.drawPath(moon,p);
        star(c,w*.207f,h*.31f,r*.25f,0xfffceec9);
        star(c,w*.82f,h*.39f,d*.038f,0xfffff2cf);
        star(c,w*.88f,h*.45f,d*.017f,Color.WHITE);
        star(c,w*.24f,h*.59f,d*.02f,Color.WHITE);
        p.setStyle(Paint.Style.STROKE);p.setStrokeWidth(d*.0022f);
        p.setColor(0x49ede8ff);c.save();c.rotate(-16,w/2,h*.61f);
        c.drawOval(w*.07f,h*.48f,w*.93f,h*.74f,p);
        p.setStyle(Paint.Style.FILL);
        star(c,w*.928f,h*.63f,d*.033f,Color.WHITE);
        star(c,w*.09f,h*.57f,d*.026f,0xffffedbb);c.restore();
        p.setShader(new RadialGradient(w*.5f,h*.886f,w*.33f,0x88362b66,0x00362b66,Shader.TileMode.CLAMP));
        c.save();c.scale(1f,.145f,w*.5f,h*.886f);
        c.drawCircle(w*.5f,h*.886f,w*.33f,p);c.restore();p.setShader(null);
    }
}
