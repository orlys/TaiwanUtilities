// SPDX-License-Identifier: MIT
// Copyright (c) 2024-2026 Orlys
//
// TaiwanUtilities - Taiwan Postal Code Query Library
// Postal code data from Chunghwa Post (3+3 郵遞區號公開授權聲明; see NOTICE.md)

namespace TaiwanUtilities.Internals;

/// <summary>
/// 依比對順序收下各列規則的比對結果，挑出答案：第一條完全符合的列；沒有時用涵蓋 1 樓的限定樓層列
/// （<see cref="PostalRuleSet.GroundFloorMatch"/>），再沒有才用第一條勉強符合的列。
/// </summary>
/// <remarks>
/// 涵蓋 1 樓的列出現後，遇到所在層級較淺的列（巷裡的列之後的路段列）就停：地址就在那條巷裡，路段的列只是概括。
/// 同一層級之後若有完全符合的列，仍用那一列（「83號 1樓」之後的「單  83號以下」）。
/// <see cref="PostalRuleSet.TryMatch"/> 與產生器的自我檢查共用這個挑法，兩邊才不會分岔。
/// </remarks>
internal struct PostalMatchPicker
{
    // 都存「位置 + 1」，讓預設值 0 代表還沒有
    private int _picked;
    private int _groundFloor;
    private int _groundFloorDepth;
    private int _weak;

    /// <summary>挑中的列位置；沒有任何列符合時為 -1。</summary>
    internal readonly int Result
    {
        get
        {
            var picked = (_picked != 0) ? _picked : ((_groundFloor != 0) ? _groundFloor : _weak);
            return picked - 1;
        }
    }

    /// <summary>依序交出下一列的比對結果與 RuleFlags；回傳 <see langword="true"/> 時答案已定，不必再看後面的列。</summary>
    internal bool Offer(int index, int match, int flags)
    {
        var depth = PostalRuleSet.GetDepth(flags);
        if ((_groundFloor != 0) && (depth < _groundFloorDepth))
        {
            _picked = _groundFloor;
            return true;
        }

        if (match == PostalRuleSet.ExactMatch)
        {
            _picked = index + 1;
            return true;
        }

        if ((match == PostalRuleSet.GroundFloorMatch) && (_groundFloor == 0))
        {
            _groundFloor = index + 1;
            _groundFloorDepth = depth;
        }
        else if ((match == PostalRuleSet.WeakMatch) && (_weak == 0))
        {
            _weak = index + 1;
        }

        return false;
    }
}
