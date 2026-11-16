using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

public static class LocalizationChecks
{
    public static void Run()
    {
        var go=new GameObject("TemporaryLocalizationCheck",typeof(RectTransform),typeof(Text),typeof(LocalizedSampleText));
        var binding=go.GetComponent<LocalizedSampleText>();
        try {
            Require(SampleLocalization.Font!=null,"built-in font loads");
            binding.Configure("fixed_tab");
            typeof(LocalizedSampleText).GetMethod("OnEnable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(binding,null);
            var characters=new HashSet<char>(); int keys=0;
            foreach(var language in new[]{SampleLanguage.TraditionalChinese,SampleLanguage.English,SampleLanguage.SimplifiedChinese,SampleLanguage.Japanese}) {
                foreach(string key in SampleLocalization.Keys) {
                    string value=SampleLocalization.TextFor(language,key,1,2,3,4);
                    Require(!string.IsNullOrWhiteSpace(value) && value!=key,"translated/formatted "+key);
                    foreach(char c in value) if(!char.IsWhiteSpace(c)) characters.Add(c);
                    keys++;
                }
                Require(SampleLocalization.TextFor(language,"caption6_timeout").Length>20,"timeout hint exists in "+language);
            }
            Require(go.GetComponent<Text>().text==SampleLocalization.Text("fixed_tab"),"label binding shows the current UI language");
            Require(!SampleLocalization.HasKey("language") && !SampleLocalization.HasKey("language_label"),"language menu strings removed");
            foreach(var language in new[]{SampleLanguage.TraditionalChinese,SampleLanguage.English,SampleLanguage.SimplifiedChinese,SampleLanguage.Japanese}) {
                string hint=SampleLocalization.TextFor(language,"caption6_timeout");
                Require(hint.Contains("20"),"timeout hint states 20 seconds in "+language);
            }
            Require((int)SampleLanguage.TraditionalChinese==0 && (int)SampleLanguage.English==1 && (int)SampleLanguage.Japanese==2 && (int)SampleLanguage.SimplifiedChinese==3,"language values keep indexing the translation arrays");
            // Greeting sets per robot locale and the default UI language derived from it.
            var expectedSets=new[]{
                new object[]{"zh-TW",0,"早安","你好嗎",SampleLanguage.TraditionalChinese},
                new object[]{"zh-HK",0,"早安","你好嗎",SampleLanguage.TraditionalChinese},
                new object[]{"zh-Hant-TW",0,"早安","你好嗎",SampleLanguage.TraditionalChinese},
                new object[]{"zh-CN",1,"早上好","你好吗",SampleLanguage.SimplifiedChinese},
                new object[]{"zh-SG",1,"早上好","你好吗",SampleLanguage.SimplifiedChinese},
                new object[]{"zh-TW-Hans",1,"早上好","你好吗",SampleLanguage.SimplifiedChinese},
                new object[]{"zh-CN-Hant",0,"早安","你好嗎",SampleLanguage.TraditionalChinese},
                new object[]{"zh_Hant_HK",0,"早安","你好嗎",SampleLanguage.TraditionalChinese},
                new object[]{"zh-Hans-CN",1,"早上好","你好吗",SampleLanguage.SimplifiedChinese},
                new object[]{"zh",1,"早上好","你好吗",SampleLanguage.SimplifiedChinese},
                new object[]{"ja-JP",2,"おはよう","お元気ですか",SampleLanguage.Japanese},
                new object[]{"en-US",3,"good morning","how are you",SampleLanguage.English},
                new object[]{"fr-FR",3,"good morning","how are you",SampleLanguage.English},
                new object[]{"",3,"good morning","how are you",SampleLanguage.English},
            };
            foreach(object[] e in expectedSets) {
                var set=SampleLocalization.PhrasesFor((string)e[0]);
                Require(SampleLocalization.GreetingGroup((string)e[0])==(int)e[1] && set[0]==(string)e[2] && set[1]==(string)e[3],"phrase set for "+e[0]);
                Require(SampleLocalization.DefaultLanguageFor((string)e[0])==(SampleLanguage)e[4],"default UI language for "+e[0]);
            }
            // Every phrase, with case / full-width / punctuation / whitespace variants, must match; unrelated text must not.
            int cases=0;
            foreach(var set in SampleLocalization.AllGreetingSets) foreach(string phrase in set) {
                var variants=new List<string>{phrase,phrase.ToUpperInvariant()," "+phrase+"  ",phrase+".",phrase+"!",phrase+"?",phrase+"。",phrase+"！",phrase+"？",phrase+"，"};
                variants.Add(phrase.Replace(" ","   "));
                variants.Add(FullWidth(phrase)+"！");
                if(phrase.IndexOf(' ')<0) variants.Add(string.Join(" ",phrase.ToCharArray()));   // ASR that spaces out CJK characters
                foreach(string v in variants) {
                    Require(SampleLocalization.MatchesGreeting(v),"accepted ASR phrase: ["+v+"]");
                    Require(SampleLocalization.MatchesGreeting(v,set),"accepted by own set: ["+v+"]"); cases++;
                }
            }
            foreach(string value in new[]{null,"","   ","ni hao","good evening","say good morning","hello","早","你好","早上好吗","おはよう。元気","how old are you","こんにちは"})
                Require(!SampleLocalization.MatchesGreeting(value),"rejected unrelated ASR phrase: ["+value+"]");
            Require(!SampleLocalization.MatchesGreeting("早安",SampleLocalization.PhrasesFor("zh-CN")),"phrases of another locale are not accepted at runtime");
            Require(SampleLocalization.RecognitionPhrases.Length==2,"grammar contains exactly two requested phrases");
            Debug.Log("NUWA_LOCALE_CHECKS PASS: 4 languages, "+keys+" translations ("+keys/4+" keys), "+characters.Count+" distinct glyphs, "+expectedSets.Length+" locale cases, "+cases+" greeting match cases");
        } finally {
            typeof(LocalizedSampleText).GetMethod("OnDisable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(binding,null);
            UnityEngine.Object.DestroyImmediate(go);
        }
    }
    static string FullWidth(string v)
    {
        var sb=new System.Text.StringBuilder();
        foreach(char c in v) sb.Append(c>' ' && c<'\u007f'?(char)(c+0xFEE0):c==' '?'\u3000':c);
        return sb.ToString();
    }
    static void Require(bool value,string message) { if(!value) throw new Exception("Localization check failed: "+message); }
}
