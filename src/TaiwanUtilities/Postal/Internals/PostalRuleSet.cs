// SPDX-License-Identifier: MIT
// Copyright (c) 2024-2026 Orlys
//
// TaiwanUtilities - Taiwan Postal Code Query Library
// Postal code data from Chunghwa Post (3+3 郵遞區號公開授權聲明; see NOTICE.md)

namespace TaiwanUtilities.Internals;

using System.Numerics;
using System.Runtime.CompilerServices;

#if NET8_0_OR_GREATER
using System.Runtime.Intrinsics;
#endif

/// <summary>
/// 一組投遞規則的視圖（8 bytes）：指向 PostalData 全域 SoA 陣列的切片。
/// 規則資料本體存放於 PE .rdata（primitive array initializer → RVA blob），
/// 此結構不持有任何陣列。
/// </summary>
internal readonly struct PostalRuleSet
{
    public readonly int Offset;
    public readonly int Count;

    public PostalRuleSet(int offset, int count)
    {
        Offset = offset;
        Count = count;
    }

    // RuleFlags 位元佈局：bit0 = HasLane, bit1 = HasAlley, bits2-3 = EvenOdd(0=不限,1=單,2=雙), bit4 = CoversSubstreets,
    // bit5 = 起點是巷弄, bit6 = 迄點是巷弄, bit7 = 限定樓層
    private const byte FlagLane  = 1;
    private const byte FlagAlley = 2;
    private const int  EvenOddShift = 2;
    private const int  EvenOddMask  = 3;
    private const byte FlagCoversSubstreets = 16;
    private const byte FlagStartsAtSubstreet = 32;
    private const byte FlagEndsAtSubstreet = 64;
    private const byte FlagFloor = 128;

    /// <summary><see cref="Verify"/> 的結果：不符。</summary>
    internal const int NoMatch = 0;

    /// <summary><see cref="Verify"/> 的結果：地址在 N巷，這列是同一號的附號範圍（「N號至 N之k號」「N號含附號」）；N巷 歸涵蓋 N號 的路段範圍，沒有任何別列符合時才用這列。</summary>
    internal const int LaneOfADoorMatch = 5;

    /// <summary><see cref="Verify"/> 的結果：地址寫 N巷（N弄），這列是「N之k巷」（「N之k弄」）的列而且涵蓋這個門牌。rall1 的 LANE（ALLEY）欄位是 N、附號另記在 LANE11（ALLEY11），官方查詢只寫 N巷（N弄）時也比對到這些列：
    /// 和巷裡的列一樣比涵蓋 N號 的路段範圍優先，只讓給同一層級明寫 N巷 的完全符合列（見 <see cref="PostalMatchPicker"/>）。</summary>
    internal const int SubNumberedLaneMatch = 6;

    /// <summary><see cref="Verify"/> 的結果：只在端點上、且單位不同（「N號」對上「N巷以上」），或規則限定樓層而地址沒寫或不在那些樓層；沒有更好的規則時才用。</summary>
    internal const int WeakMatch = 1;

    /// <summary><see cref="Verify"/> 的結果：地址沒寫樓層，這列限定的樓層含 1 樓；比勉強符合的列優先，也不讓給所在層級較淺的列（見 <see cref="PostalMatchPicker"/>）。</summary>
    internal const int GroundFloorMatch = 2;

    /// <summary><see cref="Verify"/> 的結果：符合。</summary>
    internal const int ExactMatch = 3;

    /// <summary><see cref="Verify"/> 的結果：符合，而且這列的 SCOOP 明寫了這個門牌（範圍的起點或迄點就是它）；比只是落在範圍裡的列優先。</summary>
    internal const int NamedMatch = 4;

    /// <summary>規則所在層級的深度：路段 0、弄 1、巷 2、巷弄 3。</summary>
    internal static int GetDepth(int flags)
    {
        return (((flags & FlagLane) != 0) ? 2 : 0) + (((flags & FlagAlley) != 0) ? 1 : 0);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)] public bool HasLane(int i)      => (PostalData.RuleFlags[Offset + i] & FlagLane) != 0;
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public bool HasAlley(int i)     => (PostalData.RuleFlags[Offset + i] & FlagAlley) != 0;
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public int  EvenOdd(int i)      => (PostalData.RuleFlags[Offset + i] >> EvenOddShift) & EvenOddMask;
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public int  NumberStart(int i)  => PostalData.NumberStarts[Offset + i];
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public int  NumberEnd(int i)    => PostalData.NumberEnds[Offset + i];
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public int  LaneStart(int i)    => PostalData.LaneStarts[Offset + i];
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public int  LaneEnd(int i)      => PostalData.LaneEnds[Offset + i];
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public int  AlleyStart(int i)   => PostalData.AlleyStarts[Offset + i];
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public int  AlleyEnd(int i)     => PostalData.AlleyEnds[Offset + i];
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public int  SubStart(int i)     => PostalData.SubStarts[Offset + i];
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public int  SubEnd(int i)       => PostalData.SubEnds[Offset + i];
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public int  FloorStart(int i)   => PostalData.FloorStarts[Offset + i];
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public int  FloorEnd(int i)     => PostalData.FloorEnds[Offset + i];
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public int  ZipCodeIndex(int i) => PostalData.ZipIdx[Offset + i];
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public int  DeptIndex(int i)    => PostalData.DeptIdx[Offset + i];
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public int  OfficeIndex(int i)  => PostalData.OfficeIdx[Offset + i];
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public int  ScopeIndex(int i)   => PostalData.ScopeIdx[Offset + i];

    /// <summary>依比對順序找出涵蓋此門牌的規則，挑法見 <see cref="PostalMatchPicker"/>。</summary>
    /// <param name="laneSub">巷的附號（「439之17巷」的 17），沒有附號時為 0；<paramref name="alleySub"/> 同理。</param>
    /// <param name="floor">樓層，地下為負；沒寫樓層時為 0。</param>
    /// <param name="index">命中規則在此規則組內的位置（官方答案的列在組外，位置不小於 <see cref="Count"/>）；找不到時為 -1。</param>
    /// <remarks>
    /// 先比這條路的官方答案（產生器從 tools/postal/Postal.Builder/OfficialAnswers.tsv 編入，接在所有路段的規則之後）：
    /// 中華郵政官方查詢的門牌層級答案，rall1 的投遞規則推不出來。完全符合、明寫這個門牌，或沒寫樓層時涵蓋 1 樓就用它，
    /// 郵遞區號空白代表官方查不到 3+3。寫「全」的列和 rall1 一樣連同其中的巷弄；有端點的範圍只收地址就在該列那一層的門牌，範圍裡的巷弄照 rall1；
    /// 表自己的「各巷全」收這條路的每一條巷，連同巷裡的弄。
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool TryMatch(int number, int subNumber, int lane, int laneSub, int alley, int alleySub, int floor, out int index)
    {
        var official = System.Array.BinarySearch(PostalData.OfficialAnswerRuleSets, Offset);
        if (official >= 0)
        {
            for (var k = PostalData.OfficialAnswerRuleOffsets[official]; k < PostalData.OfficialAnswerRuleOffsets[official + 1]; k++)
            {
                var match = ScalarVerify(k - Offset, number, subNumber, lane, laneSub, alley, alleySub, floor);
                if ((match == ExactMatch) || (match == NamedMatch) || (match == GroundFloorMatch))
                {
                    var hasZipCode = PostalData.ZipCodePool[ZipCodeIndex(k - Offset)].Length > 0;
                    index = hasZipCode ? (k - Offset) : -1;
                    return hasZipCode;
                }
            }
        }

        int count = Count;
        int i = 0;
        var picker = new PostalMatchPicker();

#if NET8_0_OR_GREATER
        // 預篩只比門牌號；地址在巷弄裡時，路段規則比的是巷弄號，只能逐條驗證
        if (Vector256.IsHardwareAccelerated && (count >= 8) && (lane == 0) && (alley == 0))
        {
            var vNum = Vector256.Create(number);
            for (; i <= count - 8; i += 8)
            {
                var starts = Vector256.LoadUnsafe(ref PostalData.NumberStarts[Offset + i]);
                var ends   = Vector256.LoadUnsafe(ref PostalData.NumberEnds[Offset + i]);
                uint mask  = (uint)(Vector256.GreaterThanOrEqual(vNum, starts)
                                  & Vector256.LessThanOrEqual(vNum, ends))
                                  .ExtractMostSignificantBits();

                while (mask != 0)
                {
                    int bit = BitOperations.TrailingZeroCount(mask);
                    int idx = i + bit;
                    if (picker.Offer(idx, ScalarVerify(idx, number, subNumber, lane, laneSub, alley, alleySub, floor), PostalData.RuleFlags[Offset + idx]))
                    {
                        index = picker.Result;
                        return true;
                    }

                    mask &= mask - 1;
                }
            }
        }
#endif

        for (; i < count; i++)
        {
            if (picker.Offer(i, ScalarVerify(i, number, subNumber, lane, laneSub, alley, alleySub, floor), PostalData.RuleFlags[Offset + i]))
            {
                index = picker.Result;
                return true;
            }
        }

        index = picker.Result;
        return index >= 0;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private int ScalarVerify(int i, int number, int subNumber, int lane, int laneSub, int alley, int alleySub, int floor)
    {
        var flags = PostalData.RuleFlags[Offset + i];
        GetPrefixSubs(flags, Offset + i, out var ruleLaneSub, out var ruleAlleySub);
        return Verify(
            flags,
            NumberStart(i), NumberEnd(i), LaneStart(i), LaneEnd(i), AlleyStart(i), AlleyEnd(i),
            SubStart(i), SubEnd(i), FloorStart(i), FloorEnd(i), ruleLaneSub, ruleAlleySub,
            number, subNumber, lane, laneSub, alley, alleySub, floor);
    }

    /// <summary>前綴巷弄的附號（「439之17巷」的 17）；全台只有十幾列，存在依全域索引排序的稀疏表。</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void GetPrefixSubs(int flags, int ruleIndex, out int laneSub, out int alleySub)
    {
        laneSub = 0;
        alleySub = 0;
        if ((flags & (FlagLane | FlagAlley)) == 0)
        {
            return;
        }

        var k = System.Array.BinarySearch(PostalData.SubstreetSubRules, ruleIndex);
        if (k >= 0)
        {
            laneSub = PostalData.LaneSubs[k];
            alleySub = PostalData.AlleySubs[k];
        }
    }

    /// <summary>一條規則是否涵蓋此門牌；產生器也用它檢查編出來的規則。</summary>
    /// <returns><see cref="NoMatch"/>、<see cref="LaneOfADoorMatch"/>、<see cref="SubNumberedLaneMatch"/>、<see cref="WeakMatch"/>、<see cref="GroundFloorMatch"/>、<see cref="ExactMatch"/> 或 <see cref="NamedMatch"/>。</returns>
    /// <remarks>
    /// 巷號、弄號與門牌號共用同一條號碼序列：「雙 172巷以上」涵蓋 172號、180號，也涵蓋 172巷 整條巷。
    /// 地址在規則所在層級之下還有巷弄時，只有涵蓋巷弄的範圍規則（全、以上、以下、跨號的至）能收，比的是那個巷弄號；
    /// 單一門牌與同號附號範圍只收該層級的門牌。附號只在範圍端點上比較。
    /// 「N號」與「N巷」在序列上同一個位置，郵局兩種排法都有（「連 101號以下」「連 101巷以上」），
    /// 所以端點單位和地址不同時只算勉強符合，同號另有單位相同的規則就讓給它。
    /// 限定樓層的列（「83號 1樓」）在地址不在那些樓層時只算勉強符合，讓不限樓層的列先收；
    /// 地址沒寫樓層時，含 1 樓的列算 <see cref="GroundFloorMatch"/>，其他樓層的列算勉強符合。
    /// 地址寫了附號的前綴巷弄（「439之17巷」）要和規則的附號相同；只寫「439巷」時也比「439之17巷」的規則，
    /// 完全符合時算 <see cref="SubNumberedLaneMatch"/>（和中華郵政官方查詢一致）。
    /// 巷弄落在端點上時也比附號（「單 5之1巷以上」不收 5巷但收門牌 5號，「5之5號至 26號」不收 5弄）。
    /// 門牌就是範圍明寫的起點或迄點時算 <see cref="NamedMatch"/>：沒有附號的門牌（198號）比號碼，「198之6號」也算寫到它；
    /// 有附號的門牌（269之1號）連附號也要相同，「261號至 269之2號」只是涵蓋它。
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int Verify(
        int flags,
        int numberStart, int numberEnd, int laneStart, int laneEnd, int alleyStart, int alleyEnd, int subStart, int subEnd,
        int floorStart, int floorEnd, int ruleLaneSub, int ruleAlleySub,
        int number, int subNumber, int lane, int laneSub, int alley, int alleySub, int floor)
    {
        // 「N之k巷」「N之k弄」在 rall1 的 LANE、ALLEY 欄位是 N（附號另記在 LANE11、ALLEY11），官方查詢只寫 N巷、N弄 時也比對到它們
        var asLaneSub = (((flags & FlagLane) != 0) && (laneSub == 0)) ? ruleLaneSub : laneSub;
        var asAlleySub = (((flags & FlagAlley) != 0) && (alleySub == 0)) ? ruleAlleySub : alleySub;
        if ((asLaneSub != laneSub) || (asAlleySub != alleySub))
        {
            var asThatLane = Verify(
                flags, numberStart, numberEnd, laneStart, laneEnd, alleyStart, alleyEnd, subStart, subEnd,
                floorStart, floorEnd, ruleLaneSub, ruleAlleySub,
                number, subNumber, lane, asLaneSub, alley, asAlleySub, floor);
            return ((asThatLane == ExactMatch) || (asThatLane == NamedMatch)) ? SubNumberedLaneMatch : asThatLane;
        }

        // 地址在規則所在層級之下的巷弄號與其附號；0 為門牌就在這一層
        int below;
        int belowSub;
        if ((flags & FlagLane) != 0)
        {
            // rall1 的列只在一條巷裡；一段巷號是官方答案表的「各巷全」，每一條巷都收，含 N之k巷
            var anySub = laneStart < laneEnd;
            if (lane < laneStart || lane > laneEnd || ((laneSub != ruleLaneSub) && !anySub))
            {
                return NoMatch;
            }

            if ((flags & FlagAlley) != 0)
            {
                if (alley < alleyStart || alley > alleyEnd || alleySub != ruleAlleySub)
                {
                    return NoMatch;
                }

                below = 0;
                belowSub = 0;
            }
            else
            {
                below = alley;
                belowSub = alleySub;
            }
        }
        else if ((flags & FlagAlley) != 0)
        {
            // 前綴只有弄（路名本身是巷，如 中港路中慶巷 27弄）
            if (lane != 0 || alley < alleyStart || alley > alleyEnd || alleySub != ruleAlleySub)
            {
                return NoMatch;
            }

            below = 0;
            belowSub = 0;
        }
        else
        {
            below = (lane != 0) ? lane : alley;
            belowSub = (lane != 0) ? laneSub : alleySub;
        }

        int position = number;
        int positionSub = subNumber;
        if (below != 0)
        {
            if ((flags & FlagCoversSubstreets) == 0)
            {
                return NoMatch;
            }

            position = below;
            positionSub = belowSub;
        }

        if (position < numberStart || position > numberEnd)
        {
            return NoMatch;
        }

        // 附號只在端點上有意義：「143之1號至 401號」不收 143號，但收 145號。
        // 起點是有附號的巷時，附號只跟巷比：「單 5之1巷以上」不收 5巷，但收同號的門牌 5號（官方查詢如此）
        var comparesStartSub = (below != 0) || ((flags & FlagStartsAtSubstreet) == 0);
        if (position == numberStart && positionSub < subStart && comparesStartSub)
        {
            return NoMatch;
        }

        if (position == numberEnd && positionSub > subEnd)
        {
            return NoMatch;
        }

        int eo = (flags >> EvenOddShift) & EvenOddMask;
        if (eo != 0 && (position & 1) != (eo == 1 ? 1 : 0))
        {
            return NoMatch;
        }

        var isSubstreet = below != 0;
        if (isSubstreet && (numberStart == numberEnd) && ((flags & (FlagStartsAtSubstreet | FlagEndsAtSubstreet)) == 0))
        {
            return LaneOfADoorMatch;
        }

        var startUnitDiffers = (position == numberStart) && (((flags & FlagStartsAtSubstreet) != 0) != isSubstreet);
        var endUnitDiffers = (position == numberEnd) && (((flags & FlagEndsAtSubstreet) != 0) != isSubstreet);
        if (startUnitDiffers || endUnitDiffers)
        {
            return WeakMatch;
        }

        if (((flags & FlagFloor) == 0) || ((floor != 0) && (floor >= floorStart) && (floor <= floorEnd)))
        {
            // 「以下」沒有起點（numberStart 0）、「以上」沒有迄點（int.MaxValue），門牌號不會等於它們
            var namesTheStart = (position == numberStart) && (positionSub == subStart);
            var namesTheEnd = (position == numberEnd) && ((positionSub == 0) || (positionSub == subEnd));
            return (!isSubstreet && (namesTheStart || namesTheEnd)) ? NamedMatch : ExactMatch;
        }

        return ((floor == 0) && (floorStart <= 1) && (floorEnd >= 1)) ? GroundFloorMatch : WeakMatch;
    }
}
