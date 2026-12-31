// SPDX-License-Identifier: MIT
// Copyright (c) 2024-2026 Orlys
//
// TaiwanUtilities - Taiwan Postal Code Query Library
// Postal code data from Chunghwa Post (3+3 郵遞區號公開授權聲明; see NOTICE.md)

namespace TaiwanUtilities.Internals;

/// <summary>
/// 依比對順序收下各列規則的比對結果，挑出答案：第一條明寫這個門牌的列（<see cref="PostalRuleSet.NamedMatch"/>）；
/// 沒有時用第一條完全符合的列，再沒有時用涵蓋 1 樓的限定樓層列（<see cref="PostalRuleSet.GroundFloorMatch"/>），再來是第一條勉強符合的列；
/// 地址寫 N巷 時符合的「N之k巷」列（<see cref="PostalRuleSet.SubNumberedLaneMatch"/>）緊接在完全符合的列之後，同樣不讓給層級較淺的列；
/// 同一號的附號範圍涵蓋 N巷（<see cref="PostalRuleSet.LaneOfADoorMatch"/>）排在最後。
/// </summary>
/// <remarks>
/// 兩列都涵蓋一個門牌時，SCOOP 明寫這個門牌的列（「單 351號以下」對 351號）比只是涵蓋它的列（「單 305號至 361號」）優先，
/// 和中華郵政官方查詢的答案一致；都沒寫到時用比對順序，窄的在前。
/// 明寫門牌的列只會在地址所在的層級，所以完全符合的列之後遇到所在層級較淺的列就停；
/// 涵蓋 1 樓的列出現後也一樣：地址就在那條巷裡，路段的列只是概括。
/// 同一層級之後若有完全符合的列，仍用那一列（「83號 1樓」之後的「單  83號以下」）。
/// <see cref="PostalRuleSet.TryMatch"/> 與產生器的自我檢查共用這個挑法，兩邊才不會分岔。
/// rall1 推不出官方答案的門牌不經過這裡：<see cref="PostalRuleSet.TryMatch"/> 先比官方答案表（tools/postal/Postal.Builder/OfficialAnswers.tsv）。
/// </remarks>
internal struct PostalMatchPicker
{
    // 都存「位置 + 1」，讓預設值 0 代表還沒有
    private int _picked;
    private int _exact;
    private int _exactDepth;
    private int _groundFloor;
    private int _groundFloorDepth;
    private int _weak;
    private int _subNumberedLane;
    private int _subNumberedLaneDepth;
    private int _laneOfADoor;

    /// <summary>挑中的列位置；沒有任何列符合時為 -1。</summary>
    internal readonly int Result
    {
        get
        {
            var picked = (_picked != 0) ? _picked : ((_exact != 0) ? _exact : ((_subNumberedLane != 0) ? _subNumberedLane : ((_groundFloor != 0) ? _groundFloor : ((_weak != 0) ? _weak : _laneOfADoor))));
            return picked - 1;
        }
    }

    /// <summary>依序交出下一列的比對結果與 RuleFlags；回傳 <see langword="true"/> 時答案已定，不必再看後面的列。</summary>
    internal bool Offer(int index, int match, int flags)
    {
        var depth = PostalRuleSet.GetDepth(flags);
        if ((_exact != 0) && (depth < _exactDepth))
        {
            _picked = _exact;
            return true;
        }

        if ((_subNumberedLane != 0) && (depth < _subNumberedLaneDepth))
        {
            _picked = _subNumberedLane;
            return true;
        }

        if ((_groundFloor != 0) && (depth < _groundFloorDepth))
        {
            _picked = _groundFloor;
            return true;
        }

        if (match == PostalRuleSet.NamedMatch)
        {
            _picked = index + 1;
            return true;
        }

        if ((match == PostalRuleSet.ExactMatch) && (_exact == 0))
        {
            _exact = index + 1;
            _exactDepth = depth;
        }
        else if ((match == PostalRuleSet.GroundFloorMatch) && (_groundFloor == 0))
        {
            _groundFloor = index + 1;
            _groundFloorDepth = depth;
        }
        else if ((match == PostalRuleSet.WeakMatch) && (_weak == 0))
        {
            _weak = index + 1;
        }
        else if ((match == PostalRuleSet.SubNumberedLaneMatch) && (_subNumberedLane == 0))
        {
            _subNumberedLane = index + 1;
            _subNumberedLaneDepth = depth;
        }
        else if ((match == PostalRuleSet.LaneOfADoorMatch) && (_laneOfADoor == 0))
        {
            _laneOfADoor = index + 1;
        }

        return false;
    }
}
