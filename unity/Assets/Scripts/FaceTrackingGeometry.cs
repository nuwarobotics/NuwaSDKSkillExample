using System.Globalization;
using UnityEngine;

public static class FaceTrackingGeometry
{
    public static readonly Vector2 CameraSize = new Vector2(640,480);

    public static bool TryParse(Nuwa.TrackData data,out Rect face)
    {
        face=default;
        if(!Number(data.x,out float x) || !Number(data.y,out float y) ||
            !Number(data.width,out float w) || !Number(data.height,out float h) ||
            x<0 || y<0 || w<=0 || h<=0 || x+w>640 || y+h>480) return false;
        face=new Rect(x,y,w,h); return true;
    }

    static bool Number(string value,out float number)
    {
        return float.TryParse(value,NumberStyles.Float,CultureInfo.InvariantCulture,out number)
            && !float.IsNaN(number) && !float.IsInfinity(number);
    }

    // UI origin is bottom-left, y up; the camera origin is top-left, y down.
    public static Rect Map(Rect face,Vector2 area)
    {
        float scale=Mathf.Min(area.x/640f,area.y/480f);
        Vector2 offset=(area-CameraSize*scale)/2;
        return new Rect(offset.x+(640-face.xMax)*scale,
            offset.y+(480-face.yMax)*scale,face.width*scale,face.height*scale);
    }
}
