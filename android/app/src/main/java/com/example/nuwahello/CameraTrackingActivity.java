package com.example.nuwahello;

import android.content.res.Resources;
import android.graphics.Color;
import android.os.Bundle;
import android.os.Handler;
import android.os.Looper;
import android.os.SystemClock;
import android.util.Log;
import android.view.Gravity;
import android.view.WindowManager;
import android.widget.Button;
import android.widget.LinearLayout;
import android.widget.TextView;
import androidx.appcompat.app.AppCompatActivity;
import com.nuwarobotics.service.camera.common.Constants;
import com.nuwarobotics.service.camera.sdk.CameraSDK;
import com.nuwarobotics.service.camera.sdk.OutputData;
import java.util.ArrayList;
import java.util.Collections;
import java.util.List;
import java.util.Locale;
import java.util.Map;

/** Camera service only: no face registration, preview, movement or robot actuator calls. */
public class CameraTrackingActivity extends AppCompatActivity {
    private final Handler main=new Handler(Looper.getMainLooper());
    private Resources englishRes;
    private CameraSDK camera;
    private FaceTrackingView trackingView;
    private TextView status, metrics;
    private Button start, stop;
    private boolean foreground, active, firstResume=true;
    private long generation, startedAt, lastFrameAt, rateStart;
    private int frames, rateFrames, faceCount;
    private float fps;

