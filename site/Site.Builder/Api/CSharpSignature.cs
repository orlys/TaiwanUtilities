using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;

namespace Site.Builder.Api;

/// <summary>
/// 以反射組出成員與型別的 C# 宣告（含 <c>?</c> 可為 null 標記）。
/// </summary>
internal static class CSharpSignature
{
    private static readonly Dictionary<Type, string> s_keywords = new()
    {
        [typeof(bool)] = "bool",
        [typeof(byte)] = "byte",
        [typeof(sbyte)] = "sbyte",
        [typeof(char)] = "char",
        [typeof(decimal)] = "decimal",
        [typeof(double)] = "double",
        [typeof(float)] = "float",
        [typeof(short)] = "short",
        [typeof(ushort)] = "ushort",
        [typeof(int)] = "int",
        [typeof(uint)] = "uint",
        [typeof(long)] = "long",
        [typeof(ulong)] = "ulong",
        [typeof(nint)] = "nint",
        [typeof(nuint)] = "nuint",
        [typeof(object)] = "object",
        [typeof(string)] = "string",
        [typeof(void)] = "void",
    };

    private static readonly Dictionary<string, string> s_operators = new()
    {
        ["op_Addition"] = "+",
        ["op_Subtraction"] = "-",
        ["op_Multiply"] = "*",
        ["op_Division"] = "/",
        ["op_Modulus"] = "%",
        ["op_BitwiseAnd"] = "&",
        ["op_BitwiseOr"] = "|",
        ["op_ExclusiveOr"] = "^",
        ["op_LeftShift"] = "<<",
        ["op_RightShift"] = ">>",
        ["op_Equality"] = "==",
        ["op_Inequality"] = "!=",
        ["op_LessThan"] = "<",
        ["op_GreaterThan"] = ">",
        ["op_LessThanOrEqual"] = "<=",
        ["op_GreaterThanOrEqual"] = ">=",
        ["op_UnaryPlus"] = "+",
        ["op_UnaryNegation"] = "-",
        ["op_LogicalNot"] = "!",
        ["op_OnesComplement"] = "~",
        ["op_Increment"] = "++",
        ["op_Decrement"] = "--",
        ["op_True"] = "true",
        ["op_False"] = "false",
    };

    /// <summary>
    /// 取得成員（或型別）的 C# 宣告，不含結尾分號。列舉值寫成 <c>名稱 = 數值</c>。
    /// </summary>
    public static string For(MemberInfo member)
    {
        var context = new NullabilityInfoContext();
        switch (member)
        {
            case Type type:
                return TypeDeclaration(type);

            case ConstructorInfo constructor:
                return $"{Access(constructor)} {StripArity(constructor.DeclaringType!.Name)}({Parameters(constructor.GetParameters(), context, false)})";

            case MethodInfo method:
                return MethodDeclaration(method, context);

            case PropertyInfo property:
                return PropertyDeclaration(property, context);

            case FieldInfo field:
                return FieldDeclaration(field, context);

            case EventInfo @event:
                return EventDeclaration(@event, context);

            default:
                throw new NotSupportedException($"不支援的成員種類：{member.MemberType}");
        }
    }

    /// <summary>
    /// 取得成員的顯示名稱：方法與建構式寫名稱加參數型別（如 <c>TryParse(string?, out PostalAddress?)</c>），
    /// 運算子寫 C# 運算子語法，屬性、欄位與列舉值只寫名稱。
    /// </summary>
    public static string DisplayName(MemberInfo member)
    {
        var context = new NullabilityInfoContext();
        switch (member)
        {
            case ConstructorInfo constructor:
                return $"{StripArity(constructor.DeclaringType!.Name)}({ParameterTypes(constructor.GetParameters(), context)})";

            case MethodInfo method when method.Name is "op_Implicit" or "op_Explicit":
                var kind = method.Name is "op_Implicit" ? "implicit" : "explicit";
                return $"{kind} operator {Render(method.ReturnType, context.Create(method.ReturnParameter))}({ParameterTypes(method.GetParameters(), context)})";

            case MethodInfo method when s_operators.TryGetValue(method.Name, out var symbol):
                return $"operator {symbol}({ParameterTypes(method.GetParameters(), context)})";

            case MethodInfo method:
                var generics = method.IsGenericMethodDefinition
                    ? "<" + string.Join(", ", method.GetGenericArguments().Select(argument => argument.Name)) + ">"
                    : string.Empty;
                return $"{method.Name}{generics}({ParameterTypes(method.GetParameters(), context)})";

            case PropertyInfo property when property.GetIndexParameters() is { Length: > 0 } indexParameters:
                return $"this[{ParameterTypes(indexParameters, context)}]";

            default:
                return member.Name;
        }
    }

