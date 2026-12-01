namespace TaiwanUtilities;

using System;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

[JsonConverter(typeof(JsonConverter))]
[TypeConverter(typeof(TypeConverter))]
partial struct ChineseCurrency
#if NET7_0_OR_GREATER
    : IParsable<ChineseCurrency>,
    ISpanParsable<ChineseCurrency>
#endif
{
    /// <summary>
    /// 解析中文貨幣字串
    /// </summary>
    /// <remarks>
    /// <paramref name="provider"/> 不影響解析結果，僅為符合 <c>IParsable</c> 的簽章
    /// </remarks>
    /// <param name="s">含「元」或「圓」的中文貨幣字串</param>
    /// <param name="provider">未使用</param>
    /// <returns>解析出的金額</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> 為 <see langword="null"/></exception>
    /// <exception cref="FormatException"><paramref name="s"/> 為空白或不是合法的中文貨幣格式</exception>
    public static ChineseCurrency Parse(string s, IFormatProvider? provider)
    {
        return Parse(s);
    }

    /// <summary>
    /// 嘗試解析中文貨幣字串
    /// </summary>
    /// <param name="s">含「元」或「圓」的中文貨幣字串</param>
    /// <param name="provider">未使用</param>
    /// <param name="result">解析出的金額；失敗時為預設值</param>
    /// <returns>解析成功時為 <see langword="true"/></returns>
    public static bool TryParse(
        [NotNullWhen(true)] string? s,
        IFormatProvider? provider,
        out ChineseCurrency result)
    {
        return TryParse(s, out result);
    }

    /// <summary>
    /// 解析中文貨幣字串
    /// </summary>
    /// <param name="s">含「元」或「圓」的中文貨幣字串</param>
    /// <param name="provider">未使用</param>
    /// <returns>解析出的金額</returns>
    /// <exception cref="FormatException"><paramref name="s"/> 為空白或不是合法的中文貨幣格式</exception>
    public static ChineseCurrency Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
    {
        return Parse(s);
    }

    /// <summary>
    /// 嘗試解析中文貨幣字串
    /// </summary>
    /// <param name="s">含「元」或「圓」的中文貨幣字串</param>
    /// <param name="provider">未使用</param>
    /// <param name="result">解析出的金額；失敗時為預設值</param>
    /// <returns>解析成功時為 <see langword="true"/></returns>
    public static bool TryParse(
        ReadOnlySpan<char> s,
        IFormatProvider? provider,
        out ChineseCurrency result)
    {
        return TryParse(s, out result);
    }

    // 金額以不受文化設定影響的十進位字串序列化，與 ChineseNumeric 的 JSON 形狀一致
    private sealed class JsonConverter : JsonConverter<ChineseCurrency>
    {
        public override void Write(
            Utf8JsonWriter writer,
            ChineseCurrency value,
            JsonSerializerOptions options)
        {
            writer.WriteStringValue(value._value.ToString(CultureInfo.InvariantCulture));
        }

        public override ChineseCurrency Read(
            ref Utf8JsonReader reader,
            Type typeToConvert,
            JsonSerializerOptions options)
        {
            if ((reader.TokenType is JsonTokenType.Number) && reader.TryGetDecimal(out var jsonNumber))
            {
                return new ChineseCurrency(jsonNumber);
            }

            if ((reader.TokenType is JsonTokenType.String) && TryConvertFromString(reader.GetString(), out var value))
            {
                return value;
            }

            throw new JsonException($"The JSON value could not be converted to {nameof(ChineseCurrency)}.");
        }
    }

    // 字串可以是十進位數字（如 1234.5）或中文貨幣（如 壹仟貳佰參拾肆元伍角整）
    private static bool TryConvertFromString(string? text, out ChineseCurrency value)
    {
        if (decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var number))
        {
            value = new ChineseCurrency(number);
            return true;
        }

        return TryParse(text, out value);
    }

    private sealed class TypeConverter : System.ComponentModel.TypeConverter
    {
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
        {
            if ((sourceType == typeof(string)) || (sourceType == typeof(decimal)))
            {
                return true;
            }

            return base.CanConvertFrom(context, sourceType);
        }

        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType)
        {
            if ((destinationType == typeof(string)) || (destinationType == typeof(decimal)))
            {
                return true;
            }

            return base.CanConvertTo(context, destinationType);
        }

        public override object? ConvertFrom(
            ITypeDescriptorContext? context,
            CultureInfo? culture,
            object value)
        {
            if (value is decimal number)
            {
                return new ChineseCurrency(number);
            }

            if (value is string text)
            {
                if (TryConvertFromString(text, out var parsed))
                {
                    return parsed;
                }

                // 字串既不是數字也不是中文貨幣
                throw new FormatException($"'{text}' is not a valid {nameof(ChineseCurrency)}.");
            }

            return base.ConvertFrom(context, culture, value);
        }

        public override object? ConvertTo(
            ITypeDescriptorContext? context,
            CultureInfo? culture,
            object? value,
            Type destinationType)
        {
            if (value is ChineseCurrency currency)
            {
                if (destinationType == typeof(string))
                {
                    // 中文貨幣格式最多十位小數，改用十進位字串才能不失真地轉回來
                    return currency._value.ToString(CultureInfo.InvariantCulture);
                }

                if (destinationType == typeof(decimal))
                {
                    return currency._value;
                }
            }

            return base.ConvertTo(context, culture, value, destinationType);
        }
    }
}
