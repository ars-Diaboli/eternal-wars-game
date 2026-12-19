using System.Linq.Expressions;
using System.Reflection;
using System.Reflection.Emit;

namespace EternalWars.Core.Network;

internal sealed partial class StateCodec
{
    /// <summary>
    /// A type's fields (base types' first, delegates left out), the names they are written under, whether it is a scalar, a sequence or a
    /// dictionary, and, made on first use, compiled access to its fields (<see cref="FieldAccess"/>), its items and its entries. A
    /// <see cref="KeyValuePair{TKey,TValue}"/> also gets getters for its key and value.
    /// </summary>
    private sealed class Shape
    {
        private readonly Lazy<FieldAccess[]> _access;
        private readonly Lazy<(Type? Item, (Type Key, Type Value)? Entry)> _interface;
        private readonly Lazy<Type?> _concrete;
        private readonly object? _itemDefault;
        private Func<object>? _create;
        private Action<object, object?>? _add;
        private Func<string, object>? _contentId;

        public Shape(Type type)
        {
            Type = type;
            Scalar = ScalarKindOf(type);
            Underlying = Nullable.GetUnderlyingType(type);
            var fields = new List<FieldInfo>();
            var caches = new List<FieldInfo>();
            var keys = new List<string>();
            for (var t = type; t is not null && t != typeof(object) && t != typeof(ValueType); t = t.BaseType)
            {
                if (ViewFields.Projected(t))
                {
                    var projection = ViewFields.Of(t).ToArray();
                    fields.InsertRange(0, projection.Select(p => p.Field));
                    keys.InsertRange(0, projection.Select(p => p.Key));
                    caches.AddRange(t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly).Where(IsCache));
                    continue;
                }

                if (t.Assembly == DomainAssembly || type.Assembly == DomainAssembly)
                {
                    // Enums, content IDs and interfaces have no object payload. Never infer one
                    // from Domain storage or from a runtime base such as Collection<T>.
                    continue;
                }

                var own = t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                    .Where(f => !typeof(Delegate).IsAssignableFrom(f.FieldType))
                    .OrderBy(f => f.MetadataToken)
                    .ToList();
                fields.InsertRange(0, own.Where(f => !IsCache(f)));
                keys.InsertRange(0, own.Where(f => !IsCache(f)).Select(f => f.Name));
                caches.AddRange(own.Where(IsCache));
            }

            Fields = [.. fields];
            Caches = [.. caches];

