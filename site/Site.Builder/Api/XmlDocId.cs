using System.Reflection;
using System.Text.RegularExpressions;

namespace Site.Builder.Api;

/// <summary>
/// 計算成員的標準 XML 文件 ID（如 <c>M:TaiwanUtilities.ZipCode.Find(System.String)</c>）。
/// </summary>
internal static class XmlDocId
{
    private static readonly Regex s_arity = new(@"`\d+\z", RegexOptions.CultureInvariant);

    /// <summary>
    /// 取得成員的 XML 文件 ID。
    /// </summary>
    public static string For(MemberInfo member)
    {
        switch (member)
        {
            case Type type:
                return "T:" + TypePath(type);

            case ConstructorInfo constructor:
                var constructorName = constructor.IsStatic ? "#cctor" : "#ctor";
                return $"M:{TypePath(constructor.DeclaringType!)}.{constructorName}{Parameters(constructor.GetParameters())}";

            case MethodInfo method:
                return "M:" + MethodId(method);

            case PropertyInfo property:
                return $"P:{TypePath(property.DeclaringType!)}.{property.Name}{Parameters(property.GetIndexParameters())}";

            case FieldInfo field:
                return $"F:{TypePath(field.DeclaringType!)}.{field.Name}";

            case EventInfo @event:
                return $"E:{TypePath(@event.DeclaringType!)}.{@event.Name}";

            default:
                throw new NotSupportedException($"不支援的成員種類：{member.MemberType}");
        }
    }

    private static string MethodId(MethodInfo method)
    {
        var builder = new System.Text.StringBuilder();
        builder.Append(TypePath(method.DeclaringType!)).Append('.').Append(method.Name);
        if (method.IsGenericMethodDefinition)
        {
            builder.Append("``").Append(method.GetGenericArguments().Length);
        }

        builder.Append(Parameters(method.GetParameters()));

        // 轉換運算子的 ID 要加上回傳型別
        if (method.Name is "op_Implicit" or "op_Explicit")
        {
            builder.Append('~').Append(TypeName(method.ReturnType));
        }

        return builder.ToString();
    }

    private static string Parameters(ParameterInfo[] parameters)
    {
        if (parameters.Length is 0)
        {
            return string.Empty;
        }

        return "(" + string.Join(",", parameters.Select(parameter => TypeName(parameter.ParameterType))) + ")";
    }

    // 型別在 ID 裡的寫法：型別參數用位置、建構泛型用 {}、陣列、byref、指標各有後綴
    private static string TypeName(Type type)
    {
        if (type.IsGenericParameter)
        {
            var prefix = type.DeclaringMethod is null ? "`" : "``";
            return prefix + type.GenericParameterPosition;
        }

        if (type.IsByRef)
        {
            return TypeName(type.GetElementType()!) + "@";
        }

        if (type.IsPointer)
        {
            return TypeName(type.GetElementType()!) + "*";
        }

        if (type.IsArray)
        {
            var rank = type.GetArrayRank();
            var dimensions = rank is 1 ? string.Empty : string.Join(",", Enumerable.Repeat("0:", rank));
            return $"{TypeName(type.GetElementType()!)}[{dimensions}]";
        }

        if (type.IsGenericType && type.IsGenericTypeDefinition is false)
        {
            var definition = s_arity.Replace(TypePath(type.GetGenericTypeDefinition()), string.Empty);
            return $"{definition}{{{string.Join(",", type.GetGenericArguments().Select(TypeName))}}}";
        }

        return TypePath(type);
    }

    // 命名空間與外層型別用 . 串起來，巢狀型別不用 +
    private static string TypePath(Type type)
    {
        if (type.DeclaringType is { } declaringType)
        {
            return $"{TypePath(declaringType)}.{type.Name}";
        }

        if (string.IsNullOrEmpty(type.Namespace))
        {
            return type.Name;
        }

        return $"{type.Namespace}.{type.Name}";
    }
}
