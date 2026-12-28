// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Meltype Contributors

using Meltype.Dictionary;
using Meltype.Engines;
using Meltype.Learning;
using static Meltype.DevTools.TypingHarness;

namespace Meltype.Tests;

/// <summary>Zenzai の答えより前に並ぶ候補に、前に並べた理由の注記を付ける。</summary>
public static class ZenzaiReasonTests
{
    /// <summary>読み → Zenzai の答え。</summary>
    private static SplitConverter Zenzai(params (string Reading, string Text)[] answers) =>
        new(answers.ToDictionary(a => a.Reading, a => (ConversionClause[])[new(a.Reading, a.Text, a.Text) { Candidates = [a.Text] }]));

    private static CandidateNote Note(Keyboard k, string candidate)
    {
        var view = k.Host.View!;
        var index = view.Candidates.ToList().IndexOf(candidate);
        Assert.True(index >= 0, $"{candidate} が無い: {string.Join(" ", view.Candidates)}");
        return view.Notes?[index] ?? CandidateNote.None;
    }

    /// <summary>candidate が理由 reason の注記付きで Zenzai の答え zenzai より前に並ぶ。</summary>
    private static void AssertAbove(Keyboard k, string candidate, CandidateNote reason, string zenzai)
    {
        var candidates = k.Host.View!.Candidates.ToList();
        Assert.True(reason == Note(k, candidate), $"{candidate}: " + string.Join(" ", candidates.Zip(k.Host.View.Notes ?? [])));
        Assert.Equal(CandidateNote.Zenzai, Note(k, zenzai));
        Assert.True(candidates.IndexOf(candidate) < candidates.IndexOf(zenzai), string.Join(" ", candidates));
    }

    [Fact]
    public static void LearnedByTheEngine()
    {
        var history = new ConversionHistory(null);
        history.Remember("そう", "層");
        var k = new Keyboard(history: history, converter: Zenzai(("そう", "総")));
        k.Type("sou ");
        AssertAbove(k, "層", CandidateNote.Learned, "総");
    }

    [Fact]
    public static void LearnedByMeltype()
    {
        var added = new ConversionHistory(null);
        added.Remember("そう", "層");
        var k = new Keyboard(added: added, converter: Zenzai(("そう", "総")));
        k.Type("sou ");
        AssertAbove(k, "層", CandidateNote.Learned, "総");
    }

    [Fact]
    public static void LearnedReadingThatTheEngineSplits()
    {
        var history = new ConversionHistory(null);
        history.Remember("ごじ", "誤字");
        var k = new Keyboard(history: history, converter: new SplitConverter(new() { ["ごじ"] = [new("ご", "五", "五"), new("じ", "時", "時")] }));
        k.Type("goji ");
        AssertAbove(k, "誤字", CandidateNote.Learned, "五時");
    }

    [Fact]
    public static void ContextCue()
    {
        var k = new Keyboard(converter: Zenzai(("あつい", "厚い")));
        k.Host.Document = "気温が";
        k.Type("atui ");
        AssertAbove(k, "暑い", CandidateNote.Context, "厚い");
    }

    [Fact]
    public static void KnownMistake()
    {
        var k = new Keyboard(converter: Zenzai(("から", "～")));
        k.Type("kara ");
        AssertAbove(k, "から", CandidateNote.Fix, "～");
    }

    [Fact]
    public static void UserDictionaryWord_WhenLearnedWordIsFirst()
    {
        var history = new ConversionHistory(null);
        history.Remember("そう", "層");
        var words = new UserDictionary(null);
        words.Add("そう", "ソウ社");
        var k = new Keyboard(history: history, userDictionary: words, converter: Zenzai(("そう", "総")));
        k.Type("sou ");
        AssertAbove(k, "ソウ社", CandidateNote.UserDictionary, "総");
    }

    [Fact]
    public static void ChosenBeforeTypingOn()
    {
        var converter = new SplitConverter(new()
        {
            ["そう"] = [new("そう", "総", "総")],
            ["そうが"] = [new("そう", "総", "総"), new("が", "が", "が")],
        });
        var k = new Keyboard(converter: converter) { ContinueAfterConversion = true, Learning = false };
        k.Type("sou ");
        while (string.Concat(k.Host.View!.Clauses!) != "ソウ") k.Type(" ");
        k.Type("ga ");
        AssertAbove(k, "ソウ", CandidateNote.Chosen, "総");
    }

    /// <summary>補助辞書の語と、変換エンジンの答えの前に足すユーティリティ変換の候補。</summary>
    [Fact]
    public static void WordsMeltypeAdds()
    {
        var history = new ConversionHistory(null);
        history.Remember("おとげー", "乙芸");
        var dictionary = new Keyboard(history: history, converter: Zenzai(("おとげー", "乙ゲー")));
        dictionary.Type("otoge- ");
        AssertAbove(dictionary, "音ゲー", CandidateNote.Dictionary, "乙ゲー");

        var utility = new Keyboard(converter: Zenzai(("ごんべんにふるとり", "言偏にふるとり")));
        utility.Type("gonnbennnifurutori ");
        AssertAbove(utility, "誰", CandidateNote.Utility, "言偏にふるとり");
    }

    [Fact]
    public static void NothingAboveZenzai_HasNoReason()
    {
        var words = new UserDictionary(null);
        words.Add("そう", "ソウ社");
        var k = new Keyboard(userDictionary: words, converter: Zenzai(("そう", "総")));
        k.Type("sou ");
        Assert.Equal("総", k.Host.View!.Candidates[0]);
        Assert.Equal(CandidateNote.None, Note(k, "ソウ社"));
    }

    [Fact]
    public static void WithoutZenzai_HasNoReason()
    {
        var history = new ConversionHistory(null);
        history.Remember("そう", "層");
        var k = new Keyboard(history: history, converter: new SplitConverter(new() { ["そう"] = [new("そう", "総") { Candidates = ["総"] }] }));
        k.Type("sou ");
        Assert.Equal(CandidateNote.None, Note(k, "層"));
    }

    /// <summary>変換エンジンに頼むために付けた ？ と前の英数字の語は、Zenzai の答えからも外す。</summary>
    [Fact]
    public static void ZenzaiAnswer_LosesTheAddedMarkAndHead()
    {
        var mark = new Keyboard(converter: Zenzai(("そう？", "総？")));
        mark.Type("sou? ");
        Assert.Equal(CandidateNote.Zenzai, Note(mark, "総"));

        var head = new Keyboard(converter: Zenzai(("2026ねん", "2026年")));
        head.Host.Document = "2026";
        head.Type("nenn ");
        Assert.Equal(CandidateNote.Zenzai, Note(head, "年"));
    }
}