    /// <summary>
    /// 取得型別的 C# 寫法（C# 關鍵字、泛型引數、<c>Nullable&lt;T&gt;</c> 寫成 <c>T?</c>），不標參考型別的可為 null。
    /// </summary>
    public static string TypeName(Type type)
    {
        return Render(type, null);
    }

    private static string TypeDeclaration(Type type)
    {
        var builder = new StringBuilder();
        builder.Append(type.IsNested && type.IsNestedPublic is false ? "protected" : "public").Append(' ');
        var name = StripArity(type.Name) + GenericParameterList(type);

        if (type.IsEnum)
        {
            builder.Append("enum ").Append(name);
            var underlying = Enum.GetUnderlyingType(type);
            if (underlying != typeof(int))
            {
                builder.Append(" : ").Append(s_keywords[underlying]);
            }
        }
        else if (type.IsInterface)
        {
            builder.Append("interface ").Append(name);
        }
        else if (type.BaseType == typeof(MulticastDelegate))
        {
            var invoke = type.GetMethod("Invoke")!;
            var context = new NullabilityInfoContext();
            builder.Append("delegate ")
                .Append(Render(invoke.ReturnType, context.Create(invoke.ReturnParameter)))
                .Append(' ').Append(name)
                .Append('(').Append(Parameters(invoke.GetParameters(), context, false)).Append(')');
        }
        else if (type.IsValueType)
        {
            if (type.IsDefined(typeof(IsReadOnlyAttribute), false))
            {
                builder.Append("readonly ");
            }

            if (type.IsDefined(typeof(IsByRefLikeAttribute), false))
            {
                builder.Append("ref ");
            }

            var isRecord = type.GetMethod("PrintMembers", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public) is not null;
            builder.Append(isRecord ? "record struct " : "struct ").Append(name);
        }
        else
        {
            if (type.IsAbstract && type.IsSealed)
            {
                builder.Append("static ");
            }
            else if (type.IsAbstract)
            {
                builder.Append("abstract ");
            }
            else if (type.IsSealed)
            {
                builder.Append("sealed ");
            }

            var isRecord = type.GetMethod("<Clone>$", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public) is not null;
            builder.Append(isRecord ? "record " : "class ").Append(name);
        }

        return builder.ToString();
    }

    private static string MethodDeclaration(MethodInfo method, NullabilityInfoContext context)
    {
        var declaringType = method.DeclaringType!;
        var returnType = Render(method.ReturnType, context.Create(method.ReturnParameter));
        var parameters = Parameters(method.GetParameters(), context, method.IsDefined(typeof(ExtensionAttribute), false));

        // 運算子寫成 C# 運算子語法
        if (method.Name is "op_Implicit" or "op_Explicit")
        {
            var kind = method.Name is "op_Implicit" ? "implicit" : "explicit";
            return $"{Access(method)} static {kind} operator {returnType}({parameters})";
        }

        if (s_operators.TryGetValue(method.Name, out var symbol))
        {
            return $"{Access(method)} static {returnType} operator {symbol}({parameters})";
        }

        var builder = new StringBuilder();
        if (declaringType.IsInterface is false)
        {
            builder.Append(Access(method)).Append(' ');
        }

        builder.Append(MethodModifiers(method));
        builder.Append(returnType).Append(' ').Append(method.Name);
        if (method.IsGenericMethodDefinition)
        {
            builder.Append('<').Append(string.Join(", ", method.GetGenericArguments().Select(argument => argument.Name))).Append('>');
        }

        return builder.Append('(').Append(parameters).Append(')').ToString();
    }

    private static string MethodModifiers(MethodBase method)
    {
        var builder = new StringBuilder();
        if (method.IsStatic)
        {
            builder.Append("static ");
        }

        // 介面成員不寫 abstract／virtual
        if (method.DeclaringType!.IsInterface || method.IsStatic || method is not MethodInfo info)
        {
            return builder.ToString();
        }

        var isOverride = info.GetBaseDefinition() != info;
        if (info.IsAbstract)
        {
            builder.Append("abstract ");
        }
        else if (info.IsFinal)
        {
            // 實作介面的方法也是 final，但不是 override
            builder.Append(isOverride ? "sealed override " : string.Empty);
        }
        else if (info.IsVirtual)
        {
            builder.Append(isOverride ? "override " : "virtual ");
        }

        return builder.ToString();
    }

