package com.example.nuwahello;

import android.content.Intent;
import android.content.IntentFilter;
import android.graphics.Color;
import android.graphics.Typeface;
import android.content.res.Resources;
import android.graphics.drawable.GradientDrawable;
import android.net.ConnectivityManager;
import android.net.NetworkCapabilities;
import android.os.BatteryManager;
import android.os.Bundle;
import android.os.Handler;
import android.os.Looper;
import android.os.SystemClock;
import android.util.Log;
import android.util.TypedValue;
import android.view.Gravity;
import android.view.View;
import android.view.WindowManager;
import android.widget.*;
import androidx.appcompat.app.AppCompatActivity;
import androidx.appcompat.app.AppCompatDelegate;
import androidx.core.os.LocaleListCompat;
import com.nuwarobotics.service.IClientId;
import com.nuwarobotics.service.agent.*;
import org.json.JSONObject;
import java.io.File;
import java.io.FileOutputStream;
import java.nio.charset.StandardCharsets;
import java.util.ArrayList;
import java.util.List;
import java.util.Locale;
import java.util.function.Consumer;

/** A single SDK instance and listener pair for every scenario and every repeat. */
public class ScenarioActivity extends AppCompatActivity {
    private final Handler ui = new Handler(Looper.getMainLooper());
    private final Handler steps = new Handler(Looper.getMainLooper());
    private final Handler health = new Handler(Looper.getMainLooper());
    private static final int[] NAME_RES = {R.string.scenario_dialogue, R.string.scenario_toy, R.string.scenario_move, R.string.scenario_fixed, R.string.scenario_camera};
    private final String[] keys = {"dialogue", "toy", "move", "fixed", "camera"};
    private static final int[] DESCRIPTION_RES = {R.string.desc_dialogue, R.string.desc_toy, R.string.desc_move, R.string.desc_fixed, R.string.desc_camera};
    private NuwaRobotAPI robot;
    private boolean ready, receivedReady, foreground, running, ledHeld, sensorHeld;
    private boolean faceShown, wheelsUnlocked, motionStarted, stopRequested;
    private int selected, round, sequence, touchIndex, expectedPart, expectedTask, activeTask = -1;
    private boolean touchDown, touchUp, longSeen, roundFailed, serviceInterrupted;
    private String phase = "idle", runId = "boot";
    private long generation, launchElapsed, quietUntil;
    private Runnable timeout, onTts, onMotionComplete, onMotionStop, onMotionStart;
    private Consumer<Integer> onMotionError;
    private Consumer<String> onLocalResult;
    private Consumer<Boolean> observation;
    private final List<Button> tabs = new ArrayList<>();
    private TextView status, title, subtitle, prompt, lastResult, history;
    private Button start, stop, next, yes, no, skip;
    private LinearLayout observedRow;
    private Spinner loopMode, gapMode, languageSpinner;
    private Resources englishRes, spokenRes;
    private Msg voicePrompt;
    private CheckBox movementConsent;
    private File evidenceFile;
    private final StringBuilder historyText = new StringBuilder();

