// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Meltype Contributors

using Meltype.Conversion.Engines;
using Meltype.Input;
using Meltype.Learning;
using static Meltype.DevTools.TypingHarness;

namespace Meltype.Tests;

/// <summary>/ で区切って打った人名を、区切りが ・ の 1 つの文節にする (<see cref="Meltype.Conversion.MiddleDotNames"/>)。答えは Mozc と同じ形の偽物。</summary>
public static class MiddleDotNamesTests
{
    private sealed class NameConverter : TestConverter
    {
        public override IReadOnlyList<ConversionClause>? ConvertClauses(string hiragana, string? before) => hiragana switch
        {
            "いーろんますく" => [Clause("いーろんますく", "イーロン・マスク", "イーロンマスク", "Elon Musk")],
            "いーろんますくは" => [Clause("いーろんますくは", "イーロン・マスクは", "イーロンマスクは")],
            "まりーあんとわねっと" => [Clause("まりーあんとわねっと", "マリーアントワネット", "マリー・アントワネット")],
            "おんおふ" => [Clause("おんおふ", "オンオフ", "オン・オフ")],
            "いーろん" => [Clause("いーろん", "イーロン")],
            "ますく" => [Clause("ますく", "マスク")],
            "おん" => [Clause("おん", "オン")],
            "おふ" => [Clause("おふ", "オフ")],
            _ => null,
        };

        private static ConversionClause Clause(string reading, params string[] candidates) => new(reading, candidates[0]) { Candidates = candidates };
    }

    private static Keyboard Typed(string typed, bool live = false, string? slash = null, ConversionHistory? history = null)
    {
        var k = new Keyboard(live: live, history: history, converter: new NameConverter());
        if (slash is not null) k.Symbols["/"] = slash;
        k.Type(typed);
        return k;
    }

    [Theory]
    [InlineData(null)]
    [InlineData("/")]
    [InlineData("・")]
    public static void Name_IsJoinedByAMiddleDot_WhateverTheSlashSetting(string? slash)
    {
        foreach (var (typed, expected) in new[] { ("i-ronn/masuku", "イーロン・マスク"), ("i-ronn/masukuha", "イーロン・マスクは") })
        {
            Assert.Equal(expected, Typed(typed + "\n", live: true, slash: slash).Host.Document);
            Assert.Equal(expected, Typed(typed + " \n", slash: slash).Host.Document);
        }
    }

    [Fact]
    public static void WordsWhoseFirstCandidateHasNoMiddleDot_KeepTheSlash()
    {
        Assert.Equal("オン/オフ", Typed("onn/ofu\n", live: true).Host.Document);
        Assert.Equal("オン/オフ", Typed("onn/ofu \n").Host.Document);
    }

    [Fact]
    public static void Kana_StaysAsTyped_WithoutConversion() => Assert.Equal("いーろん/ますく", Typed("i-ronn/masuku\n").Host.Document);

    [Fact]
    public static void SlashForm_IsTheNextCandidate_AndIsRemembered()
    {
        var history = new ConversionHistory(null);
        var k = Typed("i-ronn/masuku ", history: history);
        Assert.Equal("イーロン・マスク", k.Host.View!.Candidates[0]);
        Assert.Equal("イーロン/マスク", k.Host.View!.Candidates[1]);
        k.Type(" \n");
        Assert.Equal("イーロン/マスク", k.Host.Document);
        Assert.Equal("イーロン/マスク", Typed("i-ronn/masuku\n", live: true, history: history).Host.Document);
    }
}
