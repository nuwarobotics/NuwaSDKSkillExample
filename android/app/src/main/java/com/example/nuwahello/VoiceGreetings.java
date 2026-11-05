package com.example.nuwahello;

import java.util.Locale;

/** Greeting phrases for the voice-command check, chosen by the robot's system language. Pure Java. */
public final class VoiceGreetings {
    private VoiceGreetings() {}

    /** Declaration order is the order of the in-app language menu. */
    public enum Lang {
        EN("en", "greetingen", "good morning", "how are you"),
        ZH_TW("zh-TW", "greetingtw", "早安", "你好嗎"),
        ZH_CN("zh-CN", "greetingcn", "早上好", "你好吗"),
        JA("ja", "greetingja", "おはよう", "お元気ですか");

        public final String tag;
        /** Grammar names accept lowercase letters only. */
        public final String grammarName;
        private final String[] phrases;

        Lang(String tag, String grammarName, String first, String second) {
            this.tag = tag; this.grammarName = grammarName; this.phrases = new String[]{first, second};
        }

        public String[] phrases() { return phrases.clone(); }

        /** zh-TW / HK / MO / Hant are Traditional; zh-CN / SG / Hans / bare zh are Simplified; anything else is English. */
        public static Lang of(Locale locale) {
            if (locale == null) return EN;
            String language = locale.getLanguage();
            if ("ja".equals(language)) return JA;
            if (!"zh".equals(language)) return EN;
            String script = locale.getScript(), country = locale.getCountry();
            if ("Hant".equals(script)) return ZH_TW;
            if ("Hans".equals(script)) return ZH_CN;
            if ("TW".equals(country) || "HK".equals(country) || "MO".equals(country)) return ZH_TW;
            return ZH_CN;
        }
    }

    private static final String CJK = "[\\u3040-\\u30ff\\u3400-\\u4dbf\\u4e00-\\u9fff]";

    /** Lowercase, trim, collapse spaces, drop trailing . ! ? 。！？、，, and spaces next to Chinese / Japanese characters. */
    static String normalize(String text) {
        if (text == null) return "";
        String value = text.toLowerCase(Locale.ROOT).replaceAll("[\\s\\u3000]+", " ").trim();
        value = value.replaceAll("[\\s.!?。！？、，,]+$", "");
        return value.replaceAll("(?<=" + CJK + ") +| +(?=" + CJK + ")", "");
    }

    /** True when the heard text equals any phrase after normalizing both sides. */
    public static boolean matches(String heard, String[] phrases) {
        String normalized = normalize(heard);
        if (normalized.isEmpty()) return false;
        for (String phrase : phrases) if (normalized.equals(normalize(phrase))) return true;
        return false;
    }
}
