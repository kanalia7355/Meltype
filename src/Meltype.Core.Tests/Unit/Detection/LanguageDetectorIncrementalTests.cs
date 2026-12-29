// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Meltype Contributors

using Meltype.Config;
using Meltype.Detection;
using Meltype.Engine.Detection;

namespace Meltype.Tests;

public static class LanguageDetectorIncrementalTests
{
    private static LanguageDetector CreateDetector()
    {
        var romaji = LanguageEngine.LoadRomaji(null, RomajiTable.Standard);
        var lexicon = LanguageEngine.LoadLexicon(null, romaji);
        return new LanguageEngine(lexicon, romaji).Detector;
    }

    private static string FormatWords(KeyReading reading, string raw) =>
        string.Join("|", reading.Words.Select(w => $"{raw[w.Start..w.End]}:{w.Kind.ToString()[0]}({w.Surface})"));

    private static bool SameWords(KeyReading a, KeyReading b)
    {
        if (a.Cost != b.Cost || a.Words.Count != b.Words.Count) return false;
        for (int i = 0; i < a.Words.Count; i++)
        {
            var x = a.Words[i];
            var y = b.Words[i];
            if (x.Start != y.Start || x.End != y.End || x.Kind != y.Kind || x.Surface != y.Surface
                || x.Cost != y.Cost || x.Reading != y.Reading || x.IsHyphen != y.IsHyphen || x.IsLaughter != y.IsLaughter
                || !x.LoneNs.SequenceEqual(y.LoneNs))
                return false;
        }
        return true;
    }

    private static void AssertIncrementalMatchesFull(LanguageDetector inc, LanguageDetector fresh, string input, DetectionOptions? options = null, bool alsoBackspace = false)
    {
        inc.ReadWords("\t");
        for (int len = 1; len <= input.Length; len++)
        {
            var prefix = input[..len];
            var a = inc.ReadWords(prefix, options);
            fresh.ReadWords("\t");
            var b = fresh.ReadWords(prefix, options);
            if (!SameWords(a, b))
                Assert.Fail($"Mismatch at len={len} '{prefix}':\n  inc ({a.Cost}):  {FormatWords(a, prefix)}\n  full ({b.Cost}): {FormatWords(b, prefix)}");
        }
        if (!alsoBackspace) return;
        for (int len = input.Length - 1; len >= 1; len--)
        {
            var prefix = input[..len];
            var a = inc.ReadWords(prefix, options);
            fresh.ReadWords("\t");
            var b = fresh.ReadWords(prefix, options);
            if (!SameWords(a, b))
                Assert.Fail($"Mismatch on backspace len={len} '{prefix}':\n  inc ({a.Cost}):  {FormatWords(a, prefix)}\n  full ({b.Cost}): {FormatWords(b, prefix)}");
        }
    }

    [Fact]
    public static void IncrementalReadWords_MatchesFull_OnVerbatimTokenAcrossSplit()
    {
        var inc = CreateDetector();
        var fresh = CreateDetector();
        foreach (var input in new[]
        {
            "16bukyuufu,kurumanoki-wotenchouniwatasusiterunner.me",
            "kyouhananika,16bukyuufu,kurumanoki-wotenchouniwatasusiterunner.me",
            "kyouhaiitenkidesunemaa,I see, a man,kanntoukousinnetubinnohutayabeekangense",
            "jirasarerutanchounakyokuonnatsu anmgpt4obogowasha unix Python no reposuneawotsukauyakkyokudekyokuganagarete",
            "ZenzaiSystem.Collections.Generic rate8bit jirasarerumegaitai[]makesitey2kwo,kanojotoura",
            "avaloniawotsukaua-nboknotasukukagakumeta koreurisurukeirinhounqrsehonobonoxfceyonndakore.NETdeinclude,-v,hideminneseibikikorehaASP.NET",
            "verylongallletterfilenamewithoutanyspaceorpunctuationatallinthemiddle.txt",
        })
        {
            AssertIncrementalMatchesFull(inc, fresh, input, alsoBackspace: true);
        }
        AssertIncrementalMatchesFull(
            inc,
            fresh,
            "kurumanoki-wotenchouniwatasusiterunnera,kyouhamuzukashiikadainitorikundeiruga,sorehaASP.NET",
            new DetectionOptions { TextBefore = "昨日はGitHub " },
            alsoBackspace: true);
    }

    [Fact]
    public static void IncrementalReadWords_MatchesFull_OnConcatenatedCases()
    {
        var casesDir = Path.Combine(AppContext.BaseDirectory, "Typing");
        if (!Directory.Exists(casesDir))
            casesDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Typing"));
        var inputs = new List<string>();
        foreach (var file in Directory.EnumerateFiles(casesDir, "*.tsv", SearchOption.AllDirectories))
        {
            if (file.EndsWith(".skip.tsv", StringComparison.Ordinal)) continue;
            foreach (var line in File.ReadLines(file))
            {
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#')) continue;
                var tab = line.IndexOf('\t');
                if (tab <= 0) continue;
                var raw = line[..tab].Trim();
                if (raw.Length > 0 && raw.All(c => c is >= ' ' and <= '~'))
                    inputs.Add(raw);
            }
        }
        Assert.True(inputs.Count > 100, $"Expected >100 TSV inputs, got {inputs.Count}");

        var rng = new Random(42);
        var mismatches = new List<string>();
        int totalPrefixes = 0;
        var inc = CreateDetector();
        var fresh = CreateDetector();
        for (int s = 0; s < 12; s++)
        {
            var sb = new System.Text.StringBuilder();
            while (sb.Length < 140)
            {
                if (sb.Length > 0 && rng.Next(4) == 0) sb.Append(rng.Next(2) == 0 ? "," : " ");
                sb.Append(inputs[rng.Next(inputs.Count)]);
            }
            var sentence = sb.ToString();
            // Reset incremental cache by alternating with a non-matching sentinel
            inc.ReadWords("\t");
            for (int len = 1; len <= sentence.Length; len++)
            {
                totalPrefixes++;
                var prefix = sentence[..len];
                var a = inc.ReadWords(prefix);
                fresh.ReadWords("\t");
                var b = fresh.ReadWords(prefix);
                if (!SameWords(a, b))
                {
                    if (mismatches.Count < 25)
                        mismatches.Add($"[s={s},len={len}] {prefix}\n  inc ({a.Cost}):  {FormatWords(a, prefix)}\n  full ({b.Cost}): {FormatWords(b, prefix)}");
                    break;
                }
            }
        }
        Assert.True(mismatches.Count == 0, $"{mismatches.Count} mismatched sentences out of 12 ({totalPrefixes} prefixes):\n" + string.Join("\n\n", mismatches));
    }
}
