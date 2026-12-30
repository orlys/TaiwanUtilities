namespace TaiwanUtilities.UnitTests;

using System;

using TaiwanUtilities.Internals;

using Xunit;

/// <summary>
/// 補充表（村里、村里別名、路名別名）的資料不變式測試
/// </summary>
public sealed class PostalSupplementDataTests
{
    private static int FindDistrict(string city, string district)
    {
        var c = Array.BinarySearch(PostalData.CityNames, city, StringComparer.Ordinal);
        Assert.True(c >= 0, city);
        for (var d = PostalData.CityDistrictOffsets[c]; d < PostalData.CityDistrictOffsets[c + 1]; d++)
        {
            if (PostalData.DistrictNames[d] == district)
            {
                return d;
            }
        }

        throw new InvalidOperationException(city + district);
    }

    private static string Slice(string blob, int[] offsets, int index)
    {
        return blob.Substring(offsets[index], offsets[index + 1] - offsets[index]);
    }

    [Fact]
    public void VillageOffsets_CoverWholeBlob_InOrdinalOrderPerDistrict()
    {
        // Arrange
        var offsets = PostalData.VillageOffsets;
        var districts = PostalData.DistrictVillageOffsets;

        // Act
        // Assert
        Assert.Equal(0, offsets[0]);
        Assert.Equal(PostalData.VillageBlob.Length, offsets[^1]);
        Assert.Equal(PostalData.DistrictNames.Length + 1, districts.Length);
        Assert.Equal(offsets.Length - 1, districts[^1]);
        for (var i = 1; i < offsets.Length; i++)
        {
            Assert.True(offsets[i] > offsets[i - 1], "offset " + i);
        }

        for (var d = 0; d < PostalData.DistrictNames.Length; d++)
        {
            for (var v = districts[d] + 1; v < districts[d + 1]; v++)
            {
                var previous = Slice(PostalData.VillageBlob, offsets, v - 1);
                var current = Slice(PostalData.VillageBlob, offsets, v);
                Assert.True(string.CompareOrdinal(previous, current) < 0, previous + " / " + current);
            }
        }

        Assert.Equal(offsets.Length, PostalData.EnglishVillageOffsets.Length);
        Assert.Equal(PostalData.EnglishVillageBlob.Length, PostalData.EnglishVillageOffsets[^1]);
    }

    [Fact]
    public void AliasTargets_PointIntoTheirOwnDistrict()
    {
        // Arrange
        var count = PostalData.DistrictNames.Length;

        // Act
        // Assert
        Assert.Equal(count + 1, PostalData.DistrictRoadAliasOffsets.Length);
        Assert.Equal(count + 1, PostalData.DistrictVillageAliasOffsets.Length);
        for (var d = 0; d < count; d++)
        {
            for (var i = PostalData.DistrictRoadAliasOffsets[d]; i < PostalData.DistrictRoadAliasOffsets[d + 1]; i++)
            {
                var target = PostalData.RoadAliasTargets[i];
                Assert.InRange(target, PostalData.DistrictGroupOffsets[d], PostalData.DistrictGroupOffsets[d + 1] - 1);
            }

            for (var i = PostalData.DistrictVillageAliasOffsets[d]; i < PostalData.DistrictVillageAliasOffsets[d + 1]; i++)
            {
                var target = PostalData.VillageAliasTargets[i];
                Assert.InRange(target, PostalData.DistrictVillageOffsets[d], PostalData.DistrictVillageOffsets[d + 1] - 1);
            }
        }
    }

    [Fact]
    public void SupplementData_ContainsKnownEntries()
    {
        // Arrange
        var zhongzheng = FindDistrict("臺北市", "中正區");
        var taitung = FindDistrict("臺東縣", "臺東市");
        var wenshan = FindDistrict("臺北市", "文山區");

        // Act
        var roadFound = false;
        for (var i = PostalData.DistrictRoadAliasOffsets[zhongzheng]; i < PostalData.DistrictRoadAliasOffsets[zhongzheng + 1]; i++)
        {
            var target = PostalData.RoadAliasTargets[i];
            if (Slice(PostalData.RoadAliasBlob, PostalData.RoadAliasOffsets, i) == "湳陽街" &&
                Slice(PostalData.RoadBlob, PostalData.RoadOffsets, target) == "南陽街")
            {
                roadFound = true;
            }
        }

        var villageFound = false;
        for (var i = PostalData.DistrictVillageAliasOffsets[taitung]; i < PostalData.DistrictVillageAliasOffsets[taitung + 1]; i++)
        {
            var target = PostalData.VillageAliasTargets[i];
            if (Slice(PostalData.VillageAliasBlob, PostalData.VillageAliasOffsets, i) == "豊里里" &&
                Slice(PostalData.VillageBlob, PostalData.VillageOffsets, target) == "豐里里")
            {
                villageFound = true;
            }
        }

        var english = string.Empty;
        for (var v = PostalData.DistrictVillageOffsets[wenshan]; v < PostalData.DistrictVillageOffsets[wenshan + 1]; v++)
        {
            if (Slice(PostalData.VillageBlob, PostalData.VillageOffsets, v) == "木柵里")
            {
                english = Slice(PostalData.EnglishVillageBlob, PostalData.EnglishVillageOffsets, v);
            }
        }

        // Assert
        Assert.True(roadFound);
        Assert.True(villageFound);
        Assert.StartsWith("Muzha", english, StringComparison.Ordinal);
    }

    [Fact]
    public void SupplementData_HasPlausibleCounts()
    {
        // Arrange
        // Act
        var villages = PostalData.VillageOffsets.Length - 1;
        var roadAliases = PostalData.RoadAliasOffsets.Length - 1;
        var villageAliases = PostalData.VillageAliasOffsets.Length - 1;

        // Assert
        Assert.True(villages >= 7000, "villages " + villages);
        Assert.True(roadAliases >= 30000, "road aliases " + roadAliases);
        Assert.True(villageAliases >= 3000, "village aliases " + villageAliases);
    }

    [Fact]
    public void Aliases_ContainNoUnusableCharacters()
    {
        // Arrange
        var blobs = new[] { PostalData.RoadAliasBlob, PostalData.VillageAliasBlob };

        // Act
        // Assert
        foreach (var blob in blobs)
        {
            foreach (var c in blob)
            {
                var unusable = c == '？' || c == '?' || c == '\uFFFD' || c == '\u3000' || (c >= '\uE000' && c <= '\uF8FF');
                Assert.False(unusable, "U+" + ((int)c).ToString("X4"));
            }
        }
    }
}