            // A field is written under its own name, or with its declaring type's when a base type has a field of that name too.
            Keys = [.. keys.Select((key, i) => keys.Count(k => k == key) > 1 ? $"{Fields[i].DeclaringType!.Name}.{key}" : key)];
            Element = ElementOfSequence(type);
            Entry = EntriesOf(type);
            _access = new Lazy<FieldAccess[]>(() => [.. Fields.Select((f, i) => new FieldAccess(f, Keys[i]))]);
            _interface = new(() => InterfaceShape(type));
            _concrete = new(() => ConcreteOf(type));
            _itemDefault = Element is null ? null : DefaultOf(Element);
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(KeyValuePair<,>))
            {
                (PairKey, PairValue) = (PropertyGetter(type, "Key"), PropertyGetter(type, "Value"));
            }
        }

        public Type Type { get; }

        public ScalarKind Scalar { get; }

        /// <summary>The type a <see cref="Nullable{T}"/> holds; null for any other type.</summary>
        public Type? Underlying { get; }

        public FieldInfo[] Fields { get; }

        /// <summary>The fields marked <see cref="NonSerializedAttribute"/>: never written, cleared by <see cref="CopyInto"/>.</summary>
        public FieldInfo[] Caches { get; }

        private static bool IsCache(FieldInfo field) => field.IsDefined(typeof(NonSerializedAttribute), inherit: false);

        public string[] Keys { get; }

        public FieldAccess[] Access => _access.Value;

        public Type? Element { get; }

        public (Type Key, Type Value)? Entry { get; }

        public Func<object, object?>? PairKey { get; }

        public Func<object, object?>? PairValue { get; }

        /// <summary>For an interface: the item, or key and value, of the collection it stands for (<see cref="InterfaceShape"/>).</summary>
        public (Type? Item, (Type Key, Type Value)? Entry) Interface => _interface.Value;

        /// <summary>For an interface: the collection read back for it (<see cref="ConcreteOf"/>).</summary>
        public Type? Concrete => _concrete.Value;

        /// <summary>A new, empty collection of this type; sets and dictionaries of strings compare them ordinally, as the rules' own do.</summary>
        public object Create() => (_create ??= CompileCreate())();

        /// <summary>Adds an item to a collection of this type (a sequence's <c>Add</c>, a queue's <c>Enqueue</c>); a null value-type item adds its default.</summary>
        public void Add(object collection, object? item)
        {
            _add ??= CompileAdd();
            try
            {
                _add(collection, item ?? _itemDefault);
            }
            catch (InvalidCastException e)
            {
                throw new ArgumentException($"A {Element!.Name} cannot hold what the host sent: {e.Message}", e);
            }
        }

        /// <summary>A content id of this type made from its string (its constructor, as <see cref="Activator"/> would call it).</summary>
        public object ContentId(string value)
        {
            if (_contentId is null)
            {
                if (Type.GetConstructor([typeof(string)]) is { } constructor)
                {
                    var text = Expression.Parameter(typeof(string));
                    _contentId = Expression.Lambda<Func<string, object>>(Expression.Convert(Expression.New(constructor, text), typeof(object)), text).Compile();
                }
                else
                {
                    _contentId = v => Activator.CreateInstance(Type, v)!;
                }
            }

            return _contentId(value);
        }

        private Func<object> CompileCreate()
        {
            var key = Element ?? Entry?.Key;
            var made = key == typeof(string) && Type.GetConstructor([typeof(IComparer<string>)]) is { } sorted
                    ? Expression.New(sorted, Expression.Constant(StringComparer.Ordinal, typeof(IComparer<string>)))
                : key == typeof(string) && Type.GetConstructor([typeof(IEqualityComparer<string>)]) is { } hashed
                    ? Expression.New(hashed, Expression.Constant(StringComparer.Ordinal, typeof(IEqualityComparer<string>)))
                : Expression.New(Type);
            return Expression.Lambda<Func<object>>(Expression.Convert(made, typeof(object))).Compile();
        }

        private Action<object, object?> CompileAdd()
        {
            var element = Element!;
            var add = Type.GetMethod(Type.IsGenericType && Type.GetGenericTypeDefinition() == typeof(Queue<>) ? "Enqueue" : "Add", [element])!;
            var collection = Expression.Parameter(typeof(object));
            var item = Expression.Parameter(typeof(object));
            var call = Expression.Call(Expression.Convert(collection, Type), add, Expression.Convert(item, element));
            return Expression.Lambda<Action<object, object?>>(call, collection, item).Compile();
        }

        private static Func<object, object?> PropertyGetter(Type type, string name)
        {
            var target = Expression.Parameter(typeof(object));
            var read = Expression.Property(Expression.Convert(target, type), name);
            return Expression.Lambda<Func<object, object?>>(Expression.Convert(read, typeof(object)), target).Compile();
        }
    }

    /// <summary>
    /// One field of a <see cref="Shape"/>: its key, a compiled getter and setter (readonly fields included), and, for a field whose type is a
    /// scalar value type or a string, a getter of the value as it is written (a number, a boolean, a string), so no value is boxed to write it.
    /// </summary>
    private sealed class FieldAccess
    {
        private readonly Action<object, object?> _set;
        private readonly object? _default;

        public FieldAccess(FieldInfo field, string key)
        {
            Key = key;
            Type = field.FieldType;
            _default = DefaultOf(Type);
            var target = Expression.Parameter(typeof(object));
            var read = Expression.Field(Expression.Convert(target, field.DeclaringType!), field);
            Get = Expression.Lambda<Func<object, object?>>(Expression.Convert(read, typeof(object)), target).Compile();
            _set = Setter(field);

            // A field of a scalar value type (or a string) holds a value of exactly that type, so its kind is known without looking at the value.
            Scalar = (Type.IsValueType && Type != typeof(IntPtr) && Type != typeof(UIntPtr)) || Type == typeof(string) ? ScalarKindOf(Type) : ScalarKind.None;
            switch (Scalar)
            {
                case ScalarKind.Enum or ScalarKind.Integer:
                    // Checked, as Convert.ToInt64 is (an enum over ulong beyond long's range throws).
                    var number = Scalar == ScalarKind.Enum ? Expression.Convert(read, Enum.GetUnderlyingType(Type)) : (Expression)read;
                    Long = Compile<long>(Expression.ConvertChecked(number, typeof(long)), target);
                    break;
                case ScalarKind.Char:
                    Int = Compile<int>(Expression.Convert(read, typeof(int)), target);
                    break;
                case ScalarKind.Bool:
                    Bool = Compile<bool>(read, target);
                    break;
                case ScalarKind.Floating:
                    Double = Compile<double>(Expression.Convert(read, typeof(double)), target);
                    break;
                case ScalarKind.ULong:
                    ULong = Compile<ulong>(read, target);
                    break;
                case ScalarKind.String:
                    Text = Compile<string?>(read, target);
                    break;
                case ScalarKind.ContentId:
                    var toString = Type.GetMethod(nameof(ToString), Type.EmptyTypes)!;
                    Text = Compile<string?>(
                        toString.DeclaringType == Type
                            ? Expression.Call(read, toString)
                            : Expression.Call(Expression.Convert(read, typeof(object)), typeof(object).GetMethod(nameof(ToString))!),
                        target);
                    break;
            }
        }

        public string Key { get; }

        public Type Type { get; }

        public ScalarKind Scalar { get; }

        public Func<object, object?> Get { get; }

        public Func<object, long>? Long { get; }

        public Func<object, int>? Int { get; }

        public Func<object, bool>? Bool { get; }

        public Func<object, double>? Double { get; }

        public Func<object, ulong>? ULong { get; }

        public Func<object, string?>? Text { get; }

        /// <summary>Sets the field as <see cref="FieldInfo.SetValue(object, object)"/> did: a null value type is its default, a value of another type an <see cref="ArgumentException"/>.</summary>
        public void Set(object target, object? value)
        {
            try
            {
                _set(target, value ?? _default);
            }
            catch (InvalidCastException e)
            {
                throw new ArgumentException($"The field {Key} of a {target.GetType().Name} cannot hold what the host sent: {e.Message}", e);
            }
        }

        private static Func<object, T> Compile<T>(Expression body, ParameterExpression target) =>
            Expression.Lambda<Func<object, T>>(body, target).Compile();

        /// <summary>A setter that also sets readonly fields (records' and primary constructors'), which expression trees cannot.</summary>
        private static Action<object, object?> Setter(FieldInfo field)
        {
            var owner = field.DeclaringType!;
            var method = new DynamicMethod($"Set{field.Name}", null, [typeof(object), typeof(object)], typeof(StateCodec).Module, skipVisibility: true);
            var il = method.GetILGenerator();
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(owner.IsValueType ? OpCodes.Unbox : OpCodes.Castclass, owner);
            il.Emit(OpCodes.Ldarg_1);
            il.Emit(OpCodes.Unbox_Any, field.FieldType);
            il.Emit(OpCodes.Stfld, field);
            il.Emit(OpCodes.Ret);
            return method.CreateDelegate<Action<object, object?>>();
        }
    }
}