    private static string PropertyDeclaration(PropertyInfo property, NullabilityInfoContext context)
    {
        // internal 與 private 的存取子不屬於公開 API，不列
        var getter = property.GetMethod is { } get && Rank(get) >= 3 ? get : null;
        var setter = property.SetMethod is { } set && Rank(set) >= 3 ? set : null;
        var primary = (getter ?? setter ?? property.GetMethod ?? property.SetMethod)!;
        var indexParameters = property.GetIndexParameters();
        var builder = new StringBuilder();

        // 屬性的存取修飾詞取較寬的那個存取子
        var widest = MostAccessible(getter, setter) ?? primary;
        if (property.DeclaringType!.IsInterface is false)
        {
            builder.Append(Access(widest)).Append(' ').Append(MethodModifiers(widest));
        }
        else if (primary.IsStatic)
        {
            builder.Append("static ");
        }

        builder.Append(Render(property.PropertyType, context.Create(property))).Append(' ');
        if (indexParameters.Length > 0)
        {
            builder.Append("this[").Append(Parameters(indexParameters, context, false)).Append(']');
        }
        else
        {
            builder.Append(property.Name);
        }

        builder.Append(" { ");
        if (getter is not null)
        {
            builder.Append(AccessorPrefix(getter, widest)).Append("get; ");
        }

        if (setter is not null)
        {
            var keyword = IsInitOnly(setter) ? "init" : "set";
            builder.Append(AccessorPrefix(setter, widest)).Append(keyword).Append("; ");
        }

        return builder.Append('}').ToString();
    }

    private static string FieldDeclaration(FieldInfo field, NullabilityInfoContext context)
    {
        // 列舉值：名稱 = 數值
        if (field.DeclaringType!.IsEnum)
        {
            return $"{field.Name} = {Convert.ToString(field.GetRawConstantValue(), CultureInfo.InvariantCulture)}";
        }

        var builder = new StringBuilder(Access(field)).Append(' ');
        if (field.IsLiteral)
        {
            builder.Append("const ");
        }
        else
        {
            builder.Append(field.IsStatic ? "static " : string.Empty);
            builder.Append(field.IsInitOnly ? "readonly " : string.Empty);
        }

        builder.Append(Render(field.FieldType, context.Create(field))).Append(' ').Append(field.Name);
        if (field.IsLiteral)
        {
            builder.Append(" = ").Append(Literal(field.GetRawConstantValue(), field.FieldType));
        }

        return builder.ToString();
    }

    private static string EventDeclaration(EventInfo @event, NullabilityInfoContext context)
    {
        var adder = @event.AddMethod!;
        var type = Render(@event.EventHandlerType!, context.Create(@event));
        return $"{Access(adder)} {MethodModifiers(adder)}event {type} {@event.Name}";
    }

    private static string Parameters(ParameterInfo[] parameters, NullabilityInfoContext context, bool isExtension)
    {
        var rendered = new List<string>();
        for (var index = 0; index < parameters.Length; index++)
        {
            var parameter = parameters[index];
            var builder = new StringBuilder();
            if (isExtension && index is 0)
            {
                builder.Append("this ");
            }

            if (parameter.IsDefined(typeof(ParamArrayAttribute), false)
                || parameter.CustomAttributes.Any(attribute => attribute.AttributeType.Name is "ParamCollectionAttribute"))
            {
                builder.Append("params ");
            }

            if (parameter.ParameterType.IsByRef)
            {
                builder.Append(parameter.IsOut ? "out " : parameter.IsIn ? "in " : "ref ");
            }

            builder.Append(Render(parameter.ParameterType, context.Create(parameter))).Append(' ').Append(parameter.Name);
            if (parameter.HasDefaultValue)
            {
                builder.Append(" = ").Append(Literal(parameter.RawDefaultValue, parameter.ParameterType));
            }

            rendered.Add(builder.ToString());
        }

        return string.Join(", ", rendered);
    }

    // 顯示名稱用的參數清單：只寫 out／ref／in 與型別，不寫參數名稱
    private static string ParameterTypes(ParameterInfo[] parameters, NullabilityInfoContext context)
    {
        return string.Join(", ", parameters.Select(parameter =>
        {
            var prefix = parameter.ParameterType.IsByRef ? (parameter.IsOut ? "out " : parameter.IsIn ? "in " : "ref ") : string.Empty;
            return prefix + Render(parameter.ParameterType, context.Create(parameter));
        }));
    }

