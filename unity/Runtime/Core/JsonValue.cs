#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;

namespace LocCapture.Core
{
    internal enum JsonValueKind
    {
        Null,
        Bool,
        String,
        Integer,
        Float,
        Double,
        Array,
        Object,
        /// <summary>A number token already formatted by the serializer. Not for use in native or extensions.</summary>
        PreformattedNumber,
    }

    /// <summary>
    /// A JSON value that keeps object members in insertion order.
    /// Used for <c>native</c> and <c>extensions</c>, for the configuration reader, and inside the serializer.
    /// Adding a key that already exists in the same object throws.
    /// </summary>
    internal sealed class JsonValue
    {
        public static JsonValue Null => new JsonValue(JsonValueKind.Null);

        public JsonValueKind Kind { get; }

        private readonly bool _bool;
        private readonly string _string;
        private readonly long _long;
        private readonly float _float;
        private readonly double _double;
        private readonly List<JsonValue> _items;
        private readonly List<KeyValuePair<string, JsonValue>> _members;
        private readonly Dictionary<string, int> _memberIndex;

        private JsonValue(JsonValueKind kind)
        {
            Kind = kind;
            if (kind == JsonValueKind.Array) _items = new List<JsonValue>();
            if (kind == JsonValueKind.Object)
            {
                _members = new List<KeyValuePair<string, JsonValue>>();
                _memberIndex = new Dictionary<string, int>(System.StringComparer.Ordinal);
            }
        }

        private JsonValue(bool value) : this(JsonValueKind.Bool) { _bool = value; }
        private JsonValue(long value) : this(JsonValueKind.Integer) { _long = value; }
        private JsonValue(float value) : this(JsonValueKind.Float) { _float = value; }
        private JsonValue(double value) : this(JsonValueKind.Double) { _double = value; }
        private JsonValue(JsonValueKind kind, string value) : this(kind) { _string = value; }

        public static JsonValue NewObject() => new JsonValue(JsonValueKind.Object);
        public static JsonValue NewArray() => new JsonValue(JsonValueKind.Array);
        public static JsonValue FromBool(bool value) => new JsonValue(value);
        public static JsonValue FromLong(long value) => new JsonValue(value);
        public static JsonValue FromFloat(float value) => new JsonValue(value);
        public static JsonValue FromDouble(double value) => new JsonValue(value);
        public static JsonValue FromString(string value) => value == null ? Null : new JsonValue(JsonValueKind.String, value);

        internal static JsonValue FromPreformattedNumber(string token) => new JsonValue(JsonValueKind.PreformattedNumber, token);

        public static implicit operator JsonValue(string value) => FromString(value);
        public static implicit operator JsonValue(bool value) => FromBool(value);
        public static implicit operator JsonValue(int value) => FromLong(value);
        public static implicit operator JsonValue(long value) => FromLong(value);
        public static implicit operator JsonValue(float value) => FromFloat(value);
        public static implicit operator JsonValue(double value) => FromDouble(value);

        public bool BoolValue { get { Expect(JsonValueKind.Bool); return _bool; } }
        public string StringValue { get { Expect(JsonValueKind.String); return _string; } }
        public long LongValue { get { Expect(JsonValueKind.Integer); return _long; } }
        public float FloatValue { get { Expect(JsonValueKind.Float); return _float; } }
        public double DoubleValue { get { Expect(JsonValueKind.Double); return _double; } }
        internal string PreformattedToken { get { Expect(JsonValueKind.PreformattedNumber); return _string; } }

        public IReadOnlyList<JsonValue> Items { get { Expect(JsonValueKind.Array); return _items; } }
        public IReadOnlyList<KeyValuePair<string, JsonValue>> Members { get { Expect(JsonValueKind.Object); return _members; } }

        public bool ContainsKey(string key)
        {
            Expect(JsonValueKind.Object);
            return key != null && _memberIndex.ContainsKey(key);
        }

        public bool TryGetMember(string key, out JsonValue value)
        {
            Expect(JsonValueKind.Object);
            if (key != null && _memberIndex.TryGetValue(key, out int index))
            {
                value = _members[index].Value;
                return true;
            }
            value = null;
            return false;
        }

        /// <summary>Adds an object member. Throws if the key already exists in this object.</summary>
        public JsonValue Add(string key, JsonValue value)
        {
            Expect(JsonValueKind.Object);
            if (key == null) throw new LocCaptureException("A JSON object key must not be null.");
            if (_memberIndex.ContainsKey(key))
                throw new LocCaptureException("Duplicate key '" + key + "' in JSON object.");
            _memberIndex.Add(key, _members.Count);
            _members.Add(new KeyValuePair<string, JsonValue>(key, value ?? Null));
            return this;
        }

        /// <summary>Adds an array item.</summary>
        public JsonValue Add(JsonValue item)
        {
            Expect(JsonValueKind.Array);
            _items.Add(item ?? Null);
            return this;
        }

        private void Expect(JsonValueKind kind)
        {
            if (Kind != kind)
                throw new LocCaptureException("JSON value is " + Kind + ", not " + kind + ".");
        }
    }
}
#endif
