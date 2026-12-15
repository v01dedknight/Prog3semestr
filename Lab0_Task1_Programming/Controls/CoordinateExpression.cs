using System.Globalization;

namespace Lab0_Task1_Programming.Controls
{
    /// <summary>
    /// Parses a mathematical expression once into a reusable function of x and y.
    /// Expressions use normal operator precedence and right-associative powers.
    /// </summary>
    internal sealed class CoordinateExpression
    {
        private readonly string _text;
        private readonly Func<double, double, double> _evaluate;
        private int _position;

        public string DisplayFormula => _text;
        public bool UsesY { get; private set; }
        public double Evaluate(double x) => UsesY
            ? throw new ArgumentException("Функция зависит от y; требуется вторая координата.")
            : _evaluate(x, 0);
        
        public CoordinateExpression(string formula)
        {
            if (string.IsNullOrWhiteSpace(formula))
                throw new FormatException("Введите формулу f(x) или f(x,y).");

            string original = formula.Trim();
            if (original.Length > 256) throw new FormatException("Формула слишком длинная (максимум 256 символов).");
            bool explicitCurve = false;
            int equals = original.IndexOf('=');
            if (equals >= 0)
            {
                string prefix = original[..equals].Replace(" ", "").ToLowerInvariant();
                if (prefix != "f(x,y)" && prefix != "f(x;y)" && prefix != "z" && prefix != "f(x)" && prefix != "y")
                    throw new FormatException("Перед '=' допускается f(x), y, f(x,y) или z.");
                explicitCurve = prefix is "y" or "f(x)";
                original = original[(equals + 1)..];
            }

            original = original.Replace("Math.", "", StringComparison.OrdinalIgnoreCase)
                .Replace('×', '*').Replace('÷', '/')
                .Replace('−', '-')
                .Replace(',', '.');

            _text = original;

            _evaluate = ParseExpression();
            if (explicitCurve && UsesY) throw new FormatException("В функции y=f(x) справа допустима только переменная x.");
            SkipWhitespace();
            if (_position < _text.Length)
                throw Error($"Лишний символ '{_text[_position]}'.");
        }

        public double Evaluate(double x, double y) => _evaluate(x, y);

        private Func<double, double, double> ParseExpression()
        {
            var left = ParseTerm();
            while (true)
            {
                if (Eat('+')) { var a = left; var b = ParseTerm(); left = (x, y) => a(x, y) + b(x, y); }
                else if (Eat('-')) { var a = left; var b = ParseTerm(); left = (x, y) => a(x, y) - b(x, y); }
                else return left;
            }
        }

        private Func<double, double, double> ParseTerm()
        {
            var left = ParseUnary();
            while (true)
            {
                if (Eat('*')) { var a = left; var b = ParseUnary(); left = (x, y) => a(x, y) * b(x, y); }
                else if (Eat('/')) { var a = left; var b = ParseUnary(); left = (x, y) => a(x, y) / b(x, y); }
                else return left;
            }
        }

        private Func<double, double, double> ParseUnary()
        {
            if (Eat('+')) return ParseUnary();
            if (Eat('-')) { var value = ParseUnary(); return (x, y) => -value(x, y); }
            return ParsePower();
        }

        private Func<double, double, double> ParsePower()
        {
            var left = ParsePrimary();
            if (Eat('^'))
            {
                var exponent = ParseUnary(); // right associative: 2^3^2 = 2^(3^2)
                return (x, y) => Math.Pow(left(x, y), exponent(x, y));
            }
            return left;
        }

