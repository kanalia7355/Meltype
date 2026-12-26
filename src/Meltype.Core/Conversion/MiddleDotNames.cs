// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Meltype Contributors

using System.Text.RegularExpressions;
using Meltype.Conversion.Engines;
using Meltype.Libraries.Chars;

namespace Meltype.Conversion;

/// <summary>
/// / で区切って打った人名 (いーろん/ますく) を、区切りが ・ の 1 つの文節 (イーロン・マスク) にする。設定「記号の形」の / には関わらない。
/// 人名かは、/ を除いた読みの Mozc の最初の候補が、打った / と同じ所に ・ を持つかで決める。
/// 2 番目以降の候補は見ない: Mozc は並べて書く語 (オン・オフ、クライアント・サーバー) にも ・ の候補を返し、2 番目に出る人名 (マリー・アントワネット) と区別できない。
/// </summary>
internal static partial class MiddleDotNames
{
    /// <summary>読み kana の中で最初の人名の範囲と文節。無ければ (Mozc の答えがまだ届いていないときも) null。</summary>
    internal static (int Start, int End, Clause Clause)? Find(ConversionEnv env, string kana, Func<string, IReadOnlyList<ConversionClause>?> convert)
    {
        foreach (Match run in SlashedKana().Matches(kana))
        {
            var end = run.Index;
            foreach (var clause in convert(run.Value.Replace("/", "")) ?? [])
            {
                // 文節の境目の / は、どちらの文節にも入れない
                var start = kana[end] == '/' ? end + 1 : end;
                end = start;
                for (var rest = clause.Reading.Length; rest > 0; end++)
                    if (kana[end] != '/') rest--;
                var typed = kana[start..end];
                if (typed.Contains('/') && KanaChars.ToKatakana(clause.Text.Replace('・', '/')) == KanaChars.ToKatakana(typed)) return (start, end, Name(env, typed, clause));
            }
        }
        return null;
    }

    private static Clause Name(ConversionEnv env, string typed, ConversionClause answer)
    {
        Clause name = new Clause.Japanese(typed, ClauseCandidates.Distinct([answer.Text, answer.Text.Replace('・', '/'), .. answer.Candidates ?? [], typed]))
        {
            // 一覧を持たない文節は、/ の入った読みで Mozc に候補を頼む
            EngineCandidates = answer.Candidates ?? [],
            // 打ったままの / の形を、Mozc のほかの候補 (イーロンマスク・Elon Musk) より前に出す
            Leading = 2,
        };
        return env.LearnedConversion(typed) is { } learned ? ClauseCandidates.Prefer(name, learned) : name;
    }

    [GeneratedRegex("(?<![ぁ-ゖー])[ぁ-ゖー]+(?:/[ぁ-ゖー]+)+")]
    private static partial Regex SlashedKana();
}