    @Override public void onCreate(Bundle state) {
        super.onCreate(state);
        launchElapsed = SystemClock.elapsedRealtime();
        englishRes = Msg.resourcesFor(this, Locale.ENGLISH);
        // The robot speaks in its own system language, so spoken sentences follow it, not the app language.
        spokenRes = Msg.resourcesFor(this, Locale.forLanguageTag(VoiceGreetings.Lang.of(systemLocale()).tag));
        getWindow().addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON);
        File directory = new File(getExternalFilesDir(null), "sessions");
        directory.mkdirs();
        evidenceFile = new File(directory, "session-" + System.currentTimeMillis() + ".jsonl");
        buildScreen();
        event("app_create", "file=" + evidenceFile.getName());
        robot = new NuwaRobotAPI(this, new IClientId(getPackageName()));
        robot.registerRobotEventListener(new RobotEventCallback() {
            @Override public void onWikiServiceStart() { ui.post(() -> {
                ready = true; receivedReady = true;
                if (serviceInterrupted) { cleanup(); serviceInterrupted = false; }
                event("ready", "elapsed_ms=" + (SystemClock.elapsedRealtime() - launchElapsed));
                renderStatus();
                if (getIntent().getBooleanExtra("auto_start", false) && foreground) {
                    getIntent().removeExtra("auto_start");
                    requestStart();
                }
            }); }
            @Override public void onWikiServiceStop() { ui.post(() -> serviceLost(t(R.string.reason_service_stop))); }
            @Override public void onWikiServiceCrash() { ui.post(() -> serviceLost(t(R.string.reason_service_crash))); }
            @Override public void onWikiServiceRecovery() { ui.post(() -> {
                ready = true; cleanup(); serviceInterrupted = false;
                renderStatus(); setPrompt(R.string.prompt_service_recovered);
            }); }
            @Override public void onStartOfMotionPlay(String name) { callback("onStartOfMotionPlay motion=" + name, () -> {
                event("callback", "motion_start " + name);
                if (!"666_RE_Bye".equals(name) || !phase.startsWith("motion")) return;
                motionStarted = true;
                if (onMotionStart != null) { Runnable action = onMotionStart; onMotionStart = null; action.run(); }
            }); }
            @Override public void onCompleteOfMotionPlay(String name) { callback("onCompleteOfMotionPlay motion=" + name, () -> {
                event("callback", "motion_complete " + name);
                if (motionStarted && "666_RE_Bye".equals(name) && onMotionComplete != null) onMotionComplete.run();
            }); }
            @Override public void onStopOfMotionPlay(String name) { callback("onStopOfMotionPlay motion=" + name, () -> {
                event("callback", "motion_stop " + name);
                if (motionStarted && "666_RE_Bye".equals(name) && onMotionStop != null) {
                    Runnable action = onMotionStop;
                    later(500, () -> { if (onMotionStop == action) action.run(); });
                }
            }); }
            @Override public void onErrorOfMotionPlay(int code) { callback("onErrorOfMotionPlay code=" + code, () -> {
                event("callback", "motion_error code=" + code);
                if (onMotionError != null) onMotionError.accept(code);
            }); }
            @Override public void onTouchEvent(int part, int touch) { callback("onTouchEvent part=" + part + " touch=" + touch, () -> {
                event("callback", "touch part=" + part + " value=" + touch);
                if (!phase.equals("touch") || part != expectedPart) return;
                if (touch == 1) touchDown = true;
                if (touch == 0) touchUp = true;
                if (longSeen && touchDown && touchUp) touchReceived("long_press + down/up", part);
            }); }
            @Override public void onTap(int part) { callback("onTap part=" + part, () -> {
                event("callback", "tap part=" + part);
                if (phase.equals("fixed_touch") && part == 1) {
                    mark(5, "done", "callback", t(R.string.detail_head_part)); sensorOff(); fixedVoice();
                } else if (phase.equals("touch") && part == expectedPart && touchIndex < 4) {
                    if (touchDown && touchUp) touchReceived("tap + down/up", part);
                } else if (phase.equals("touch")) {
                    lastResult.setText(getString(R.string.touch_wrong_part, part, expectedPart));
                }
            }); }
            @Override public void onLongPress(int part) { callback("onLongPress part=" + part, () -> {
                event("callback", "long_press part=" + part);
                if (phase.equals("touch") && touchIndex == 4 && part == 1) {
                    longSeen = true; setPrompt(R.string.prompt_long_press_received);
                    if (touchDown && touchUp) touchReceived("long_press + down/up", part);
                }
            }); }
        });
        robot.registerVoiceEventListener(new VoiceEventCallback() {
            @Override public void onTTSComplete(boolean error) { callback("onTTSComplete error=" + error, () -> {
                event("callback", "tts_complete error=" + error);
                if (!phase.equals("tts") || onTts == null) return;
                Runnable action = onTts; onTts = null; cancelTimeout();
                mark(activeTask, error ? "fail" : "done", "callback", t(R.string.detail_tts_callback));
                action.run();
            }); }
            @Override public void onSpeech2TextComplete(boolean error, String json) { callback("onSpeech2TextComplete error=" + error + " raw=" + json, () -> {
                event("callback", "stt_complete error=" + error + " raw=" + json);
                if (!phase.equals("stt")) return;
                cancelTimeout(); command("stopListen", () -> robot.stopListen());
                String text = error ? "" : VoiceResultJsonParser.parseVoiceResult(json);
                if (error || text == null || text.trim().isEmpty()) {
                    mark(8, "skip", "callback", error ? raw(json) : t(R.string.detail_empty_text));
                    speak(9, spoken(R.string.tts_not_heard), thisActivity()::finishRound);
                } else {
                    mark(8, "done", "callback", "text=" + text);
                    speak(9, spoken(R.string.tts_heard, text), thisActivity()::finishRound);
                }
            }); }
            @Override public void onGrammarState(boolean error, String info) { callback("onGrammarState error=" + error + " info=" + info, () -> {
                event("callback", "grammar error=" + error + " info=" + info);
                if (!phase.equals("grammar")) return;
                if (error) { mark(6, "skip", "callback", t(R.string.detail_grammar_failed, info)); finishRound(); }
                else {
                    phase = "local"; setPrompt(voicePrompt);
                    command("startMixUnderstand", () -> robot.startMixUnderstand());
                }
            }); }
            @Override public void onMixUnderstandComplete(boolean error, VoiceEventListener.ResultType type, String json) { callback("onMixUnderstandComplete error=" + error + " type=" + type + " raw=" + json, () -> {
                event("callback", "local_complete error=" + error + " type=" + type + " raw=" + json);
                if (!phase.equals("local") || onLocalResult == null) return;
                String text = error ? "" : VoiceResultJsonParser.parseVoiceResult(json);
                onLocalResult.accept(!error && type == VoiceEventListener.ResultType.LOCAL_COMMAND ? text : "");
            }); }
        });
        String requested = getIntent().getStringExtra("scenario");
        for (int i = 0; i < keys.length; i++) if (keys[i].equals(requested)) selected = i;
        renderSelection();
    }
    private ScenarioActivity thisActivity() { return this; }

    private void buildScreen() {
        LinearLayout root = new LinearLayout(this); root.setOrientation(LinearLayout.VERTICAL);
        root.setPadding(dp(22), dp(12), dp(22), dp(12)); root.setBackgroundColor(Color.rgb(243,246,251));
        LinearLayout top = row();
        TextView brand = text(getString(R.string.brand), 22, Color.rgb(25,42,70)); brand.setTypeface(null, Typeface.BOLD);
        top.addView(brand, new LinearLayout.LayoutParams(0, dp(35), 1));
        status = text(getString(R.string.status_preparing), 14, Color.rgb(44,99,130)); top.addView(status);
        TextView languageLabel = new TextView(this); languageLabel.setText(R.string.language_label);
        languageLabel.setTextSize(TypedValue.COMPLEX_UNIT_PX, getResources().getDimension(R.dimen.language_label_text_size));
        languageLabel.setTextColor(getColor(R.color.language_label_text));
        int labelPadding = getResources().getDimensionPixelSize(R.dimen.language_label_padding);
        languageLabel.setPadding(labelPadding, 0, labelPadding, 0); top.addView(languageLabel);
        languageSpinner = spinner(R.array.language_names);
        languageSpinner.setSelection(VoiceGreetings.Lang.of(currentLocale()).ordinal(), false);
        languageSpinner.setOnItemSelectedListener(new AdapterView.OnItemSelectedListener() {
            @Override public void onItemSelected(AdapterView<?> parent, View view, int position, long id) { applyLanguage(position); }
            @Override public void onNothingSelected(AdapterView<?> parent) { }
        });
        top.addView(languageSpinner, new LinearLayout.LayoutParams(getResources().getDimensionPixelSize(R.dimen.language_spinner_width), -2));
        root.addView(top);
        LinearLayout tabsRow = row();
        for (int i=0;i<NAME_RES.length;i++) {
            final int mode=i;
            Button tab = button(getString(NAME_RES[i]), () -> select(mode)); tabs.add(tab);
            tabsRow.addView(tab, new LinearLayout.LayoutParams(0, dp(44), 1));
        }
        root.addView(tabsRow);
        title = text("", 25, Color.rgb(25,42,70)); title.setTypeface(null, Typeface.BOLD); root.addView(title);
        subtitle = text("", 14, Color.rgb(84,99,122)); root.addView(subtitle);
        prompt = text(getString(R.string.prompt_initial), 28, Color.rgb(25,42,70)); prompt.setGravity(Gravity.CENTER);
        prompt.setPadding(dp(12),dp(8),dp(12),dp(8)); prompt.setBackground(card(Color.WHITE));
        root.addView(prompt,new LinearLayout.LayoutParams(-1,0,1));
        movementConsent = new CheckBox(this);
        movementConsent.setText(R.string.consent_text);
        movementConsent.setTextSize(14); movementConsent.setOnCheckedChangeListener((b,c) -> renderStatus());
        root.addView(movementConsent);
        observedRow = row();
        yes = button(getString(R.string.btn_ok), () -> observe(true)); no = button(getString(R.string.btn_bad), () -> observe(false));
        skip = button(getString(R.string.btn_skip), this::skipCurrent);
        observedRow.addView(yes,new LinearLayout.LayoutParams(0,dp(42),1));
        observedRow.addView(no,new LinearLayout.LayoutParams(0,dp(42),1));
        observedRow.addView(skip,new LinearLayout.LayoutParams(0,dp(42),1)); root.addView(observedRow);
        lastResult = text(getString(R.string.last_result_initial), 13, Color.rgb(84,99,122)); root.addView(lastResult);
        LinearLayout controls = row();
        start = button(getString(R.string.btn_start), this::requestStart);
        stop = button(getString(R.string.btn_stop), () -> stopCurrent(t(R.string.reason_user_stop),true));
        stop.setTextColor(Color.WHITE); stop.setBackground(card(Color.rgb(188,47,60)));
        next = button(getString(R.string.btn_next), () -> select((selected+1)%NAME_RES.length));
        controls.addView(start,new LinearLayout.LayoutParams(0,dp(48),1));
        controls.addView(stop,new LinearLayout.LayoutParams(0,dp(48),1));
        controls.addView(next,new LinearLayout.LayoutParams(0,dp(48),1));
        // Same share as the buttons, so the longest label in every language fits.
        loopMode = spinner(R.array.loop_modes);
        controls.addView(loopMode,new LinearLayout.LayoutParams(0,dp(48),1));
        gapMode = spinner(R.array.gap_modes);
        controls.addView(gapMode,new LinearLayout.LayoutParams(0,dp(48),1)); root.addView(controls);
        history = text("",11, Color.rgb(84,99,122)); history.setMaxLines(2); root.addView(history);
        setContentView(root); observedRow.setVisibility(View.GONE);
    }
    private int dp(int value) { return Math.round(value*getResources().getDisplayMetrics().density); }
    private LinearLayout row() { LinearLayout v=new LinearLayout(this); v.setGravity(Gravity.CENTER_VERTICAL); return v; }
    private TextView text(String value,int size,int color) { TextView v=new TextView(this); v.setText(value); v.setTextSize(size); v.setTextColor(color); return v; }
    private GradientDrawable card(int color) { GradientDrawable d=new GradientDrawable(); d.setColor(color); d.setCornerRadius(dp(10)); return d; }
    private Button button(String label,Runnable action) { Button b=new Button(this); b.setText(label); b.setTextSize(15); b.setAllCaps(false); b.setOnClickListener(v->action.run()); return b; }
    private void setPrompt(Msg value) { prompt.setText(value.shown); event("prompt",value.logged); }
    private void setPrompt(int id,Object... args) { setPrompt(t(id,args)); }
    private Msg t(int id,Object... args) { return Msg.t(this,englishRes,id,args); }
    private Msg raw(String text) { return Msg.raw(text); }
    private String spoken(int id,Object... args) { return spokenRes.getString(id,args); }
    /** Closed spinners use the compact item layout; the roomy dropdown layout is only for the open list. */
    private Spinner spinner(int array) {
        ArrayAdapter<String> adapter = new ArrayAdapter<>(this, android.R.layout.simple_spinner_item, getResources().getStringArray(array));
        adapter.setDropDownViewResource(android.R.layout.simple_spinner_dropdown_item);
        Spinner spinner = new Spinner(this); spinner.setAdapter(adapter); return spinner;
    }

    /** Robot system language; Locale.getDefault() would return the app language once a per-app locale is set. */
    private static Locale systemLocale() { return Resources.getSystem().getConfiguration().getLocales().get(0); }
    private Locale currentLocale() { return getResources().getConfiguration().getLocales().get(0); }
    private void applyLanguage(int position) {
        VoiceGreetings.Lang lang=VoiceGreetings.Lang.values()[position];
        if(lang==VoiceGreetings.Lang.of(currentLocale())) return;
        event("language",lang.tag);
        AppCompatDelegate.setApplicationLocales(LocaleListCompat.forLanguageTags(lang.tag));
        // Letting the activity recreate would release the SDK and build a new NuwaRobotAPI in the same
        // process, which the skill warns leaves the face service disconnected. Restart the process instead.
        stopCurrent(t(R.string.reason_leave),true);
        if(robot!=null) { robot.release(); robot=null; }
        Intent launch=getPackageManager().getLaunchIntentForPackage(getPackageName());
        startActivity(Intent.makeRestartActivityTask(launch.getComponent()));
        android.os.Process.killProcess(android.os.Process.myPid());
    }
    private void renderSelection() {
        title.setText(NAME_RES[selected]); subtitle.setText(DESCRIPTION_RES[selected]);
        for(int i=0;i<tabs.size();i++) tabs.get(i).setTextColor(i==selected?Color.rgb(20,99,170):Color.rgb(84,99,122));
        movementConsent.setVisibility(selected==2?View.VISIBLE:View.GONE);
        loopMode.setEnabled(selected!=4); gapMode.setEnabled(selected!=4);
        renderStatus();
    }
    private void select(int mode) {
        stopCurrent(t(R.string.reason_switch),true); selected=mode; movementConsent.setChecked(false);
        renderSelection(); setPrompt(R.string.prompt_switched,getString(NAME_RES[selected])); event("select",keys[selected]);
    }
    private void renderStatus() {
        status.setText(getString(ready?R.string.status_ready:R.string.status_preparing)+"  ·  "+getString(wifi()?R.string.status_wifi:R.string.status_not_wifi)+(powered()?"  ·  "+getString(R.string.status_powered):""));
        start.setEnabled(foreground && (ready || selected==4));
    }
    private boolean wifi() {
        ConnectivityManager cm=(ConnectivityManager)getSystemService(CONNECTIVITY_SERVICE);
        NetworkCapabilities capabilities=cm.getNetworkCapabilities(cm.getActiveNetwork());
        return capabilities!=null && capabilities.hasTransport(NetworkCapabilities.TRANSPORT_WIFI);
    }
    private boolean powered() {
        Intent battery=registerReceiver(null,new IntentFilter(Intent.ACTION_BATTERY_CHANGED));
        Intent usb=registerReceiver(null,new IntentFilter("android.hardware.usb.action.USB_STATE"));
        return (battery!=null && battery.getIntExtra(BatteryManager.EXTRA_PLUGGED,0)!=0) || (usb!=null && usb.getBooleanExtra("connected",false));
    }
    private boolean canMove() { return wifi() && !powered() && movementConsent.isChecked(); }

    private void requestStart() {
        if(selected==4 && foreground) {
            stopCurrent(t(R.string.reason_open_camera),true);
            startActivity(new Intent(this,CameraTrackingActivity.class));
            return;
        }
        if(!ready || !foreground) return;
        stopCurrent(t(R.string.reason_restart),false);
        if(selected==2 && !canMove()) {
            loopMode.setSelection(0); setPrompt(R.string.prompt_move_blocked); return;
        }
        beginAfterQuiet();
    }
    private void beginAfterQuiet() {
        running=true; long token=++generation;
        long wait=Math.max(1000,quietUntil-SystemClock.elapsedRealtime());
        phase="settling"; setPrompt(R.string.prompt_settling,getString(NAME_RES[selected]));
        steps.postDelayed(() -> {
            if(!valid(token)) return;
            if(selected==2 && !canMove()) { stopCurrent(t(R.string.reason_move_changed),true); return; }
            round++; runId=System.currentTimeMillis()+"-"+(++sequence); roundFailed=false;
            event("begin", "scenario="+keys[selected]+" round="+round
                +" wifi="+wifi()+" powered="+powered()+" consent="+movementConsent.isChecked());
            switch(selected) { case 0: dialogue(); break; case 1: toy(); break; case 2: movement(); break; default: fixed(); }
        },wait);
    }
    private boolean valid(long token) { return running && foreground && ready && token==generation; }
    private void callback(String description,Runnable action) {
        long token=generation;
        ui.post(() -> {
            if(valid(token) && !phase.equals("settling")) action.run();
            else {
                List<String> reasons=new ArrayList<>();
                if(token!=generation) reasons.add("generation_mismatch");
                if(!running) reasons.add("not_running");
                if(!foreground) reasons.add("not_foreground");
                if(!ready) reasons.add("service_not_ready");
                if(phase.equals("settling")) reasons.add("settling");
                event("callback_dropped", "callback="+description+" reasons="+String.join(",",reasons)
                    +" captured_generation="+token+" current_generation="+generation+" phase="+phase);
            }
        });
    }
    private void later(long ms,Runnable action) {
        long token=generation;
        steps.postDelayed(() -> { if(valid(token)) action.run(); },ms);
    }
    private void arm(long ms,Runnable action) { cancelTimeout(); timeout=action; later(ms,()-> { if(timeout==action) { timeout=null; action.run(); } }); }
    private void cancelTimeout() { timeout=null; }
    private void command(String label,Runnable action) { if(!ready) return; event("command",label); action.run(); }
    private void mark(int task,String result,String basis,String detail) { mark(task,result,basis,raw(detail)); }
    private void mark(int task,String result,String basis,Msg detail) {
        if(task==18) movementConsent.setChecked(false);
        activeTask=-1; if(result.equals("fail")) roundFailed=true;
        String value="T"+task+" "+result+" "+detail.logged+" run="+runId+" basis="+basis;
        Log.i("NUWA_EVAL",value); event("mark",value);
        String shown="T"+task+" "+result+" "+detail.shown;
        lastResult.setText(getString(R.string.round_result,round,shown));
        historyText.append(shown).append('\n');
        String[] lines=historyText.toString().split("\n");
        history.setText(lines.length>1?lines[lines.length-2]+"\n"+lines[lines.length-1]:lines[0]);
    }
    private void event(String type,String detail) {
        try {
            JSONObject row=new JSONObject(); row.put("wall_ms",System.currentTimeMillis()); row.put("elapsed_ms",SystemClock.elapsedRealtime());
            row.put("event",type); row.put("run",runId); row.put("scenario",keys[selected]); row.put("round",round); row.put("phase",phase); row.put("detail",detail);
            String line=row.toString(); Log.i("NUWA_SESSION",line);
            if(evidenceFile!=null) try(FileOutputStream stream=new FileOutputStream(evidenceFile,true)) { stream.write((line+"\n").getBytes(StandardCharsets.UTF_8)); }
        } catch(Exception error) { Log.e("NUWA_SESSION","failed to write record",error); }
    }

    private void dialogue() {
        phase="stt"; activeTask=8; setPrompt(R.string.prompt_dialogue_listen);
        arm(20000,()-> { mark(8,"skip","timeout",t(R.string.detail_stt_timeout)); command("stopListen",()->robot.stopListen()); finishRound(); });
        command("startSpeech2Text(false)",()->robot.startSpeech2Text(false));
    }
    private void speak(int task,String sentence,Runnable complete) {
        cancelTimeout(); phase="tts"; activeTask=task; onTts=complete;
        setPrompt(R.string.prompt_speak,sentence);
        arm(20000,()-> { onTts=null; mark(task,"fail","timeout",t(R.string.detail_tts_timeout)); command("stopTTS",()->robot.stopTTS()); complete.run(); });
        command("startTTS",()->robot.startTTS(sentence));
    }

    private void toy() { touchIndex=0; sensorOn(); nextTouch(); }
    private void nextTouch() {
        if(touchIndex>=5) { sensorOff(); ledDemo(0); return; }
        int[] parts={1,2,3,4,1};
        String[] prompts=getResources().getStringArray(R.array.touch_prompts);
        phase="touch"; expectedPart=parts[touchIndex]; expectedTask=10+touchIndex; activeTask=expectedTask;
        touchDown=false; touchUp=false; longSeen=false;
        observedRow.setVisibility(View.VISIBLE); yes.setVisibility(View.GONE); no.setVisibility(View.GONE);
        setPrompt(raw(prompts[touchIndex]));
        arm(20000,()-> { mark(expectedTask,"skip","timeout",t(R.string.detail_touch_timeout)); touchIndex++; nextTouch(); });
    }
    private void touchReceived(String gesture,int part) {
        cancelTimeout(); phase="touch_hold";
        mark(expectedTask,"done","callback",gesture+" part="+part);
        int id=part==1?1:part==2?2:part==3?3:4;
        light(id,touchIndex%2==0?255:0,touchIndex%2==0?0:255,80,180);
        setPrompt(R.string.prompt_touch_received,part);
        touchIndex++; later(1000,this::nextTouch);
    }
    private void sensorOn() { sensorHeld=true; command("requestSensor(1)",()->robot.requestSensor(NuwaRobotAPI.SENSOR_TOUCH)); }
    private void sensorOff() { if(sensorHeld) { command("stopSensor(1)",()->robot.stopSensor(NuwaRobotAPI.SENSOR_TOUCH)); sensorHeld=false; } }
    private void light(int id,int r,int g,int b,int brightness) {
        if(!ledHeld) { ledHeld=true; command("disableSystemLED",()->robot.disableSystemLED()); }
        command("enableLed id="+id,()->robot.enableLed(id,1));
        command("setLedColor id="+id+" brightness="+brightness+" rgb="+r+","+g+","+b,()->robot.setLedColor(id,brightness,r,g,b));
    }
    private void returnLeds() {
        if(!ledHeld) return;
        for(int id=1;id<=4;id++) { final int led=id; command("enableLed id="+led+" off",()->robot.enableLed(led,0)); }
        command("enableSystemLED",()->robot.enableSystemLED()); ledHeld=false;
    }
    private void ledDemo(int step) {
        phase="led"; activeTask=15; observedRow.setVisibility(View.GONE);
        if(step==0) { setPrompt(R.string.prompt_led1); light(1,255,0,0,255); }
        if(step==1) { setPrompt(R.string.prompt_led2); light(2,0,255,0,128); command("enableLedBreath id=2 interval=3 ratio=3",()->robot.enableLedBreath(2,3,3)); }
        if(step==2) { setPrompt(R.string.prompt_led3); light(3,0,0,255,255); light(4,180,0,255,128); }
        later(2000,()-> {
            if(step<2) ledDemo(step+1);
            else { returnLeds(); ask(15,R.string.ask_led,this::controlledMotion); }
        });
    }
    private void controlledMotion() {
        clearMotion(); phase="motion_start"; activeTask=16; setPrompt(R.string.prompt_motion_test);
        onMotionError=code-> { clearMotion(); mark(16,"fail","callback","errorcode="+code); mark(17,"skip","dependency",t(R.string.detail_motion_failed)); finishRound(); };
        onMotionComplete=()-> {
            boolean requested=stopRequested; clearMotion();
            mark(16,requested?"done":"fail","callback",t(requested?R.string.detail_complete_after_stop:R.string.detail_ended_before_stop));
            ask(17,R.string.ask_motion,this::finishRound);
        };
        onMotionStop=()-> {
            if(!stopRequested) return;
            clearMotion(); mark(16,"done","callback",t(R.string.detail_stop_callback));
            ask(17,R.string.ask_motion,this::finishRound);
        };
        onMotionStart=()-> later(600,()-> {
            phase="motion_pause"; setPrompt(R.string.prompt_motion_pause); command("motionPause",()->robot.motionPause());
            later(1000,()-> { phase="motion_resume"; setPrompt(R.string.prompt_motion_resume); command("motionResume",()->robot.motionResume());
                later(600,()-> { phase="motion_stop"; stopRequested=true; setPrompt(R.string.prompt_motion_stop); command("motionStop(true)",()->robot.motionStop(true)); });
            });
        });
        arm(12000,()-> { clearMotion(); mark(16,"fail","timeout",t(R.string.detail_motion_cb_timeout)); command("motionStop(true)",()->robot.motionStop(true)); ask(17,R.string.ask_motion_short,this::finishRound); });
        command("motionPlay 666_RE_Bye",()->robot.motionPlay("666_RE_Bye",false));
    }
    private void clearMotion() { cancelTimeout(); motionStarted=false; stopRequested=false; onMotionStart=null; onMotionComplete=null; onMotionStop=null; onMotionError=null; }
    private void ask(int task,int questionRes,Runnable complete) {
        cancelTimeout(); phase="observe"; activeTask=task;
        observedRow.setVisibility(View.VISIBLE); yes.setVisibility(View.VISIBLE); no.setVisibility(View.VISIBLE);
        setPrompt(R.string.prompt_ask,t(questionRes));
        observation=ok-> { observation=null; cancelTimeout(); observedRow.setVisibility(View.GONE); mark(task,ok?"done":"fail","observer",t(ok?R.string.detail_observer_ok:R.string.detail_observer_bad)); complete.run(); };
        arm(30000,()-> { observation=null; observedRow.setVisibility(View.GONE); mark(task,"skip","timeout",t(R.string.detail_no_observation)); complete.run(); });
        pendingAfterSkip=complete;
    }
    private Runnable pendingAfterSkip;
    private void observe(boolean okay) { if(running && observation!=null) observation.accept(okay); }
    private void skipCurrent() {
        if(!running) return;
        if(phase.equals("observe")) { observation=null; cancelTimeout(); observedRow.setVisibility(View.GONE); mark(activeTask,"skip","user",t(R.string.detail_user_skip_observe)); Runnable action=pendingAfterSkip; pendingAfterSkip=null; if(action!=null) action.run(); }
        else if(phase.equals("touch")) { cancelTimeout(); mark(expectedTask,"skip","user",t(R.string.detail_user_skip_part)); touchIndex++; nextTouch(); }
    }

    private void movement() {
        phase="move"; activeTask=18;
        if(!canMove()) { mark(18,"skip","guard",t(R.string.detail_move_guard)); finishRound(); return; }
        wheelsUnlocked=true; command("unlockWheel",()->robot.unlockWheel());
        setPrompt(R.string.prompt_wheels_unlocked);
        later(300,()-> {
            if(!movementGuard()) return;
            setPrompt(R.string.prompt_forward); command("move(0.05)",()->robot.move(0.05f));
            later(1000,()-> {
                stopWheels(false); setPrompt(R.string.prompt_forward_stopped);
                later(400,()-> {
                    if(!movementGuard()) return;
                    setPrompt(R.string.prompt_turn); command("turn(5)",()->robot.turn(5f));
                    later(1000,()-> {
                        stopWheels(true);
                        ask(18,R.string.ask_move,this::finishRound);
                    });
                });
            });
        });
    }
    private boolean movementGuard() { if(canMove()) return true; stopCurrent(t(R.string.reason_move_conditions),true); movementConsent.setChecked(false); return false; }
    private void stopWheels(boolean lock) {
        if(!wheelsUnlocked) return;
        command("move(0)",()->robot.move(0f)); command("turn(0)",()->robot.turn(0f));
        if(lock) { command("lockWheel",()->robot.lockWheel()); wheelsUnlocked=false; }
    }

    private void fixed() {
        if(receivedReady) mark(0,"done","callback_cached",t(R.string.detail_ready_cached));
        speak(1,spoken(R.string.tts_hello),this::fixedMotion);
    }
    private void fixedMotion() {
        clearMotion(); phase="motion_fixed"; activeTask=2; setPrompt(R.string.prompt_t2);
        onMotionComplete=()-> { clearMotion(); mark(2,"done","callback",t(R.string.detail_bye_done)); fixedLed(); };
        onMotionStop=()-> { clearMotion(); mark(2,"fail","callback",t(R.string.detail_bye_not_done)); fixedLed(); };
        onMotionError=code-> { clearMotion(); mark(2,"fail","callback","errorcode="+code); fixedLed(); };
        arm(12000,()-> { clearMotion(); mark(2,"fail","timeout",t(R.string.detail_motion_timeout)); command("motionStop(true)",()->robot.motionStop(true)); fixedLed(); });
        command("motionPlay 666_RE_Bye",()->robot.motionPlay("666_RE_Bye",false));
    }
    private void fixedLed() {
        phase="led_fixed"; activeTask=3; setPrompt(R.string.prompt_t3); light(1,255,0,0,255);
        later(2000,()-> { returnLeds(); mark(3,"done","command_timer",t(R.string.detail_led_timer)); fixedFace(40); });
    }
    private void fixedFace(int remaining) {
        phase="face_fixed"; activeTask=4;
        if(robot.UnityFaceManager().isServiceConnected()) {
            faceShown=true; setPrompt(R.string.prompt_t4); command("showFace",()->robot.UnityFaceManager().showFace());
            later(2000,()-> { command("hideFace",()->robot.UnityFaceManager().hideFace()); faceShown=false; mark(4,"done","command_timer",t(R.string.detail_face_hidden)); fixedTouch(); });
        } else if(remaining>0) later(50,()->fixedFace(remaining-1));
        else { mark(4,"fail","timeout",t(R.string.detail_face_service)); fixedTouch(); }
    }
    private void fixedTouch() {
        phase="fixed_touch"; activeTask=5; sensorOn(); setPrompt(R.string.prompt_tap_head);
        arm(30000,()-> { mark(5,"skip","timeout",t(R.string.detail_no_head_touch)); sensorOff(); fixedVoice(); });
    }
    private void fixedVoice() {
        cancelTimeout(); phase="grammar"; activeTask=6;
        VoiceGreetings.Lang robotLang=VoiceGreetings.Lang.of(systemLocale());
        String[] phrases=robotLang.phrases();
        voicePrompt=t(R.string.prompt_voice_say,robotLang.tag,phrases[0],phrases[1]);
        setPrompt(voicePrompt);
        onLocalResult=text-> {
            cancelTimeout();
            boolean matched=VoiceGreetings.matches(text,phrases);
            event("voice_result","system_locale="+robotLang.tag+" heard="+text+" matched="+matched);
            mark(6,matched?"done":"skip","callback","result="+text); finishRound();
        };
        SimpleGrammarData data=new SimpleGrammarData(robotLang.grammarName); data.addSlot(phrases); data.updateBody();
        event("voice_grammar","system_locale="+robotLang.tag+" grammar="+robotLang.grammarName+" phrases="+String.join("|",phrases));
        arm(20000,()-> { mark(6,"skip","timeout",t(R.string.detail_voice_timeout)); finishRound(); });
        command("createGrammar "+robotLang.grammarName,()->robot.createGrammar(data.grammar,data.body));
    }

    private void cleanup() {
        onTts=null; onLocalResult=null; observation=null; pendingAfterSkip=null; clearMotion();
        if(robot==null || !ready) return;
        command("stopTTS",()->robot.stopTTS()); command("motionStop(true)",()->robot.motionStop(true)); command("stopListen",()->robot.stopListen());
        sensorOff(); returnLeds(); stopWheels(true);
        if(faceShown) { command("hideFace",()->robot.UnityFaceManager().hideFace()); faceShown=false; }
        quietUntil=SystemClock.elapsedRealtime()+1500;
    }
    private void stopCurrent(Msg reason,boolean disableLoop) {
        if(activeTask>=0 && running) mark(activeTask,"skip","cancel",reason);
        boolean hadRun=running; ++generation; running=false; steps.removeCallbacksAndMessages(null); cancelTimeout();
        phase="cleanup"; cleanup();
        observedRow.setVisibility(View.GONE);
        if(hadRun) event("cancel",reason.logged);
        phase="idle"; if(disableLoop) loopMode.setSelection(0); setPrompt(R.string.prompt_stopped,reason);
    }
    private void finishRound() {
        boolean movementFinished=selected==2;
        if(movementFinished) movementConsent.setChecked(false);
        steps.removeCallbacksAndMessages(null); ++generation; phase="cleanup"; cleanup();
        event("end",roundFailed?"contains failure":"round finished");
        running=false; phase="idle"; observedRow.setVisibility(View.GONE);
        setPrompt(movementFinished?R.string.prompt_move_round_done:R.string.prompt_round_done);
        if(roundFailed) { loopMode.setSelection(0); return; }
        int loop=loopMode.getSelectedItemPosition();
        if(loop==0 || !foreground) return;
        if(loop==2) { selected=(selected+1)%3; renderSelection(); }
        if(selected==2 && !canMove()) { loopMode.setSelection(0); setPrompt(R.string.prompt_loop_paused); return; }
        running=true; long token=generation; phase="loop_wait";
        int[] gaps={3000,5000,10000};
        setPrompt(R.string.prompt_loop_wait,getString(NAME_RES[selected]));
        steps.postDelayed(()-> { if(valid(token) && loopMode.getSelectedItemPosition()!=0) beginAfterQuiet(); else { running=false; phase="idle"; setPrompt(R.string.prompt_loop_stopped); } },gaps[gapMode.getSelectedItemPosition()]);
    }
    private void serviceLost(Msg reason) {
        // The skill forbids additional SDK calls after service stop/crash.
        serviceInterrupted=true; ready=false; stopCurrent(reason,true); movementConsent.setChecked(false); renderStatus(); event("service_lost",reason.logged);
    }
    private final Runnable monitor=new Runnable() {
        @Override public void run() {
            renderStatus();
            if(running && wheelsUnlocked && !canMove()) movementGuard();
            if(foreground) health.postDelayed(this,250);
        }
    };
    @Override protected void onResume() {
        super.onResume(); foreground=true;
        if(robot!=null) ready=robot.isKiWiServiceReady();
        health.removeCallbacksAndMessages(null); health.post(monitor);
    }
    @Override protected void onPause() {
        stopCurrent(t(R.string.reason_leave),true); foreground=false; movementConsent.setChecked(false);
        health.removeCallbacksAndMessages(null); event("home_or_pause","wall_ms="+System.currentTimeMillis()); super.onPause();
    }
    @Override protected void onDestroy() {
        steps.removeCallbacksAndMessages(null); health.removeCallbacksAndMessages(null); ui.removeCallbacksAndMessages(null);
        if(robot!=null) robot.release(); super.onDestroy();
        if(isFinishing()) android.os.Process.killProcess(android.os.Process.myPid());
    }
}
