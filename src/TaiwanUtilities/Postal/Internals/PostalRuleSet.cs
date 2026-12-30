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

    // RuleFlags 位元佈局：bit0 = HasLane, bit1 = HasAlley, bits2-3 = EvenOdd(0=不限,1=單,2=雙), bit4 = CoversSubstreets
    private const byte FlagLane  = 1;
    private const byte FlagAlley = 2;
    private const int  EvenOddShift = 2;
    private const int  EvenOddMask  = 3;
    private const byte FlagCoversSubstreets = 16;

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
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public int  ZipCodeIndex(int i) => PostalData.ZipIdx[Offset + i];
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public int  DeptIndex(int i)    => PostalData.DeptIdx[Offset + i];
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public int  OfficeIndex(int i)  => PostalData.OfficeIdx[Offset + i];
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public int  ScopeIndex(int i)   => PostalData.ScopeIdx[Offset + i];

    /// <summary>找出第一條涵蓋此門牌的規則（規則已依明確程度排序）。</summary>
    /// <param name="index">命中規則在此規則組內的位置；找不到時為 -1。</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool TryMatch(int number, int subNumber, int lane, int alley, out int index)
    {
        int count = Count;
        int i = 0;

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
                    if (ScalarVerify(idx, number, subNumber, lane, alley))
                    {
                        index = idx;
                        return true;
                    }
                    mask &= mask - 1;
                }
            }
        }
#endif

        for (; i < count; i++)
        {
            if (ScalarVerify(i, number, subNumber, lane, alley))
            {
                index = i;
                return true;
            }
        }

        index = -1;
        return false;
    }

    /// <remarks>
    /// 巷號、弄號與門牌號共用同一條號碼序列：「雙 172巷以上」涵蓋 172號、180號，也涵蓋 172巷 整條巷。
    /// 地址在規則所在層級之下還有巷弄時，只有涵蓋巷弄的範圍規則（全、以上、以下、跨號的至）能收，比的是那個巷弄號；
    /// 單一門牌與同號附號範圍只收該層級的門牌。附號只在範圍端點上比較。
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool ScalarVerify(int i, int number, int subNumber, int lane, int alley)
    {
        byte flags = PostalData.RuleFlags[Offset + i];

        // 地址在規則所在層級之下的巷弄號；0 為門牌就在這一層
        int below;
        if ((flags & FlagLane) != 0)
        {
            if (lane < LaneStart(i) || lane > LaneEnd(i))
            {
                return false;
            }

            if ((flags & FlagAlley) != 0)
            {
                if (alley < AlleyStart(i) || alley > AlleyEnd(i))
                {
                    return false;
                }

                below = 0;
            }
            else
            {
                below = alley;
            }
        }
        else if ((flags & FlagAlley) != 0)
        {
            // 前綴只有弄（路名本身是巷，如 中港路中慶巷 27弄）
            if (lane != 0 || alley < AlleyStart(i) || alley > AlleyEnd(i))
            {
                return false;
            }

            below = 0;
        }
        else
        {
            below = (lane != 0) ? lane : alley;
        }

        int position = number;
        if (below != 0)
        {
            if ((flags & FlagCoversSubstreets) == 0)
            {
                return false;
            }

            position = below;
        }

        if (position < NumberStart(i) || position > NumberEnd(i))
        {
            return false;
        }

        // 附號只在端點上有意義：「143之1號至 401號」不收 143號，但收 145號
        if (below == 0)
        {
            if (position == NumberStart(i) && subNumber < SubStart(i))
            {
                return false;
            }

            if (position == NumberEnd(i) && subNumber > SubEnd(i))
            {
                return false;
            }
        }

        int eo = (flags >> EvenOddShift) & EvenOddMask;
        if (eo != 0 && (position & 1) != (eo == 1 ? 1 : 0))
        {
            return false;
        }

        return true;
    }
}
