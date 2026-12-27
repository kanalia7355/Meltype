// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Meltype Contributors

namespace Meltype.Dictionary;

/// <summary>候補に付ける注記の種類。</summary>
public enum CandidateNote
{
    None,
    HalfWidth,
    FullWidth,
    Translation,
    Zenzai,
    // ここから下は、候補を Zenzai の答えより前に並べた理由
    Learned,
    Context,
    Fix,
    UserDictionary,
    Dictionary,
    Utility,
    Chosen,
}

public static class CandidateNoteExtensions
{
    /// <summary>注記を表示用の文字列へ変換する。None は null を返す。</summary>
    public static string? ToDisplayText(this CandidateNote note) => note switch
    {
        CandidateNote.None => null,
        CandidateNote.HalfWidth => "半角",
        CandidateNote.FullWidth => "全角",
        CandidateNote.Translation => "英訳",
        CandidateNote.Zenzai => "Zenzai",
        CandidateNote.Learned => "学習",
        CandidateNote.Context => "文脈",
        CandidateNote.Fix => "補正",
        CandidateNote.UserDictionary => "ユーザー辞書",
        CandidateNote.Dictionary => "辞書",
        CandidateNote.Utility => "ユーティリティ",
        CandidateNote.Chosen => "選択済み",
        _ => throw new ArgumentOutOfRangeException(nameof(note), note, "候補の注記が不正です。"),
    };
}
