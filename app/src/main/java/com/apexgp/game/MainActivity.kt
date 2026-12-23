package com.apexgp.game

import android.app.Activity
import android.os.Bundle
import android.graphics.Canvas
import android.graphics.Color
import android.graphics.Paint
import android.graphics.RectF
import android.view.MotionEvent
import android.view.View
import kotlin.math.*

class MainActivity : Activity() {
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        window.decorView.systemUiVisibility = (View.SYSTEM_UI_FLAG_FULLSCREEN or View.SYSTEM_UI_FLAG_HIDE_NAVIGATION or View.SYSTEM_UI_FLAG_IMMERSIVE_STICKY)
        setContentView(RaceView(this))
    }
}

private class RaceView(context: android.content.Context) : View(context) {
    private val p = Paint(Paint.ANTI_ALIAS_FLAG)
    private var speed = 0f
    private var steer = 0f
    private var throttle = false
    private var brake = false
    private var last = System.nanoTime()
    private var elapsed = 0f
    private var trackPos = 0f

    override fun onDraw(c: Canvas) {
        super.onDraw(c)
        val now=System.nanoTime()
        val dt = ((now-last)/1e9).toFloat().coerceIn(0f,0.05f); last=now
        speed = (speed + (if(throttle) 34f else -13f)*dt - (if(brake) 65f*dt else 0f)).coerceIn(0f,310f)
        trackPos += speed/3.6f*dt
        elapsed += dt
        val w=width.toFloat(); val h=height.toFloat()
        c.drawColor(Color.rgb(32,105,62))
        val cx=w*.5f; val cy=h*.48f; val rx=w*.34f; val ry=h*.34f
        p.color=Color.rgb(72,75,78); c.drawOval(RectF(cx-rx,cy-ry,cx+rx,cy+ry),p)
        p.color=Color.WHITE; p.style=Paint.Style.STROKE; p.strokeWidth=5f
        c.drawOval(RectF(cx-rx+30,cy-ry+30,cx+rx-30,cy+ry-30),p)
        p.style=Paint.Style.FILL
        p.color=Color.rgb(45,48,50); c.drawOval(RectF(cx-rx+62,cy-ry+62,cx+rx-62,cy+ry-62),p)
        p.color=Color.rgb(20,130,67); c.drawOval(RectF(cx-rx+110,cy-ry+110,cx+rx-110,cy+ry-110),p)
        val t=(trackPos/150f)%(2*PI.toFloat())
        val carX=cx+cos(t)*((rx+rx-62)/2f)+sin(t)*steer*16f
        val carY=cy+sin(t)*((ry+ry-62)/2f)+cos(t)*steer*16f
        c.save(); c.rotate(t*180/PI.toFloat()+90f,carX,carY)
        p.color=Color.rgb(225,25,45); c.drawRoundRect(RectF(carX-13,carY-25,carX+13,carY+25),6f,6f,p)
        p.color=Color.WHITE; c.drawRect(carX-9,carY-8,carX+9,carY+5,p); c.restore()
        p.color=Color.WHITE; p.textSize=26f; p.typeface=android.graphics.Typeface.create("sans-serif",1)
        c.drawText("APEX GP  |  F3 ROOKIE",24f,38f,p)
        p.textSize=20f; c.drawText("RACE IN PROGRESS",24f,70f,p)
        c.drawText(String.format("TIME  %02d:%05.2f",(elapsed/60).toInt(),elapsed%60),24f,100f,p)
        p.textSize=38f; c.drawText("${speed.toInt()} km/h",w-230f,52f,p)
        drawButton(c,RectF(24f,h-100f,125f,h-20f),"◀")
        drawButton(c,RectF(140f,h-100f,241f,h-20f),"▶")
        drawButton(c,RectF(w-230f,h-110f,w-115f,h-20f),"BRAKE")
        drawButton(c,RectF(w-110f,h-110f,w-20f,h-20f),"GO")
        p.textSize=15f; c.drawText("Touch controls  •  Prototype build 0.1",w*.38f,h-18f,p)
        postInvalidateOnAnimation()
    }
    private fun drawButton(c:Canvas,r:RectF,label:String){p.color=Color.argb(190,10,15,25);c.drawRoundRect(r,14f,14f,p);p.color=Color.WHITE;p.textSize=if(label.length>2)18f else 36f;c.drawText(label,r.centerX()-p.measureText(label)/2,r.centerY()+p.textSize/3,p)}
    override fun onTouchEvent(e:MotionEvent):Boolean{
        val x=e.x; val y=e.y; val h=height.toFloat(); val w=width.toFloat()
        if(e.action==MotionEvent.ACTION_UP){steer=0f;throttle=false;brake=false;return true}
        if(e.action==MotionEvent.ACTION_DOWN||e.action==MotionEvent.ACTION_MOVE){
            steer=if(x<130f)-1f else if(x<255f)1f else 0f
            throttle=x>w-110f && y>h-120f
            brake=x>w-245f && x<w-110f && y>h-120f
            return true
        }
        return true
    }
}