    @Override public void onCreate(Bundle state) {
        super.onCreate(state);
        englishRes=Msg.resourcesFor(this,Locale.ENGLISH);
        getWindow().addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON);
        LinearLayout root=new LinearLayout(this); root.setOrientation(LinearLayout.VERTICAL);
        root.setPadding(dp(20),dp(8),dp(20),dp(8)); root.setBackgroundColor(Color.rgb(242,246,251));
        TextView title=text(getString(R.string.camera_title),24); root.addView(title);
        status=text(getString(R.string.camera_idle),18); root.addView(status);
        trackingView=new FaceTrackingView(this);
        root.addView(trackingView,new LinearLayout.LayoutParams(-1,0,1));
        metrics=text(getString(R.string.camera_hint),14); root.addView(metrics);
        LinearLayout buttons=new LinearLayout(this); buttons.setGravity(Gravity.CENTER_VERTICAL);
        start=button(getString(R.string.btn_track_start),this::startTracking); stop=button(getString(R.string.btn_track_stop),()->stopTracking(t(R.string.camera_stopped)));
        Button back=button(getString(R.string.btn_back),()-> { stopTracking(t(R.string.camera_back)); finish(); });
        for(Button button:new Button[]{start,stop,back}) buttons.addView(button,new LinearLayout.LayoutParams(0,dp(48),1));
        root.addView(buttons); setContentView(root);
        renderButtons();
    }
    private Msg t(int id,Object... args) { return Msg.t(this,englishRes,id,args); }
    private int dp(int n) { return Math.round(n*getResources().getDisplayMetrics().density); }
    private TextView text(String label,int size) {
        TextView view=new TextView(this); view.setText(label); view.setTextSize(size);
        view.setTextColor(Color.rgb(25,42,70)); view.setPadding(0,dp(3),0,dp(3)); return view;
    }
    private Button button(String label,Runnable action) {
        Button button=new Button(this); button.setText(label); button.setOnClickListener(v->action.run()); return button;
    }
    private void renderButtons() { start.setEnabled(foreground && !active); stop.setEnabled(active); }
    private boolean accepts(long token) { return foreground && active && token==generation; }

    private void startTracking() {
        if(!foreground || active) return;
        // A new callback per registration makes delayed callbacks from old sessions harmless.
        final long token=++generation;
        active=true; frames=rateFrames=faceCount=0; fps=0;
        startedAt=rateStart=SystemClock.elapsedRealtime(); lastFrameAt=0;
        status.setText(R.string.camera_connecting); renderButtons();
        try {
            camera=new CameraSDK(this);
            camera.register(new CameraSDK.CameraSDKCallback() {
                @Override public void onConnected(boolean connected) { main.post(()-> {
                    if(!accepts(token)) return;
                    Log.i("NUWA_CAMERA","connected="+connected+" session="+token);
                    if(!connected) { stopTracking(t(R.string.camera_not_connected)); return; }
                    status.setText(R.string.camera_connected_waiting);
                }); }
                @Override public void onOutput(Map<Integer,OutputData> outputs) {
                    if(outputs==null) return;
                    List<FaceTrackingGeometry> faces=new ArrayList<>(); boolean sawTracking=false;
                    for(OutputData data:outputs.values()) {
                        if(data==null || data.id!=Constants.FACE_TRACK) continue;
                        sawTracking=true;
                        FaceTrackingGeometry face=FaceTrackingGeometry.parse(data.data);
                        if(face!=null) faces.add(face);
                    }
                    if(sawTracking) main.post(()->receiveFrame(token,faces));
                }
                @Override public void onPictureTaken(String path) { /* Required by interface; unused. */ }
            },Constants.FACE_TRACK,getPackageName());
            Log.i("NUWA_CAMERA","start session="+token+" type=FACE_TRACK");
        } catch(RuntimeException error) {
            Log.e("NUWA_CAMERA","start failed",error);
            stopTracking(t(R.string.camera_start_failed,error.getClass().getSimpleName()));
        }
    }
    private void receiveFrame(long token,List<FaceTrackingGeometry> faces) {
        if(!accepts(token)) return;
        long now=SystemClock.elapsedRealtime();
        lastFrameAt=now; frames++; rateFrames++; faceCount=faces.size();
        if(now-rateStart>=1000) { fps=rateFrames*1000f/(now-rateStart); rateStart=now; rateFrames=0; }
        trackingView.setFaces(faces); // Includes null/no-face frames: clears old boxes immediately.
        status.setText(faces.isEmpty()?getString(R.string.camera_tracking_none):getResources().getQuantityString(R.plurals.camera_tracking_faces,faces.size(),faces.size()));
        String coordinates=faces.isEmpty()?getString(R.string.camera_no_face):String.format(Locale.US,"x=%.0f  y=%.0f  w=%.0f  h=%.0f",
            faces.get(0).x,faces.get(0).y,faces.get(0).width,faces.get(0).height);
        metrics.setText(getString(R.string.camera_metrics,frames,fps,coordinates));
        if(frames==1 || rateFrames==0) Log.i("NUWA_CAMERA","frame session="+token+" count="+frames+" faces="+faceCount+" "+coordinates);
    }
    private void stopTracking(Msg reason) {
        ++generation; active=false;
        CameraSDK previous=camera; camera=null;
        // Never depend on faceCount: a no-face frame must not prevent unregister.
        if(previous!=null) try { previous.unregister(getPackageName()); }
        catch(RuntimeException error) { Log.e("NUWA_CAMERA","unregister failed",error); reason=t(R.string.camera_stop_failed_suffix,reason); }
        trackingView.setFaces(Collections.emptyList()); faceCount=0;
        status.setText(reason.shown); metrics.setText(getString(R.string.camera_total,frames));
        renderButtons(); Log.i("NUWA_CAMERA","stop reason="+reason.logged);
    }
    private final Runnable heartbeat=new Runnable() {
        @Override public void run() {
            long now=SystemClock.elapsedRealtime();
            if(active && lastFrameAt!=0 && now-lastFrameAt>1000) {
                trackingView.setFaces(Collections.emptyList()); faceCount=0;
                status.setText(R.string.camera_lost);
            } else if(active && lastFrameAt==0 && now-startedAt>10000) {
                status.setText(R.string.camera_no_data);
            }
            if(foreground) main.postDelayed(this,250);
        }
    };
    @Override protected void onResume() {
        super.onResume(); foreground=true; renderButtons(); main.post(heartbeat);
        if(firstResume) { firstResume=false; startTracking(); }
    }
    @Override protected void onPause() {
        foreground=false; stopTracking(t(R.string.camera_left_screen));
        main.removeCallbacksAndMessages(null); super.onPause();
    }
    @Override protected void onDestroy() {
        stopTracking(t(R.string.camera_closed)); main.removeCallbacksAndMessages(null); super.onDestroy();
    }
}
