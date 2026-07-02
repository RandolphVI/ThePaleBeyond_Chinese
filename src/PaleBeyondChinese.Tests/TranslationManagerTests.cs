// mod_src/PaleBeyondChinese.Tests/TranslationManagerTests.cs
using System.IO;
using PaleBeyondChinese;
using Xunit;

public class TranslationManagerTests
{
    static TranslationManagerTests()
    {
        // 写一个临时字典并加载（一次）
        var json = "{\"_meta\":{\"collect_untranslated\":false},\"texts\":{" +
                   "\"Hello\":\"你好\"," +
                   "\"Go to the boiler room\":\"前往锅炉房\"," +
                   "\"[Empty Slot]\":\"空槽位\"," +
                   "\"Full Slot\":\"满槽\"" +
                   "}}";
        var path = Path.Combine(Path.GetTempPath(), "pb_test_dict.json");
        File.WriteAllText(path, json, System.Text.Encoding.UTF8);
        TranslationManager.Load(path);
    }

    [Fact]
    public void Exact_match_works()
    {
        Assert.True(TranslationManager.TryGet("Hello", out var zh));
        Assert.Equal("你好", zh);
    }

    [Fact]
    public void Trim_match_works()
    {
        Assert.True(TranslationManager.TryGet("  Hello  ", out var zh));
        Assert.Equal("你好", zh);
    }

    // Key contains brackets → exact match wins; no bracket-stripping occurs
    [Fact]
    public void Bracket_exact_match_wins()
    {
        Assert.True(TranslationManager.TryGet("[Empty Slot]", out var zh));
        Assert.Equal("空槽位", zh);
    }

    // Key has NO brackets → bracket-strip branch unwraps "[Full Slot]" → "Full Slot" → "满槽" → "[满槽]"
    [Fact]
    public void Bracket_strip_when_dict_key_has_no_brackets()
    {
        Assert.True(TranslationManager.TryGet("[Full Slot]", out var zh));
        Assert.Equal("[满槽]", zh);
    }

    // _dictLower fallback: "hello" != "Hello" (Ordinal _dict misses), but _dictLower hits
    [Fact]
    public void CaseInsensitive_match_works()
    {
        Assert.True(TranslationManager.TryGet("hello", out var zh));
        Assert.Equal("你好", zh);
    }

    // _meta.collect_untranslated = false → CollectionEnabled must be false
    [Fact]
    public void Collection_flag_reflects_meta()
    {
        Assert.False(TranslationManager.CollectionEnabled);
    }

    [Fact]
    public void Noparse_prefix_is_stripped_and_restored()
    {
        var s = "<noparse></noparse>Hello";
        Assert.Equal("<noparse></noparse>你好", TranslationManager.TranslateOrSelf(s));
    }

    [Fact]
    public void Leading_color_tag_is_stripped_for_lookup()
    {
        var s = "<color=#FFF>Hello</color>";
        Assert.True(TranslationManager.TryGetRichText(s, out var res));
        Assert.Equal("<color=#FFF>你好</color>", res);
    }

    // TryGetRichText choice-number branch: tags present, inner starts with "1.  ", rest translates
    [Fact]
    public void Choice_number_prefix_is_stripped()
    {
        // inner = "1.  Go to the boiler room"; dict has "Go to the boiler room":"前往锅炉房"
        var s = "<color=#FFF>1.  Go to the boiler room</color>";
        Assert.True(TranslationManager.TryGetRichText(s, out var res));
        Assert.Equal("<color=#FFF>1.  前往锅炉房</color>", res);
    }

    [Fact]
    public void Unknown_text_returns_self()
    {
        Assert.Equal("Nonexistent line", TranslationManager.TranslateOrSelf("Nonexistent line"));
    }

    // 缓存命中：已知翻译连续调用两次结果一致
    [Fact]
    public void Cache_hit_returns_consistent_result()
    {
        var first = TranslationManager.TranslateOrSelf("Hello");
        var second = TranslationManager.TranslateOrSelf("Hello");
        Assert.Equal("你好", first);
        Assert.Equal(first, second);
    }

    // 缓存未命中（输入返回自身）：未知文本连续调用两次结果一致
    [Fact]
    public void Cache_miss_returns_consistent_result()
    {
        var first = TranslationManager.TranslateOrSelf("No such entry XYZ_unique");
        var second = TranslationManager.TranslateOrSelf("No such entry XYZ_unique");
        Assert.Equal("No such entry XYZ_unique", first);
        Assert.Equal(first, second);
    }
}
