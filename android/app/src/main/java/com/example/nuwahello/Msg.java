package com.example.nuwahello;

import android.content.Context;
import android.content.res.Configuration;
import android.content.res.Resources;
import java.util.Locale;

/** One message in two forms: localized for the screen, English for logs. */
final class Msg {
    final String shown, logged;
    private Msg(String shown, String logged) { this.shown = shown; this.logged = logged; }

    static Msg raw(String text) { return new Msg(text, text); }

    /** Resources of the same context, forced to one locale (used for English logs and robot speech). */
    static Resources resourcesFor(Context context, Locale locale) {
        Configuration config = new Configuration(context.getResources().getConfiguration());
        config.setLocale(locale);
        return context.createConfigurationContext(config).getResources();
    }

    /** Msg arguments contribute their own shown / logged text to the matching form. */
    static Msg t(Context context, Resources english, int id, Object... args) {
        Object[] screenArgs = new Object[args.length], logArgs = new Object[args.length];
        for (int i = 0; i < args.length; i++) {
            boolean nested = args[i] instanceof Msg;
            screenArgs[i] = nested ? ((Msg) args[i]).shown : args[i];
            logArgs[i] = nested ? ((Msg) args[i]).logged : args[i];
        }
        return new Msg(context.getString(id, screenArgs), english.getString(id, logArgs));
    }
}
