package com.example.nuwahello;

import android.content.Context;
import android.graphics.Canvas;
import android.graphics.Color;
import android.graphics.Paint;
import android.view.View;
import java.util.Collections;
import java.util.List;

public final class FaceTrackingView extends View {
    private final Paint paint=new Paint(Paint.ANTI_ALIAS_FLAG);
    private List<FaceTrackingGeometry> faces=Collections.emptyList();

    public FaceTrackingView(Context context) { super(context); }
    public void setFaces(List<FaceTrackingGeometry> value) { faces=value; invalidate(); }

    @Override protected void onDraw(Canvas canvas) {
        super.onDraw(canvas);
        canvas.drawColor(Color.rgb(16,26,44));
        float scale=Math.min(getWidth()/640f,getHeight()/480f);
        float ox=(getWidth()-640*scale)/2, oy=(getHeight()-480*scale)/2;
        paint.setStyle(Paint.Style.STROKE); paint.setStrokeWidth(1);
        paint.setColor(Color.rgb(49,68,91));
        for(int x=0;x<=640;x+=80) canvas.drawLine(ox+x*scale,oy,ox+x*scale,oy+480*scale,paint);
        for(int y=0;y<=480;y+=80) canvas.drawLine(ox,oy+y*scale,ox+640*scale,oy+y*scale,paint);
        paint.setColor(Color.rgb(70,227,177)); paint.setStrokeWidth(3*getResources().getDisplayMetrics().density);
        for(FaceTrackingGeometry face:faces) {
            float[] box=face.map(getWidth(),getHeight());
            canvas.drawRoundRect(box[0],box[1],box[2],box[3],8,8,paint);
            float cx=(box[0]+box[2])/2, cy=(box[1]+box[3])/2;
            canvas.drawLine(cx-8,cy,cx+8,cy,paint); canvas.drawLine(cx,cy-8,cx,cy+8,paint);
        }
        paint.setStyle(Paint.Style.FILL); paint.setTextSize(15*getResources().getDisplayMetrics().scaledDensity);
        paint.setColor(Color.rgb(189,206,225));
        canvas.drawText(getResources().getString(R.string.view_caption),ox+12,oy+25,paint);
        if(faces.isEmpty()) canvas.drawText(getResources().getString(R.string.view_no_face),ox+12,oy+52,paint);
    }
}