        private Func<double, double, double> ParsePrimary()
        {
            if (Eat('('))
            {
                var inner = ParseExpression();
                Require(')');
                return inner;
            }

            SkipWhitespace();
            if (_position < _text.Length && (char.IsDigit(_text[_position]) || _text[_position] == '.'))
            {
                double number = ReadNumber();
                return (_, _) => number;
            }

            if (_position >= _text.Length || (!char.IsLetter(_text[_position]) && _text[_position] != 'π'))
                throw Error("Ожидалось число, x, y, функция или скобка.");

            string name = ReadIdentifier().ToLowerInvariant();
            if (name == "x") return (x, y) => x;
            if (name == "y") { UsesY = true; return (x, y) => y; }
            if (name == "e") return (_, _) => Math.E;
            if (name is "pi" or "π") return (_, _) => Math.PI;

            Require('(');
            var arg = ParseExpression();
            Require(')');
            return name switch
            {
                "sin" => (x, y) => Math.Sin(arg(x, y)),
                "cos" => (x, y) => Math.Cos(arg(x, y)),
                "tan" or "tg" => (x, y) => Math.Tan(arg(x, y)),
                "asin" => (x, y) => Math.Asin(arg(x, y)),
                "acos" => (x, y) => Math.Acos(arg(x, y)),
                "atan" or "arctan" => (x, y) => Math.Atan(arg(x, y)),
                "sqrt" => (x, y) => Math.Sqrt(arg(x, y)),
                "abs" => (x, y) => Math.Abs(arg(x, y)),
                "exp" => (x, y) => Math.Exp(arg(x, y)),
                "ln" or "log" => (x, y) => Math.Log(arg(x, y)),
                "log10" => (x, y) => Math.Log10(arg(x, y)),
                "floor" => (x, y) => Math.Floor(arg(x, y)),
                "ceil" or "ceiling" => (x, y) => Math.Ceiling(arg(x, y)),
                "round" => (x, y) => Math.Round(arg(x, y)),
                "sinh" => (x, y) => Math.Sinh(arg(x, y)),
                "cosh" => (x, y) => Math.Cosh(arg(x, y)),
                "tanh" => (x, y) => Math.Tanh(arg(x, y)),
                "sign" => (x, y) => Math.Sign(arg(x, y)),
                _ => throw Error($"Неизвестная математическая функция '{name}'.")
            };
        }

        private double ReadNumber()
        {
            int start = _position;
            bool hasDigits = false;
            while (_position < _text.Length && char.IsDigit(_text[_position])) { hasDigits = true; _position++; }
            if (_position < _text.Length && _text[_position] == '.')
            {
                _position++;
                while (_position < _text.Length && char.IsDigit(_text[_position])) { hasDigits = true; _position++; }
            }
            if (!hasDigits) throw Error("Некорректное число.");

            if (_position < _text.Length && (_text[_position] == 'e' || _text[_position] == 'E'))
            {
                int saved = _position;
                int pos = saved + 1;
                if (pos < _text.Length && (_text[pos] == '+' || _text[pos] == '-')) pos++;
                if (pos < _text.Length && char.IsDigit(_text[pos]))
                {
                    pos++;
                    while (pos < _text.Length && char.IsDigit(_text[pos])) pos++;
                    _position = pos;
                }
            }

            string token = _text[start.._position];
            if (!double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out double result) || !double.IsFinite(result))
                throw Error($"Недопустимое число '{token}'.");
            return result;
        }

        private string ReadIdentifier()
        {
            int start = _position;
            while (_position < _text.Length && (char.IsLetterOrDigit(_text[_position]) || _text[_position] == '_')) _position++;
            return _text[start.._position];
        }

        private bool Eat(char character)
        {
            SkipWhitespace();
            if (_position >= _text.Length || _text[_position] != character) return false;
            _position++;
            return true;
        }
        private void Require(char character)
        {
            if (!Eat(character)) throw Error($"Ожидался символ '{character}'.");
        }
        private void SkipWhitespace()
        {
            while (_position < _text.Length && char.IsWhiteSpace(_text[_position])) _position++;
        }
        private FormatException Error(string message) =>
            new($"Ошибка формулы в позиции {_position + 1}: {message} Проверьте скобки и знаки операций.");
    }
}
