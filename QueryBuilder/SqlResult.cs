using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace SqlKata
{
    /// <summary>Holds the SQL and parameter values produced by compiling a query or batch.</summary>
    public class SqlResult
    {
        /// <summary>The positional placeholder in <see cref="RawSql"/>. Defaults to <c>?</c>.</summary>
        public string ParameterPlaceholder { get; set; } = "?";
        /// <summary>Marks a literal placeholder that should not consume a binding.</summary>
        public string EscapeCharacter { get; set; } = "\\";

        /// <summary>Creates an empty result with the default placeholder and escape character.</summary>
        public SqlResult() { }

        /// <summary>Creates an empty result using the compiler's placeholder syntax.</summary>
        /// <param name="parameterPlaceholder">The token to replace with each bound value.</param>
        /// <param name="escapeCharacter">The prefix that protects a literal token.</param>
        public SqlResult(string parameterPlaceholder, string escapeCharacter)
        {
            ParameterPlaceholder = parameterPlaceholder;
            EscapeCharacter = escapeCharacter;
        }
        /// <summary>The compiled query, or <see langword="null"/> for a batch.</summary>
        public Query Query { get; set; }
        /// <summary>SQL with positional placeholders expanded for collection parameters, before names are assigned.</summary>
        public string RawSql { get; set; } = "";
        /// <summary>Values collected during compilation. A collection can supply several placeholders in <see cref="RawSql"/>.</summary>
        public List<object> Bindings { get; set; } = new List<object>();
        /// <summary>Parameterized SQL to execute with <see cref="NamedBindings"/>.</summary>
        public string Sql { get; set; } = "";
        /// <summary>Maps numbered parameter names in <see cref="Sql"/> to the flattened binding values.</summary>
        public Dictionary<string, object> NamedBindings = new Dictionary<string, object>();

        private static readonly Type[] NumberTypes =
        {
            typeof(int),
            typeof(long),
            typeof(decimal),
            typeof(double),
            typeof(float),
            typeof(short),
            typeof(ushort),
            typeof(ulong),
        };

        /// <summary>Renders SQL with values substituted for debugging. The text may contain sensitive data.</summary>
        /// <remarks>For execution, use <see cref="Sql"/> with <see cref="NamedBindings"/> to preserve parameterization.</remarks>
        /// <exception cref="Exception">A placeholder has no corresponding binding.</exception>
        public override string ToString()
        {
            var deepParameters = Helper.Flatten(Bindings).ToList();

            var subject = Helper.ReplaceAll(RawSql, ParameterPlaceholder, EscapeCharacter, i =>
            {
                if (i >= deepParameters.Count)
                {
                    throw new Exception(
                        $"Failed to retrieve a binding at index {i}, the total bindings count is {Bindings.Count}");
                }

                var value = deepParameters[i];
                return ChangeToSqlValue(value);
            });

            return Helper.RemoveEscapeCharacter(subject, ParameterPlaceholder, EscapeCharacter);
        }

        private string ChangeToSqlValue(object value)
        {
            if (value == null)
            {
                return "NULL";
            }

            if (Helper.IsArray(value))
            {
                return Helper.JoinArray(",", value as IEnumerable);
            }

            if (NumberTypes.Contains(value.GetType()))
            {
                return Convert.ToString(value, CultureInfo.InvariantCulture);
            }

            if (value is DateTime date)
            {
                if (date.Date == date)
                {
                    return "'" + date.ToString("yyyy-MM-dd") + "'";
                }

                return "'" + date.ToString("yyyy-MM-dd HH:mm:ss") + "'";
            }

            if (value is bool vBool)
            {
                return vBool ? "true" : "false";
            }

            if (value is Enum vEnum)
            {
                return Convert.ToInt32(vEnum) + $" /* {vEnum} */";
            }

            // fallback to string
            return "'" + value.ToString().Replace("'","''") + "'";
        }
    }
}
