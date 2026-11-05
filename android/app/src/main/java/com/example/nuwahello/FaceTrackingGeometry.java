package com.example.nuwahello;

import com.google.gson.JsonElement;
import com.google.gson.JsonObject;
import com.google.gson.JsonParser;

/** Camera coordinates: top-left origin, 640x480. No Android dependency. */
public final class FaceTrackingGeometry {
    public static final float WIDTH = 640, HEIGHT = 480;
    public final float x, y, width, height;

    private FaceTrackingGeometry(float x,float y,float width,float height) {
        this.x=x; this.y=y; this.width=width; this.height=height;
    }

    /** Null means no usable face, including the camera's explicit no-face frame. */
    public static FaceTrackingGeometry parse(String json) {
        if(json==null || json.trim().isEmpty()) return null;
        try {
            JsonElement element=new JsonParser().parse(json);
            if(!element.isJsonObject()) return null;
            JsonObject data=element.getAsJsonObject();
            float x=data.get("x").getAsFloat(), y=data.get("y").getAsFloat();
            float w=data.get("width").getAsFloat(), h=data.get("height").getAsFloat();
            if(!Float.isFinite(x) || !Float.isFinite(y) || !Float.isFinite(w) || !Float.isFinite(h)
                || x<0 || y<0 || w<=0 || h<=0 || x+w>WIDTH || y+h>HEIGHT) return null;
            return new FaceTrackingGeometry(x,y,w,h);
        } catch(RuntimeException error) { return null; }
    }

    /** Android Canvas uses y down: keep y, mirror x, scale both axes equally. */
    public float[] map(float areaWidth,float areaHeight) {
        float scale=Math.min(areaWidth/WIDTH,areaHeight/HEIGHT);
        float offsetX=(areaWidth-WIDTH*scale)/2, offsetY=(areaHeight-HEIGHT*scale)/2;
        return new float[]{offsetX+(WIDTH-x-width)*scale,offsetY+y*scale,
            offsetX+(WIDTH-x)*scale,offsetY+(y+height)*scale};
    }
}
