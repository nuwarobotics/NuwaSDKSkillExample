package com.example.nuwahello;

import static org.junit.Assert.*;

import java.util.Locale;
import org.junit.Test;

public class VoiceGreetingsTest {
    private static VoiceGreetings.Lang of(String tag) { return VoiceGreetings.Lang.of(Locale.forLanguageTag(tag)); }

    @Test public void traditionalChineseLocalesUseTraditionalPhrases() {
        for (String tag : new String[]{"zh-TW", "zh-HK", "zh-MO", "zh-Hant", "zh-Hant-HK"})
            assertEquals(tag, VoiceGreetings.Lang.ZH_TW, of(tag));
        assertArrayEquals(new String[]{"早安", "你好嗎"}, VoiceGreetings.Lang.ZH_TW.phrases());
        assertEquals(VoiceGreetings.Lang.ZH_TW, VoiceGreetings.Lang.of(Locale.TRADITIONAL_CHINESE));
    }

    @Test public void simplifiedChineseAndBareChineseUseSimplifiedPhrases() {
        for (String tag : new String[]{"zh-CN", "zh-SG", "zh-Hans", "zh", "zh-Hans-SG"})
            assertEquals(tag, VoiceGreetings.Lang.ZH_CN, of(tag));
        assertArrayEquals(new String[]{"早上好", "你好吗"}, VoiceGreetings.Lang.ZH_CN.phrases());
        assertEquals(VoiceGreetings.Lang.ZH_CN, VoiceGreetings.Lang.of(Locale.SIMPLIFIED_CHINESE));
    }

    @Test public void japaneseUsesJapanesePhrases() {
        assertEquals(VoiceGreetings.Lang.JA, of("ja"));
        assertEquals(VoiceGreetings.Lang.JA, of("ja-JP"));
        assertArrayEquals(new String[]{"おはよう", "お元気ですか"}, VoiceGreetings.Lang.JA.phrases());
    }

    @Test public void everythingElseFallsBackToEnglish() {
        for (String tag : new String[]{"en", "en-US", "fr-FR", "ko-KR", "de"})
            assertEquals(tag, VoiceGreetings.Lang.EN, of(tag));
        assertEquals(VoiceGreetings.Lang.EN, VoiceGreetings.Lang.of(null));
        assertArrayEquals(new String[]{"good morning", "how are you"}, VoiceGreetings.Lang.EN.phrases());
    }

    @Test public void tagsAndGrammarNamesAreValidAndUnique() {
        java.util.Set<String> tags = new java.util.HashSet<>(), names = new java.util.HashSet<>();
        for (VoiceGreetings.Lang lang : VoiceGreetings.Lang.values()) {
            assertTrue(lang.name(), tags.add(lang.tag));
            assertTrue(lang.name(), names.add(lang.grammarName));
            assertTrue(lang.grammarName, lang.grammarName.matches("[a-z]+"));
        }
    }

    @Test public void scriptTakesPriorityOverRegion() {
        assertEquals(VoiceGreetings.Lang.ZH_CN, of("zh-Hans-TW"));
        assertEquals(VoiceGreetings.Lang.ZH_TW, of("zh-Hant-CN"));
        assertEquals(VoiceGreetings.Lang.EN, of("nan-TW"));
        assertEquals(VoiceGreetings.Lang.EN, of("hak-TW"));
    }

    @Test public void normalizeIgnoresCaseSpacesAndTrailingPunctuation() {
        assertEquals("good morning", VoiceGreetings.normalize("  Good   Morning!  "));
        assertEquals("how are you", VoiceGreetings.normalize("How are you?!."));
        assertEquals("早安", VoiceGreetings.normalize("早安。"));
        assertEquals("你好嗎", VoiceGreetings.normalize("你好嗎？"));
        assertEquals("早上好", VoiceGreetings.normalize("早上好，"));
        assertEquals("おはよう", VoiceGreetings.normalize("おはよう、"));
        assertEquals("", VoiceGreetings.normalize(null));
    }

    @Test public void chineseAndJapaneseDoNotDependOnSpaces() {
        assertEquals("早上好", VoiceGreetings.normalize("早 上 好"));
        assertEquals("お元気ですか", VoiceGreetings.normalize("お元気 ですか　"));
        assertEquals("good morning", VoiceGreetings.normalize("good morning"));
    }

    @Test public void matchesAcceptsEitherPhraseOfTheSystemLanguageOnly() {
        String[] english = VoiceGreetings.Lang.EN.phrases();
        assertTrue(VoiceGreetings.matches("Good morning.", english));
        assertTrue(VoiceGreetings.matches(" HOW ARE YOU ", english));
        assertFalse(VoiceGreetings.matches("good evening", english));
        assertFalse(VoiceGreetings.matches("早安", english));
        String[] traditional = VoiceGreetings.Lang.ZH_TW.phrases();
        assertTrue(VoiceGreetings.matches("早安！", traditional));
        assertTrue(VoiceGreetings.matches("你 好 嗎", traditional));
        assertFalse(VoiceGreetings.matches("早上好", traditional));
        String[] japanese = VoiceGreetings.Lang.JA.phrases();
        assertTrue(VoiceGreetings.matches("おはよう。", japanese));
        assertFalse(VoiceGreetings.matches("おはようございます", japanese));
    }

    @Test public void emptyOrMissingResultNeverMatches() {
        String[] phrases = VoiceGreetings.Lang.EN.phrases();
        assertFalse(VoiceGreetings.matches(null, phrases));
        assertFalse(VoiceGreetings.matches("", phrases));
        assertFalse(VoiceGreetings.matches("   !", phrases));
    }
}
