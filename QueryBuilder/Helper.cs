using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace SqlKata
{
    /// <summary>Provides utilities for SQL text, column expressions, and parameter collections.</summary>
    public static class Helper
    {
        /// <summary>Tests whether a value is enumerable, excluding strings and byte arrays.</summary>
        /// <param name="value">The value to inspect.</param>
        /// <returns>True if the value is treated as a collection of bindings.</returns>
        public static bool IsArray(object value)
        {
            if (value is string)
            {
                return false;
            }

            if (value is byte[])
            {
                return false;
            }

            return value is IEnumerable;
        }

        /// <summary>
        /// Flattens one level of nested collections, keeping strings and byte arrays intact.
        /// </summary>
        /// <param name="array">The values to flatten.</param>
        /// <returns>The expanded values in enumeration order.</returns>
        public static IEnumerable<object> Flatten(IEnumerable<object> array)
        {
            foreach (var item in array)
            {
                if (IsArray(item))
                {
                    foreach (var sub in (item as IEnumerable))
                    {
                        yield return sub;
                    }
                }
                else
                {
                    yield return item;
                }

            }
        }

        /// <summary>Recursively flattens nested sequences, keeping strings and byte arrays intact.</summary>
        /// <param name="array">Values whose nested collections must implement <c>IEnumerable&lt;object&gt;</c>.</param>
        /// <returns>The leaf values in enumeration order.</returns>
        public static IEnumerable<object> FlattenDeep(IEnumerable<object> array)
        {
            return array.SelectMany(o => IsArray(o) ? FlattenDeep(o as IEnumerable<object>) : new[] { o });
        }

        /// <summary>Finds non-overlapping occurrences using ordinal comparison.</summary>
        /// <param name="str">The text to search.</param>
        /// <param name="value">The substring to find.</param>
        /// <returns>Zero-based start positions, or an empty sequence for a null or empty search value.</returns>
        public static IEnumerable<int> AllIndexesOf(string str, string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                yield break;
            }

            var index = 0;

            do
            {
                index = str.IndexOf(value, index, StringComparison.Ordinal);

                if (index == -1)
                {
                    yield break;
                }

                yield return index;

            } while ((index += value.Length) < str.Length);
        }

        /// <summary>Replaces unescaped occurrences of a single character using a callback.</summary>
        /// <param name="subject">The text to search.</param>
        /// <param name="match">The single character to match.</param>
        /// <param name="escapeCharacter">The prefix that protects a match from replacement.</param>
        /// <param name="callback">Maps each zero-based unescaped match number to replacement text.</param>
        /// <returns>The resulting text, with escaped matches left intact.</returns>
        public static string ReplaceAll(string subject, string match, string escapeCharacter, Func<int, string> callback)
        {
            if (string.IsNullOrWhiteSpace(subject) || !subject.Contains(match))
            {
                return subject;
            }

            var splitted = Regex.Split(subject, $@"(?<!{Regex.Escape(escapeCharacter)})[{Regex.Escape(match)}]", RegexOptions.None);

            return splitted.Skip(1)
              .Select((item, index) => callback(index) + item)
              .Aggregate(new StringBuilder(splitted.First()), (prev, right) => prev.Append(right))
              .ToString();
        }

        /// <summary>Removes the escape prefix immediately before a specified token.</summary>
        /// <param name="subject">The text to process.</param>
        /// <param name="match">The token to unescape.</param>
        /// <param name="escapeCharacter">The prefix to remove.</param>
        /// <returns>The text with escaped tokens replaced by the token itself.</returns>
        public static string RemoveEscapeCharacter(string subject, string match, string escapeCharacter)
        {
            var escapedRegex = new Regex($@"{Regex.Escape(escapeCharacter)}{Regex.Escape(match)}");
            return escapedRegex.Replace(subject, match);
        }

        /// <summary>Joins the string representations of the items in a sequence.</summary>
        /// <param name="glue">The separator between items.</param>
        /// <param name="array">The non-null items to join.</param>
        /// <returns>The joined text.</returns>
        public static string JoinArray(string glue, IEnumerable array)
        {
            var result = new List<string>();

            foreach (var item in array)
            {
                result.Add(item.ToString());
            }

            return string.Join(glue, result);
        }

        /// <summary>Expands each collection binding into a comma-separated list of placeholders.</summary>
        /// <param name="sql">SQL containing parameter placeholders.</param>
        /// <param name="placeholder">The single character marking a parameter.</param>
        /// <param name="escapeCharacter">The prefix that protects a placeholder from expansion.</param>
        /// <param name="bindings">Values in unescaped placeholder order.</param>
        /// <returns>SQL with one placeholder per collection element.</returns>
        public static string ExpandParameters(string sql, string placeholder, string escapeCharacter, object[] bindings)
        {
            return ReplaceAll(sql, placeholder, escapeCharacter ,i =>
            {
                var parameter = bindings[i];

                if (IsArray(parameter))
                {
                    var count = EnumerableCount(parameter as IEnumerable);
                    return string.Join(",", placeholder.Repeat(count));
                }

                return placeholder.ToString();
            });
        }

        /// <summary>Counts the items by enumerating the sequence.</summary>
        /// <param name="obj">The sequence to traverse.</param>
        /// <returns>The number of items encountered.</returns>
        public static int EnumerableCount(IEnumerable obj)
        {
            int count = 0;

            foreach (var item in obj)
            {
                count++;
            }

            return count;
        }

        /// <summary>Expands shorthand such as <c>users.{id,name}</c> into qualified column names.</summary>
        /// <param name="expression">A column expression with an optional schema and table prefix.</param>
        /// <returns>The expanded names, or a list containing the original expression if unmatched.</returns>
        public static List<string> ExpandExpression(string expression)
        {
            var regex = @"^(?:\w+\.){1,2}{([^}]*)}";
            var match = Regex.Match(expression, regex, RegexOptions.Multiline);

            if (!match.Success)
            {
                // we did not found a match return the string as is.
                return new List<string> { expression };
            }

            var table = expression.Substring(0, expression.IndexOf(".{"));

            var captures = match.Groups[1].Value;

            var cols = Regex.Split(captures, @"\s*,\s*", RegexOptions.Multiline)
                .Select(x => $"{table}.{x.Trim()}")
                .ToList();

            return cols;
        }

        /// <summary>Repeats a string as a sequence of values.</summary>
        /// <param name="str">The string to repeat.</param>
        /// <param name="count">The number of repetitions.</param>
        /// <returns>A sequence containing the specified number of copies of the string.</returns>
        public static IEnumerable<string> Repeat(this string str, int count)
        {
            return Enumerable.Repeat(str, count);
        }

        /// <summary>Replaces unescaped identifier delimiters, then removes escape prefixes from escaped delimiters.</summary>
        /// <param name="input">The SQL text to process.</param>
        /// <param name="escapeCharacter">The prefix that protects a delimiter.</param>
        /// <param name="identifier">The original identifier delimiter.</param>
        /// <param name="newIdentifier">The replacement delimiter.</param>
        /// <returns>The SQL text after both replacements.</returns>
        public static string ReplaceIdentifierUnlessEscaped(this string input, string escapeCharacter, string identifier, string newIdentifier)
        {
            //Replace standard, non-escaped identifiers first
            var nonEscapedRegex = new Regex($@"(?<!{Regex.Escape(escapeCharacter)}){Regex.Escape(identifier)}");
            var nonEscapedReplace = nonEscapedRegex.Replace(input, newIdentifier);

            //Then replace escaped identifiers, by just removing the escape character
            var escapedRegex = new Regex($@"{Regex.Escape(escapeCharacter)}{Regex.Escape(identifier)}");
            return escapedRegex.Replace(nonEscapedReplace, identifier);
        }
    }
}
