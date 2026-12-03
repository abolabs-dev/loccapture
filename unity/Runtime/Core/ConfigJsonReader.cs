#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Globalization;
using System.Text;

namespace LocCapture.Core
{
    /// <summary>
    /// Strict JSON reader (RFC 8259) for the key adapter configuration file.
    /// A leading BOM (U+FEFF) is skipped. Duplicate keys in any object are an error.
    /// Integer literals (no fraction, no exponent) that fit in a long become <see cref="JsonValueKind.Integer"/>;
    /// every other number becomes <see cref="JsonValueKind.Double"/>.
    /// All errors are <see cref="LocCaptureConfigException"/>.
    /// </summary>
    internal sealed class ConfigJsonReader
    {
        private const int MaxDepth = 64;

        private readonly string _text;
        private int _pos;

        private ConfigJsonReader(string text)
        {
            _text = text;
        }

        public static JsonValue Parse(string text)
        {
            if (text == null) throw new LocCaptureConfigException("Configuration text is null.");
            var reader = new ConfigJsonReader(text);
            if (text.Length > 0 && text[0] == '\uFEFF') reader._pos = 1;
            reader.SkipWhitespace();
            JsonValue value = reader.ReadValue(0);
            reader.SkipWhitespace();
            if (reader._pos != text.Length)
                throw reader.Error("unexpected content after the JSON value");
            return value;
        }

        private JsonValue ReadValue(int depth)
        {
            if (depth > MaxDepth) throw Error("nesting is deeper than " + MaxDepth + " levels");
            if (_pos >= _text.Length) throw Error("unexpected end of text, a value was expected");
            char c = _text[_pos];
            switch (c)
            {
                case '{': return ReadObject(depth);
                case '[': return ReadArray(depth);
                case '"': return JsonValue.FromString(ReadString());
                case 't': ExpectWord("true"); return JsonValue.FromBool(true);
                case 'f': ExpectWord("false"); return JsonValue.FromBool(false);
                case 'n': ExpectWord("null"); return JsonValue.Null;
                default:
                    if (c == '-' || (c >= '0' && c <= '9')) return ReadNumber();
                    throw Error("unexpected character '" + c + "'");
            }
        }

        private JsonValue ReadObject(int depth)
        {
            JsonValue obj = JsonValue.NewObject();
            _pos++; // {
            SkipWhitespace();
            if (Peek() == '}') { _pos++; return obj; }
            while (true)
            {
                SkipWhitespace();
                if (Peek() != '"') throw Error("an object key (string) was expected");
                int keyPos = _pos;
                string key = ReadString();
                if (obj.ContainsKey(key))
                    throw new LocCaptureConfigException("Invalid configuration: duplicate key \"" + key + "\" in one JSON object (at offset " + keyPos + ").");
                SkipWhitespace();
                if (Peek() != ':') throw Error("':' was expected after an object key");
                _pos++;
                SkipWhitespace();
                JsonValue value = ReadValue(depth + 1);
                obj.Add(key, value);
                SkipWhitespace();
                char c = Peek();
                if (c == ',') { _pos++; continue; }
                if (c == '}') { _pos++; return obj; }
                throw Error("',' or '}' was expected in an object");
            }
        }

        private JsonValue ReadArray(int depth)
        {
            JsonValue array = JsonValue.NewArray();
            _pos++; // [
            SkipWhitespace();
            if (Peek() == ']') { _pos++; return array; }
            while (true)
            {
                SkipWhitespace();
                array.Add(ReadValue(depth + 1));
                SkipWhitespace();
                char c = Peek();
                if (c == ',') { _pos++; continue; }
                if (c == ']') { _pos++; return array; }
                throw Error("',' or ']' was expected in an array");
            }
        }

        private string ReadString()
        {
            _pos++; // opening quote
            var sb = new StringBuilder();
            while (true)
            {
                if (_pos >= _text.Length) throw Error("unterminated string");
                char c = _text[_pos++];
                if (c == '"') return sb.ToString();
                if (c < 0x20) throw Error("control character U+" + ((int)c).ToString("X4", CultureInfo.InvariantCulture) + " inside a string must be escaped", _pos - 1);
                if (c != '\\') { sb.Append(c); continue; }

                if (_pos >= _text.Length) throw Error("unterminated escape sequence");
                char e = _text[_pos++];
                switch (e)
                {
                    case '"': sb.Append('"'); break;
                    case '\\': sb.Append('\\'); break;
                    case '/': sb.Append('/'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'u': sb.Append(ReadHex4()); break;
                    default: throw Error("invalid escape sequence '\\" + e + "'", _pos - 1);
                }
            }
        }

        private char ReadHex4()
        {
            if (_pos + 4 > _text.Length) throw Error("incomplete \\u escape");
            int value = 0;
            for (int i = 0; i < 4; i++)
            {
                char h = _text[_pos++];
                int digit;
                if (h >= '0' && h <= '9') digit = h - '0';
                else if (h >= 'a' && h <= 'f') digit = h - 'a' + 10;
                else if (h >= 'A' && h <= 'F') digit = h - 'A' + 10;
                else throw Error("invalid hex digit '" + h + "' in \\u escape", _pos - 1);
                value = value * 16 + digit;
            }
            return (char)value;
        }

        private JsonValue ReadNumber()
        {
            int start = _pos;
            bool isInteger = true;
            if (Peek() == '-') _pos++;
            char c = Peek();
            if (c == '0')
            {
                _pos++;
            }
            else if (c >= '1' && c <= '9')
            {
                while (IsDigit(Peek())) _pos++;
            }
            else
            {
                throw Error("invalid number");
            }

            if (Peek() == '.')
            {
                isInteger = false;
                _pos++;
                if (!IsDigit(Peek())) throw Error("a digit was expected after '.'");
                while (IsDigit(Peek())) _pos++;
            }

            c = Peek();
            if (c == 'e' || c == 'E')
            {
                isInteger = false;
                _pos++;
                c = Peek();
                if (c == '+' || c == '-') _pos++;
                if (!IsDigit(Peek())) throw Error("a digit was expected in the exponent");
                while (IsDigit(Peek())) _pos++;
            }

            string token = _text.Substring(start, _pos - start);
            if (isInteger && long.TryParse(token, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long l))
                return JsonValue.FromLong(l);
            if (!double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out double d))
                d = token[0] == '-' ? double.NegativeInfinity : double.PositiveInfinity;
            return JsonValue.FromDouble(d);
        }

        private void ExpectWord(string word)
        {
            if (string.CompareOrdinal(_text, _pos, word, 0, word.Length) != 0 || _pos + word.Length > _text.Length)
                throw Error("invalid literal, '" + word + "' was expected");
            _pos += word.Length;
        }

        private void SkipWhitespace()
        {
            while (_pos < _text.Length)
            {
                char c = _text[_pos];
                if (c == ' ' || c == '\t' || c == '\n' || c == '\r') _pos++;
                else break;
            }
        }

        private char Peek()
        {
            return _pos < _text.Length ? _text[_pos] : '\0';
        }

        private static bool IsDigit(char c)
        {
            return c >= '0' && c <= '9';
        }

        private LocCaptureConfigException Error(string reason)
        {
            return Error(reason, _pos);
        }

        private LocCaptureConfigException Error(string reason, int offset)
        {
            return new LocCaptureConfigException("Invalid configuration: not valid JSON: " + reason + " (at offset " + offset + ").");
        }
    }
}
#endif
