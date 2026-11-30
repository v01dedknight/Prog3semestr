using System.Globalization;


namespace Lab0_Task1_Programming.Controls
{
    /// <summary>
    /// Автоматическое дифференцирование той же формулы, которая используется на графике.
    /// </summary>
    internal sealed class NewtonDerivativeExpression
    {
        private readonly string _text;
        private readonly Func<double, Jet> _evaluate;
        private int _position;

        // MathExpression already validates and normalizes the source formula.
        internal NewtonDerivativeExpression(MathExpression expression)
        {
            _text = expression.DisplayFormula;
            _evaluate = ParseExpression();
            SkipWhitespace();
            if (_position < _text.Length)
                throw Error($"Лишний символ '{_text[_position]}'.");
        }

        internal (double First, double Second) Derivatives(double x)
        {
            Jet j = _evaluate(x);
            if (!double.IsFinite(j.Value) || !double.IsFinite(j.First))
                throw new ArithmeticException($"Функция или её производная не определена при x = {x:G17}.");
            return (j.First, j.Second);
        }

        // Второй порядок автоматического дифференцирования: (f, f', f'').
        // Производные получаются по правилам суммы, произведения и сложной функции,
        // без разностного шага и вычитания почти одинаковых значений f.
        private readonly record struct Jet(double Value, double First, double Second, bool Constant)
        {
            internal static Jet Number(double v) => new(v, 0, 0, true);
            internal static Jet Variable(double v) => new(v, 1, 0, false);
            internal static Jet Compose(Jet u, double v, double d, double dd)
            {
                if (u.Constant) return Number(v);
                return new(v, d * u.First, dd * u.First * u.First + d * u.Second, false);
            }
            public static Jet operator +(Jet a, Jet b) => new(a.Value + b.Value, a.First + b.First, a.Second + b.Second, a.Constant && b.Constant);
            public static Jet operator -(Jet a, Jet b) => new(a.Value - b.Value, a.First - b.First, a.Second - b.Second, a.Constant && b.Constant);
            public static Jet operator -(Jet a) => new(-a.Value, -a.First, -a.Second, a.Constant);
            public static Jet operator *(Jet a, Jet b) => new(a.Value * b.Value,
                a.First * b.Value + a.Value * b.First,
                a.Second * b.Value + 2 * a.First * b.First + a.Value * b.Second,
                a.Constant && b.Constant);
            public static Jet operator /(Jet a, Jet b)
            {
                double v = a.Value / b.Value;
                if (a.Constant && b.Constant) return Number(v);
                double d = (a.First - v * b.First) / b.Value;
                return new(v, d, (a.Second - 2 * d * b.First - v * b.Second) / b.Value, false);
            }
            internal static Jet Pow(Jet u, Jet v)
            {
                double y = Math.Pow(u.Value, v.Value);
                if (u.Constant && v.Constant) return Number(y);
                if (v.Constant)
                {
                    double n = v.Value;
                    if (n == 0) return Number(y);
                    if (n == 1) return u;
                    if (n == 2) return u * u;
                    return Compose(u, y, n * Math.Pow(u.Value, n - 1), n * (n - 1) * Math.Pow(u.Value, n - 2));
                }
                // Переменный показатель: u^v = exp(v * ln(u)), u > 0.
                if (u.Value <= 0) return new(y, double.NaN, double.NaN, false);
                Jet w = v * Function("ln", u);
                return Compose(w, y, y, y);
            }
            internal static Jet Function(string name, Jet u)
            {
                double t = u.Value;
                double v, d, dd;
                switch (name)
                {
                    case "sin": v = Math.Sin(t); d = Math.Cos(t); dd = -v; break;
                    case "cos": v = Math.Cos(t); d = -Math.Sin(t); dd = -v; break;
                    case "tan": case "tg": v = Math.Tan(t); d = 1 + v * v; dd = 2 * v * d; break;
                    case "asin": v = Math.Asin(t); d = 1 / Math.Sqrt(1 - t * t); dd = t * d * d * d; break;
                    case "acos": v = Math.Acos(t); d = -1 / Math.Sqrt(1 - t * t); dd = t * d * d * d; break;
                    case "atan": case "arctan": v = Math.Atan(t); d = 1 / (1 + t * t); dd = -2 * t * d * d; break;
                    case "sqrt": v = Math.Sqrt(t); d = 0.5 / v; dd = -0.25 / (t * v); break;
                    case "abs": v = Math.Abs(t); d = t == 0 ? double.NaN : Math.Sign(t); dd = t == 0 ? double.NaN : 0; break;
                    case "exp": v = Math.Exp(t); d = v; dd = v; break;
                    case "ln": case "log": v = Math.Log(t); d = 1 / t; dd = -d / t; break;
                    case "log10": v = Math.Log10(t); d = 1 / (t * Math.Log(10)); dd = -d / t; break;
                    case "sinh": v = Math.Sinh(t); d = Math.Cosh(t); dd = v; break;
                    case "cosh": v = Math.Cosh(t); d = Math.Sinh(t); dd = v; break;
                    case "tanh": v = Math.Tanh(t); d = 1 / Math.Cosh(t); d *= d; dd = -2 * v * d; break;
                    // У ступенчатых функций нет пригодной для Ньютона производной в точках скачка.
                    // Консервативно не подтверждаем экстремум выражения с такой функцией.
                    case "floor": v = Math.Floor(t); d = dd = double.NaN; break;
                    case "ceil": case "ceiling": v = Math.Ceiling(t); d = dd = double.NaN; break;
                    case "round": v = Math.Round(t); d = dd = double.NaN; break;
                    case "sign": v = Math.Sign(t); d = dd = double.NaN; break;
                    default: throw new FormatException($"Неизвестная функция {name}.");
                }
                return Compose(u, v, d, dd);
            }
        }

        private Func<double, Jet> ParseExpression()
        {
            var left = ParseTerm();
            while (true)
            {
                if (Eat('+')) { var a = left; var b = ParseTerm(); left = x => a(x) + b(x); }
                else if (Eat('-')) { var a = left; var b = ParseTerm(); left = x => a(x) - b(x); }
                else return left;
            }
        }

        private Func<double, Jet> ParseTerm()
        {
            var left = ParseUnary();
            while (true)
            {
                if (Eat('*')) { var a = left; var b = ParseUnary(); left = x => a(x) * b(x); }
                else if (Eat('/')) { var a = left; var b = ParseUnary(); left = x => a(x) / b(x); }
                else return left;
            }
        }

        private Func<double, Jet> ParseUnary()
        {
            if (Eat('+')) return ParseUnary();
            if (Eat('-')) { var value = ParseUnary(); return x => -value(x); }
            return ParsePower();
        }

        private Func<double, Jet> ParsePower()
        {
            var left = ParsePrimary();
            if (Eat('^'))
            {
                var exponent = ParseUnary(); // right associative: 2^3^2 = 2^(3^2)
                return x => Jet.Pow(left(x), exponent(x));
            }
            return left;
        }

        private Func<double, Jet> ParsePrimary()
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
                return _ => Jet.Number(number);
            }

            if (_position >= _text.Length || (!char.IsLetter(_text[_position]) && _text[_position] != 'π'))
                throw Error("Ожидалось число, x, функция или скобка.");

            string name = ReadIdentifier().ToLowerInvariant();
            if (name == "x") return Jet.Variable;
            if (name == "e") return _ => Jet.Number(Math.E);
            if (name is "pi" or "π") return _ => Jet.Number(Math.PI);

            Require('(');
            var arg = ParseExpression();
            Require(')');
            return x => Jet.Function(name, arg(x));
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
