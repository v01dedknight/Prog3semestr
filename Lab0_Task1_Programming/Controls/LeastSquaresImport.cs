using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.VisualBasic.FileIO;

namespace Lab0_Task1_Programming.Controls
{
    internal static class LeastSquaresImport
    {
        public const int MaxPoints = 10000;
        public static bool TryNumber(string? text, out double value)
        {
            return double.TryParse((text ?? "").Trim().Replace(',', '.'), NumberStyles.Float,
                CultureInfo.InvariantCulture, out value) && double.IsFinite(value) && Math.Abs(value) <= 1e100;
        }

        public static void AddRow(List<ApproximationPoint> points, string? x, string? y, int row, ref bool first)
        {
            if (string.IsNullOrWhiteSpace(x) && string.IsNullOrWhiteSpace(y)) return;
            if (first && string.Equals(x?.Trim().TrimStart('\uFEFF'), "x", StringComparison.OrdinalIgnoreCase)
                && string.Equals(y?.Trim(), "y", StringComparison.OrdinalIgnoreCase)) { first = false; return; }
            first = false;
            if (!TryNumber(x, out double xx) || !TryNumber(y, out double yy))
                throw new InvalidDataException($"Строка {row}: в столбцах A и B должны быть числа x и y (|число| ≤ 1e100).");
            if (points.Count >= MaxPoints) throw new InvalidDataException($"Допустимо не более {MaxPoints} точек.");
            points.Add(new ApproximationPoint(xx, yy));
        }

        public static List<ApproximationPoint> FromCsv(string csv)
        {
            var points = new List<ApproximationPoint>();
            using var parser = new TextFieldParser(new StringReader(csv.TrimStart('\uFEFF')));
            parser.SetDelimiters(","); parser.HasFieldsEnclosedInQuotes = true;
            bool first = true;
            while (!parser.EndOfData)
            {
                int row = (int)parser.LineNumber;
                string[]? fields = parser.ReadFields();
                if (fields == null) continue;
                AddRow(points, fields.ElementAtOrDefault(0), fields.ElementAtOrDefault(1), row, ref first);
            }
            if (points.Count == 0) throw new InvalidDataException("В таблице нет пар x, y.");
            return points;
        }

        public static string GoogleCsvUrl(string text)
        {
            if (!Uri.TryCreate(text.Trim(), UriKind.Absolute, out var uri) || uri.Scheme != "https" || uri.Host != "docs.google.com")
                throw new ArgumentException("Вставьте HTTPS-ссылку на Google Sheets (docs.google.com).");
            Match published = Regex.Match(uri.AbsolutePath, @"^/spreadsheets/d/e/([A-Za-z0-9_-]+)(?:/|$)");
            Match normal = Regex.Match(uri.AbsolutePath, @"^/spreadsheets/d/([A-Za-z0-9_-]+)(?:/|$)");
            Match gid = Regex.Match(uri.Query + "&" + uri.Fragment.TrimStart('#'), @"[?&]gid=(\d+)");
            string sheet = gid.Success ? gid.Groups[1].Value : "0";
            if (published.Success) return $"https://docs.google.com/spreadsheets/d/e/{published.Groups[1].Value}/pub?output=csv&gid={sheet}";
            if (normal.Success) return $"https://docs.google.com/spreadsheets/d/{normal.Groups[1].Value}/export?format=csv&gid={sheet}";
            throw new ArgumentException("Не удалось определить ID Google Sheets.");
        }

        public static List<ApproximationPoint> FromExcel(string path)
        {
            using var archive = ZipFile.OpenRead(path);
            XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
            XNamespace rel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
            XNamespace pkg = "http://schemas.openxmlformats.org/package/2006/relationships";
            XDocument Load(string name)
            {
                var entry = archive.GetEntry(name) ?? throw new InvalidDataException($"Не найден {name}.");
                using var stream = entry.Open(); return XDocument.Load(stream);
            }
            var workbook = Load("xl/workbook.xml");
            string id = (string?)workbook.Descendants(ns + "sheet").FirstOrDefault()?.Attribute(rel + "id")
                ?? throw new InvalidDataException("Нет листов Excel.");
            string target = (string?)Load("xl/_rels/workbook.xml.rels").Descendants(pkg + "Relationship")
                .FirstOrDefault(e => (string?)e.Attribute("Id") == id)?.Attribute("Target")
                ?? throw new InvalidDataException("Не найден первый лист Excel.");
            string sheet = new Uri(new Uri("https://example.invalid/xl/workbook.xml"), target).AbsolutePath.TrimStart('/');
            var shared = archive.GetEntry("xl/sharedStrings.xml") == null ? new List<string>() :
                Load("xl/sharedStrings.xml").Descendants(ns + "si")
                    .Select(e => string.Concat(e.Descendants(ns + "t").Select(t => t.Value))).ToList();
            string Value(XElement c)
            {
                string t = (string?)c.Attribute("t") ?? "";
                string s = c.Element(ns + "v")?.Value ?? "";
                if (t == "inlineStr") return string.Concat(c.Descendants(ns + "t").Select(e => e.Value));
                if (t == "s" && int.TryParse(s, out int i) && i >= 0 && i < shared.Count) return shared[i];
                if (t == "e" || t == "b" || (c.Element(ns + "f") != null && s.Length == 0)) return "#ERROR";
                return s;
            }
            var points = new List<ApproximationPoint>(); bool first = true; int number = 0;
            foreach (var row in Load(sheet).Descendants(ns + "row"))
            {
                number++;
                string? x = null, y = null;
                foreach (var c in row.Elements(ns + "c"))
                {
                    string address = (string?)c.Attribute("r") ?? "";
                    string col = Regex.Match(address, @"^[A-Za-z]+").Value.ToUpperInvariant();
                    if (col == "A") x = Value(c); else if (col == "B") y = Value(c);
                }
                AddRow(points, x, y, (int?)row.Attribute("r") ?? number, ref first);
            }
            if (points.Count == 0) throw new InvalidDataException("В первом листе Excel нет пар x, y в столбцах A и B.");
            return points;
        }
    }
}
