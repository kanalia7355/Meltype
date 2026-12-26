// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Meltype Contributors

using System.Collections.Frozen;
using System.Text;

namespace Meltype.Config;

/// <summary>
/// 設定「記号の合成」の字の、名前 (Name)・使う場面や意味 (Usage)・LaTeX のコマンド (Latex)。見た目の似た字 (≤ と ≦、– と — と ―) を見分けるために、候補の一覧と設定画面の一覧に出す。
/// </summary>
public sealed record SymbolName(string Name, string Usage, string? Latex = null)
{
    /// <summary>候補の説明に出す文。</summary>
    public string Description => Latex is null ? Usage : $"{Usage} ({Latex})";

    private static readonly FrozenDictionary<Rune, SymbolName> All = new Dictionary<char, SymbolName>
    {
        ['→'] = new("右向き矢印", "手順・変化・写像 f: A → B", @"\to"),
        ['←'] = new("左向き矢印", "逆向きの手順、代入", @"\leftarrow"),
        ['↔'] = new("左右矢印", "双方向の関係や対応", @"\leftrightarrow"),
        ['⇒'] = new("ならば", "左が成り立てば右も成り立つ", @"\Rightarrow"),
        ['⇔'] = new("同値", "左と右が互いに成り立つ", @"\Leftrightarrow"),
        ['≠'] = new("等号否定", "等しくない", @"\neq"),
        ['≈'] = new("ほとんど等しい (二重波線)", "近似。国際的に使われる形", @"\approx"),
        ['≒'] = new("ほとんど等しい", "近似。日本の教科書などで使われる形", @"\fallingdotseq"),
        ['≔'] = new("定義", "左を右で定義する", @"\coloneqq"),
        ['±'] = new("正負符号", "プラスとマイナスの両方、誤差の範囲", @"\pm"),
        ['∓'] = new("負正符号", "± と上下の順を合わせて使う", @"\mp"),
        ['∧'] = new("及び", "論理積。両方が成り立つ", @"\land"),
        ['∨'] = new("又は", "論理和。少なくとも一方が成り立つ", @"\lor"),
        ['≉'] = new("二重波線の否定", "近似で等しくない", @"\not\approx"),
        ['↛'] = new("右向き矢印の否定", "左から右への変化や対応が無い", @"\nrightarrow"),
        ['↚'] = new("左向き矢印の否定", "右から左への変化や対応が無い", @"\nleftarrow"),
        ['↮'] = new("左右矢印の否定", "双方向の関係や対応が無い", @"\nleftrightarrow"),
        ['⇏'] = new("ならばの否定", "左が成り立っても右が成り立つとは限らない", @"\nRightarrow"),
        ['⇎'] = new("同値の否定", "左と右が同値でない", @"\nLeftrightarrow"),
        ['≰'] = new("小なりイコールの否定", "以下でない", @"\nleq"),
        ['≱'] = new("大なりイコールの否定", "以上でない", @"\ngeq"),
        ['≮'] = new("小なりの否定", "より小さくない", @"\nless"),
        ['≯'] = new("大なりの否定", "より大きくない", @"\ngtr"),
        ['∥'] = new("平行", "直線や面が平行 (AB ∥ CD)", @"\parallel"),
        ['⊥'] = new("垂直", "直線や面が直角に交わる。論理では矛盾", @"\perp、\bot"),
        ['≪'] = new("非常に小さい", "左が右よりはるかに小さい", @"\ll"),
        ['≫'] = new("非常に大きい", "左が右よりはるかに大きい", @"\gg"),
        ['《'] = new("始め二重山括弧", "書名・作品名や、強調する語を囲む"),
        ['》'] = new("終わり二重山括弧", "書名・作品名や、強調する語を囲む"),
        ['«'] = new("始めギュメ", "フランス語などの引用符"),
        ['»'] = new("終わりギュメ", "フランス語などの引用符"),
        ['≤'] = new("小なりイコール", "以下。国際的に使われる形", @"\leq"),
        ['≥'] = new("大なりイコール", "以上。国際的に使われる形", @"\geq"),
        ['≦'] = new("小なりイコール (二重線)", "以下。日本の教科書などで使われる形", @"\leqq"),
        ['≧'] = new("大なりイコール (二重線)", "以上。日本の教科書などで使われる形", @"\geqq"),
        ['‖'] = new("双柱", "ノルム ‖x‖ など", @"\|"),
        ['―'] = new("ダッシュ", "和文で、間や言い換えを表す。2 つ続けて使う"),
        ['–'] = new("en ダッシュ", "欧文で、範囲を表す (3–5)"),
        ['—'] = new("em ダッシュ", "欧文で、挿入や中断を表す"),
        ['…'] = new("三点リーダー", "省略や余韻。数式では並びの省略 a, b, …", @"\ldots"),
        ['⋯'] = new("中央の三点リーダー", "数式で、演算の省略 a + b + ⋯", @"\cdots"),
        ['⟦'] = new("始め二重角括弧", "プログラムの意味 ⟦e⟧ など", @"\llbracket"),
        ['⟧'] = new("終わり二重角括弧", "プログラムの意味 ⟦e⟧ など", @"\rrbracket"),
        ['【'] = new("始めすみ付き括弧", "見出しや、目立たせる語を囲む"),
        ['】'] = new("終わりすみ付き括弧", "見出しや、目立たせる語を囲む"),
    }.ToFrozenDictionary(p => new Rune(p.Key), p => p.Value);

    /// <summary>記号 text (…… のように同じ字を並べたものも) の名前。</summary>
    public static SymbolName? Of(string text) => Single(text) is { } rune ? All.GetValueOrDefault(rune) : null;

    /// <summary>記号 text を見分ける文字: 名前、名前の無い字は文字コード (U+22EE)。ほかの字を混ぜたものは null。</summary>
    public static string? Identifier(string text) => Of(text)?.Name ?? (Single(text) is { } rune ? $"U+{rune.Value:X4}" : null);

    private static Rune? Single(string text) => text.EnumerateRunes().Distinct().ToList() is [var rune] ? rune : null;
}