    // 型別寫法：C# 關鍵字、泛型引數、陣列、Nullable<T> 與可為 null 的參考型別
    private static string Render(Type type, NullabilityInfo? nullability)
    {
        if (type.IsByRef)
        {
            return Render(type.GetElementType()!, nullability);
        }

        string text;
        if (type.IsArray)
        {
            text = Render(type.GetElementType()!, nullability?.ElementType) + "[" + new string(',', type.GetArrayRank() - 1) + "]";
        }
        else if (type.IsPointer)
        {
            text = Render(type.GetElementType()!, null) + "*";
        }
        else if (Nullable.GetUnderlyingType(type) is { } underlying)
        {
            return Render(underlying, null) + "?";
        }
        else if (s_keywords.TryGetValue(type, out var keyword))
        {
            text = keyword;
        }
        else if (type.IsGenericType)
        {
            var arguments = type.GetGenericArguments()
                .Select((argument, index) => Render(argument, nullability?.GenericTypeArguments.ElementAtOrDefault(index)))
                .ToList();
            text = type.FullName?.StartsWith("System.ValueTuple`", StringComparison.Ordinal) is true
                ? $"({string.Join(", ", arguments)})"
                : $"{StripArity(type.Name)}<{string.Join(", ", arguments)}>";
        }
        else if (type.IsNested && type.IsGenericParameter is false)
        {
            text = $"{Render(type.DeclaringType!, null)}.{type.Name}";
        }
        else
        {
            text = type.Name;
        }

        // 未加限制的泛型參數 T 一律回報可為 null，分不出有沒有寫 T?，所以不標
        var isNullable = nullability is { } info
            && (info.ReadState is NullabilityState.Nullable || info.WriteState is NullabilityState.Nullable);
        if (isNullable && type.IsValueType is false && type.IsGenericParameter is false)
        {
            return text + "?";
        }

        return text;
    }

    private static string Literal(object? value, Type type)
    {
        var target = Nullable.GetUnderlyingType(type) ?? type;
        if (value is null || value is DBNull)
        {
            return target.IsValueType && Nullable.GetUnderlyingType(type) is null ? "default" : "null";
        }

        if (target.IsEnum)
        {
            var name = Enum.GetName(target, value);
            return name is null
                ? $"({target.Name}){Convert.ToString(value, CultureInfo.InvariantCulture)}"
                : $"{target.Name}.{name}";
        }

        return value switch
        {
            string text => "\"" + text.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "\\r") + "\"",
            char character => character is '\'' or '\\' ? $"'\\{character}'" : $"'{character}'",
            bool flag => flag ? "true" : "false",
            float number => Convert.ToString(number, CultureInfo.InvariantCulture) + "f",
            decimal number => Convert.ToString(number, CultureInfo.InvariantCulture) + "m",
            _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? "default",
        };
    }

    private static string GenericParameterList(Type type)
    {
        if (type.IsGenericTypeDefinition is false)
        {
            return string.Empty;
        }

        var names = type.GetGenericArguments().Select(argument =>
        {
            var variance = argument.GenericParameterAttributes & GenericParameterAttributes.VarianceMask;
            var prefix = variance switch
            {
                GenericParameterAttributes.Covariant => "out ",
                GenericParameterAttributes.Contravariant => "in ",
                _ => string.Empty,
            };
            return prefix + argument.Name;
        });
        return "<" + string.Join(", ", names) + ">";
    }

    private static string StripArity(string name)
    {
        var tick = name.IndexOf('`');
        return tick < 0 ? name : name[..tick];
    }

    private static string Access(MethodBase method)
    {
        return AccessName(method.Attributes & MethodAttributes.MemberAccessMask);
    }

    private static string Access(FieldInfo field)
    {
        return AccessName((MethodAttributes)(field.Attributes & FieldAttributes.FieldAccessMask));
    }

    private static string AccessName(MethodAttributes access)
    {
        return access switch
        {
            MethodAttributes.Public => "public",
            MethodAttributes.Family => "protected",
            MethodAttributes.FamORAssem => "protected internal",
            MethodAttributes.FamANDAssem => "private protected",
            MethodAttributes.Assembly => "internal",
            _ => "private",
        };
    }

    // 存取子比屬性本身窄時，在 get／set 前面加上自己的修飾詞
    private static string AccessorPrefix(MethodInfo accessor, MethodInfo widest)
    {
        if (Rank(accessor) == Rank(widest))
        {
            return string.Empty;
        }

        return Access(accessor) + " ";
    }

    private static MethodInfo? MostAccessible(MethodInfo? getter, MethodInfo? setter)
    {
        if (getter is null)
        {
            return setter;
        }

        if (setter is null)
        {
            return getter;
        }

        return Rank(setter) > Rank(getter) ? setter : getter;
    }

    private static int Rank(MethodBase method)
    {
        return (method.Attributes & MethodAttributes.MemberAccessMask) switch
        {
            MethodAttributes.Public => 5,
            MethodAttributes.FamORAssem => 4,
            MethodAttributes.Family => 3,
            MethodAttributes.Assembly => 2,
            MethodAttributes.FamANDAssem => 1,
            _ => 0,
        };
    }

    private static bool IsInitOnly(MethodInfo setter)
    {
        return setter.ReturnParameter.GetRequiredCustomModifiers().Any(modifier => modifier.FullName == "System.Runtime.CompilerServices.IsExternalInit");
    }
}
