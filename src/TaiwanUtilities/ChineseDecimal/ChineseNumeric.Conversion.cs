namespace TaiwanUtilities;

using System;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.Serialization;
using System.Text.Json;
using System.Text.Json.Serialization;

#if NETFRAMEWORK
[Serializable]
#endif
[JsonConverter(typeof(JsonConverter))]
[TypeConverter(typeof(TypeConverter))]
partial struct ChineseNumeric : ISerializable
{
    private sealed class JsonConverter : JsonConverter<ChineseNumeric>
    {
        public override void Write(Utf8JsonWriter writer, ChineseNumeric value, JsonSerializerOptions options)
        {
            // 固定用 InvariantCulture，避免小數點隨執行環境的文化設定變成逗號
            writer.WriteStringValue(value.GetRawValue().ToString(CultureInfo.InvariantCulture));
        }

        public override ChineseNumeric Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if ((reader.TokenType is JsonTokenType.Number) && reader.TryGetDecimal(out var jsonNumber))
            {
                return jsonNumber;
            }

            if (reader.TokenType is JsonTokenType.String)
            {
                var text = reader.GetString();
                if (decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var number))
                {
                    return number;
                }

                if (TryParse(text, out var parsed))
                {
                    return parsed;
                }
            }

            // 不可回傳 default：錯誤資料會被當成 0
            throw new JsonException($"The JSON value could not be converted to {nameof(ChineseNumeric)}.");
        }
    }

    private sealed class TypeConverter : System.ComponentModel.TypeConverter
    {
        private static readonly Type s_stringType = typeof(string);
        private static readonly Type s_decimalType = typeof(decimal);
        private static readonly Type s_chineseNumericType = typeof(ChineseNumeric);

        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
        {
            if (sourceType == s_stringType ||
                sourceType == s_decimalType ||
                sourceType == s_chineseNumericType)
            {
                return true;
            }

            return base.CanConvertFrom(context, sourceType);
        }

        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType)
        {
            if (destinationType == s_stringType ||
                destinationType == s_decimalType ||
                destinationType == s_chineseNumericType)
            {
                return true;
            }

            return base.CanConvertTo(context, destinationType);
        }

        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        {
            return value switch
            {
                ChineseNumeric cn => cn,
                decimal dec => new ChineseNumeric(dec),
                string str when decimal.TryParse(str, NumberStyles.Number, CultureInfo.InvariantCulture, out var invariant)
                    => new ChineseNumeric(invariant),
                string str => Parse(str),
                _ => base.ConvertFrom(context, culture, value)
            };
        }

        public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
        {
            if (value is ChineseNumeric sd)
            {
                if (destinationType == s_chineseNumericType)
                {
                    return sd;
                }

                if (destinationType == s_stringType)
                {
                    // 固定用 InvariantCulture 的十進位字串，才能不失真地轉回來
                    return sd.GetRawValue().ToString(CultureInfo.InvariantCulture);
                }

                if (destinationType == s_decimalType)
                {
                    return (decimal)sd;
                }
            }
            return base.ConvertTo(context, culture, value, destinationType);
        }

    }

    private ChineseNumeric(SerializationInfo info, StreamingContext context)
        : this(info.GetDecimal("VALUE"))
    {

    }

    void ISerializable.GetObjectData(SerializationInfo info, StreamingContext context)
    {
        Guard.ThrowIfNull(info);
        info.AddValue("VALUE", GetRawValue());
    }
}