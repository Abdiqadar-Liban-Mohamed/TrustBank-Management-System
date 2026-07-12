using System;
using System.Text.RegularExpressions;

namespace Bank_Managemenrt_System
{
    /// <summary>Light T-SQL to SQLite translation for common TrustBank queries.</summary>
    public static class SqlDialect
    {
        public static string ToSqlite(string sql)
        {
            if (string.IsNullOrWhiteSpace(sql)) return sql;

            sql = Regex.Replace(sql, @"\bdbo\.", "", RegexOptions.IgnoreCase);
            sql = Regex.Replace(sql, @"\bGETDATE\s*\(\s*\)", "datetime('now','localtime')", RegexOptions.IgnoreCase);
            sql = Regex.Replace(sql, @"\bISNULL\s*\(", "IFNULL(", RegexOptions.IgnoreCase);

            var top = Regex.Match(sql, @"^\s*SELECT\s+TOP\s+(\d+)\s+", RegexOptions.IgnoreCase);
            if (top.Success)
            {
                var n = top.Groups[1].Value;
                sql = Regex.Replace(sql, @"^\s*SELECT\s+TOP\s+\d+\s+", "SELECT ", RegexOptions.IgnoreCase);
                if (!Regex.IsMatch(sql, @"\bLIMIT\b", RegexOptions.IgnoreCase))
                    sql = sql.Trim().TrimEnd(';') + " LIMIT " + n;
            }

            // Balanced CAST(... AS DATE) -> date(...)
            sql = ReplaceCastAsDate(sql);

            // Common today comparisons that still break after nested CAST
            sql = Regex.Replace(
                sql,
                @"date\s*\(\s*datetime\s*\(\s*'now'\s*,\s*'localtime'\s*\)\s*\)",
                "date('now','localtime')",
                RegexOptions.IgnoreCase);

            return sql;
        }

        private static string ReplaceCastAsDate(string sql)
        {
            var result = new System.Text.StringBuilder();
            int i = 0;
            while (i < sql.Length)
            {
                var match = Regex.Match(sql.Substring(i), @"CAST\s*\(", RegexOptions.IgnoreCase);
                if (!match.Success)
                {
                    result.Append(sql.Substring(i));
                    break;
                }

                result.Append(sql, i, match.Index);
                int start = i + match.Index + match.Length;
                int depth = 1;
                int j = start;
                while (j < sql.Length && depth > 0)
                {
                    if (sql[j] == '(') depth++;
                    else if (sql[j] == ')') depth--;
                    j++;
                }

                if (depth != 0)
                {
                    result.Append(sql.Substring(i + match.Index));
                    break;
                }

                var innerWithClose = sql.Substring(start, j - start); // includes final ')'
                var inner = innerWithClose.Substring(0, innerWithClose.Length - 1);
                var asDate = Regex.Match(inner, @"^(.*)\s+AS\s+DATE\s*$", RegexOptions.IgnoreCase | RegexOptions.Singleline);
                if (asDate.Success)
                    result.Append("date(").Append(asDate.Groups[1].Value.Trim()).Append(")");
                else
                    result.Append(sql, i + match.Index, j - (i + match.Index));

                i = j;
            }

            return result.ToString();
        }
    }
}
