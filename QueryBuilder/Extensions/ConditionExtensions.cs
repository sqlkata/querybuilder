using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace SqlKata
{
    /// <summary>Builds conditions on joins and condition groups. Each method returns the original target.</summary>
    public static class ConditionExtensions
    {
        /// <summary>Sets OR as the connector for the next condition.</summary>
        public static T Or<T>(this T target) where T : IConditional
        {
            target.SetOr(true);
            return target;
        }

        /// <summary>Sets the negation flag for the next condition, or clears it when <paramref name="flag"/> is false.</summary>
        public static T Not<T>(this T target, bool flag = true) where T : IConditional
        {
            target.SetNot(flag);
            return target;
        }

        /// <summary>Sets AND as the connector for the next condition.</summary>
        public static T And<T>(this T target) where T : IConditional
        {
            target.SetOr(false);
            return target;
        }

        /// <summary>Adds a comparison between a column and a value using <paramref name="op"/>.</summary>
        /// <remarks>For null values, <c>=</c> produces IS NULL and all other operators produce IS NOT NULL. For Boolean values, operators other than <c>=</c> produce inequality.</remarks>
        public static T Where<T>(this T target, string column, string op, object value) where T : IConditional
        {
            if (value == null)
            {
                return target.Not(op != "=").WhereNull(column);
            }

            if (value is bool boolValue)
            {
                if (op != "=")
                {
                    target.Not();
                }

                return boolValue ? target.WhereTrue(column) : target.WhereFalse(column);
            }

            target.AddComponent("where", new BasicCondition
            {
                Column = column,
                Operator = op,
                Value = value,
                IsOr = target.GetOr(),
                IsNot = target.GetNot(),
            });

            return target;
        }

        /// <summary>Adds a negated comparison between a column and a value using <paramref name="op"/>.</summary>
        /// <remarks>For null values, <c>=</c> produces IS NULL and all other operators produce IS NOT NULL. Boolean values always use inequality.</remarks>
        public static T WhereNot<T>(this T target, string column, string op, object value) where T : IConditional
        {
            return target.Not().Where(column, op, value);
        }

        /// <summary>Adds a comparison between a column and a value using <paramref name="op"/>, joined with OR.</summary>
        /// <remarks>For null values, <c>=</c> produces IS NULL and all other operators produce IS NOT NULL. For Boolean values, operators other than <c>=</c> produce inequality.</remarks>
        public static T OrWhere<T>(this T target, string column, string op, object value) where T : IConditional
        {
            return target.Or().Where(column, op, value);
        }

        /// <summary>Adds a negated comparison between a column and a value using <paramref name="op"/>, joined with OR.</summary>
        /// <remarks>For null values, <c>=</c> produces IS NULL and all other operators produce IS NOT NULL. Boolean values always use inequality.</remarks>
        public static T OrWhereNot<T>(this T target, string column, string op, object value) where T : IConditional
        {
            return target.Or().Not().Where(column, op, value);
        }

        /// <summary>Adds an equality test between a column and a value.</summary>
        /// <remarks>A null value produces IS NULL.</remarks>
        public static T Where<T>(this T target, string column, object value) where T : IConditional
        {
            return target.Where(column, "=", value);
        }

        /// <summary>Adds a negated equality test between a column and a value.</summary>
        /// <remarks>A null value produces IS NULL, even for this negated overload.</remarks>
        public static T WhereNot<T>(this T target, string column, object value) where T : IConditional
        {
            return target.WhereNot(column, "=", value);
        }

        /// <summary>Adds an equality test between a column and a value, joined with OR.</summary>
        /// <remarks>A null value produces IS NULL.</remarks>
        public static T OrWhere<T>(this T target, string column, object value) where T : IConditional
        {
            return target.OrWhere(column, "=", value);
        }

        /// <summary>Adds a negated equality test between a column and a value, joined with OR.</summary>
        /// <remarks>A null value produces IS NULL, even for this negated overload.</remarks>
        public static T OrWhereNot<T>(this T target, string column, object value) where T : IConditional
        {
            return target.OrWhereNot(column, "=", value);
        }

        /// <summary>Adds a condition for each property, using the property name as the column name.</summary>
        /// <remarks>Each comparison uses equality, with IS NULL for null values.</remarks>
        public static T Where<T>(this T target, object constraints) where T : IConditional
        {
            var dictionary = new Dictionary<string, object>();

            foreach (var item in constraints.GetType().GetRuntimeProperties())
            {
                dictionary.Add(item.Name, item.GetValue(constraints));
            }

            return target.Where(dictionary);
        }

        /// <summary>Adds a condition for each column and value pair.</summary>
        /// <remarks>Each comparison uses equality, with IS NULL for null values.</remarks>
        public static T Where<T>(this T target, IEnumerable<KeyValuePair<string, object>> values) where T : IConditional
        {
            var orFlag = target.GetOr();
            var notFlag = target.GetNot();

            foreach (var tuple in values)
            {
                if (orFlag)
                {
                    target.Or();
                }
                else
                {
                    target.And();
                }

                target.Not(notFlag).Where(tuple.Key, tuple.Value);
            }

            return target;
        }

        /// <summary>Adds a condition using raw SQL and positional bindings.</summary>
        /// <remarks>Use trusted SQL and supply values in placeholder order through <paramref name="bindings"/>.</remarks>
        public static T WhereRaw<T>(this T target, string sql, params object[] bindings) where T : IConditional
        {
            target.AddComponent("where", new RawCondition
            {
                Expression = sql,
                Bindings = bindings,
                IsOr = target.GetOr(),
                IsNot = target.GetNot(),
            });

            return target;
        }

        /// <summary>Adds a condition using raw SQL and positional bindings, joined with OR.</summary>
        /// <remarks>Use trusted SQL and supply values in placeholder order through <paramref name="bindings"/>.</remarks>
        public static T OrWhereRaw<T>(this T target, string sql, params object[] bindings) where T : IConditional
        {
            return target.Or().WhereRaw(sql, bindings);
        }

        /// <summary>Adds a nested group of conditions from the child returned by the callback.</summary>
        /// <remarks>An empty group is skipped without consuming pending OR or NOT flags.</remarks>
        public static T Where<T>(this T target, Func<T, T> callback) where T : IConditional
        {
            var child = (T)target.NewChild();
            var query = callback.Invoke(child);

            // omit empty queries
            if (!query.HasComponent("where"))
            {
                return target;
            }

            target.AddComponent("where", new NestedCondition
            {
                Conditions = query,
                IsNot = target.GetNot(),
                IsOr = target.GetOr(),
            });

            return target;
        }

        /// <summary>Adds a negated nested group of conditions from the child returned by the callback.</summary>
        /// <remarks>An empty group is skipped without consuming pending OR or NOT flags.</remarks>
        public static T WhereNot<T>(this T target, Func<T, T> callback) where T : IConditional
        {
            return target.Not().Where(callback);
        }

        /// <summary>Adds a nested group of conditions from the child returned by the callback, joined with OR.</summary>
        /// <remarks>An empty group is skipped without consuming pending OR or NOT flags.</remarks>
        public static T OrWhere<T>(this T target, Func<T, T> callback) where T : IConditional
        {
            return target.Or().Where(callback);
        }

        /// <summary>Adds a negated nested group of conditions from the child returned by the callback, joined with OR.</summary>
        /// <remarks>An empty group is skipped without consuming pending OR or NOT flags.</remarks>
        public static T OrWhereNot<T>(this T target, Func<T, T> callback) where T : IConditional
        {
            return target.Not().Or().Where(callback);
        }

        /// <summary>Adds a comparison between two columns using <paramref name="op"/>.</summary>
        public static T WhereColumns<T>(this T target, string first, string op, string second) where T : IConditional
        {
            target.AddComponent("where", new TwoColumnsCondition
            {
                First = first,
                Second = second,
                Operator = op,
                IsOr = target.GetOr(),
                IsNot = target.GetNot(),
            });

            return target;
        }

        /// <summary>Adds a comparison between two columns using <paramref name="op"/>, joined with OR.</summary>
        public static T OrWhereColumns<T>(this T target, string first, string op, string second) where T : IConditional
        {
            return target.Or().WhereColumns(first, op, second);
        }

        /// <summary>Adds a condition that tests the column with IS NULL.</summary>
        public static T WhereNull<T>(this T target, string column) where T : IConditional
        {
            target.AddComponent("where", new NullCondition
            {
                Column = column,
                IsOr = target.GetOr(),
                IsNot = target.GetNot(),
            });

            return target;
        }

        /// <summary>Adds a condition that tests the column with IS NOT NULL.</summary>
        public static T WhereNotNull<T>(this T target, string column) where T : IConditional
        {
            return target.Not().WhereNull(column);
        }

        /// <summary>Adds a condition that tests the column with IS NULL, joined with OR.</summary>
        public static T OrWhereNull<T>(this T target, string column) where T : IConditional
        {
            return target.Or().WhereNull(column);
        }

        /// <summary>Adds a condition that tests the column with IS NOT NULL, joined with OR.</summary>
        public static T OrWhereNotNull<T>(this T target, string column) where T : IConditional
        {
            return target.Or().Not().WhereNull(column);
        }

        /// <summary>Adds a condition that tests whether the column equals true.</summary>
        public static T WhereTrue<T>(this T target, string column) where T : IConditional
        {
            target.AddComponent("where", new BooleanCondition
            {
                Column = column,
                Value = true,
                IsOr = target.GetOr(),
                IsNot = target.GetNot(),
            });

            return target;
        }

        /// <summary>Adds a condition that tests whether the column equals true, joined with OR.</summary>
        public static T OrWhereTrue<T>(this T target, string column) where T : IConditional
        {
            return target.Or().WhereTrue(column);
        }

        /// <summary>Adds a condition that tests whether the column equals false.</summary>
        public static T WhereFalse<T>(this T target, string column) where T : IConditional
        {
            target.AddComponent("where", new BooleanCondition
            {
                Column = column,
                Value = false,
                IsOr = target.GetOr(),
                IsNot = target.GetNot(),
            });

            return target;
        }

        /// <summary>Adds a condition that tests whether the column equals false, joined with OR.</summary>
        public static T OrWhereFalse<T>(this T target, string column) where T : IConditional
        {
            return target.Or().WhereFalse(column);
        }

        /// <summary>Adds a condition using LIKE with the supplied pattern.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public static T WhereLike<T>(this T target, string column, object value, string escapeCharacter = null) where T : IConditional
        {
            target.AddComponent("where", new BasicStringCondition
            {
                Operator = "like",
                Column = column,
                Value = value,
                EscapeCharacter = escapeCharacter,
                IsOr = target.GetOr(),
                IsNot = target.GetNot(),
            });

            return target;
        }

        /// <summary>Adds a negated condition using LIKE with the supplied pattern.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public static T WhereNotLike<T>(this T target, string column, object value, string escapeCharacter = null) where T : IConditional
        {
            return target.Not().WhereLike(column, value, escapeCharacter);
        }

        /// <summary>Adds a condition using LIKE with the supplied pattern, joined with OR.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public static T OrWhereLike<T>(this T target, string column, object value, string escapeCharacter = null) where T : IConditional
        {
            return target.Or().WhereLike(column, value, escapeCharacter);
        }

        /// <summary>Adds a negated condition using LIKE with the supplied pattern, joined with OR.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public static T OrWhereNotLike<T>(this T target, string column, object value, string escapeCharacter = null) where T : IConditional
        {
            return target.Or().Not().WhereLike(column, value, escapeCharacter);
        }

        /// <summary>Adds a condition using LIKE with a trailing % wildcard.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public static T WhereStarts<T>(this T target, string column, object value, string escapeCharacter = null) where T : IConditional
        {
            target.AddComponent("where", new BasicStringCondition
            {
                Operator = "starts",
                Column = column,
                Value = value,
                EscapeCharacter = escapeCharacter,
                IsOr = target.GetOr(),
                IsNot = target.GetNot(),
            });

            return target;
        }

        /// <summary>Adds a negated condition using LIKE with a trailing % wildcard.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public static T WhereNotStarts<T>(this T target, string column, object value, string escapeCharacter = null) where T : IConditional
        {
            return target.Not().WhereStarts(column, value, escapeCharacter);
        }

        /// <summary>Adds a condition using LIKE with a trailing % wildcard, joined with OR.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public static T OrWhereStarts<T>(this T target, string column, object value, string escapeCharacter = null) where T : IConditional
        {
            return target.Or().WhereStarts(column, value, escapeCharacter);
        }

        /// <summary>Adds a negated condition using LIKE with a trailing % wildcard, joined with OR.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public static T OrWhereNotStarts<T>(this T target, string column, object value, string escapeCharacter = null) where T : IConditional
        {
            return target.Or().Not().WhereStarts(column, value, escapeCharacter);
        }

        /// <summary>Adds a condition using LIKE with a leading % wildcard.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public static T WhereEnds<T>(this T target, string column, object value, string escapeCharacter = null) where T : IConditional
        {
            target.AddComponent("where", new BasicStringCondition
            {
                Operator = "ends",
                Column = column,
                Value = value,
                EscapeCharacter = escapeCharacter,
                IsOr = target.GetOr(),
                IsNot = target.GetNot(),
            });

            return target;
        }

        /// <summary>Adds a negated condition using LIKE with a leading % wildcard.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public static T WhereNotEnds<T>(this T target, string column, object value, string escapeCharacter = null) where T : IConditional
        {
            return target.Not().WhereEnds(column, value, escapeCharacter);
        }

        /// <summary>Adds a condition using LIKE with a leading % wildcard, joined with OR.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public static T OrWhereEnds<T>(this T target, string column, object value, string escapeCharacter = null) where T : IConditional
        {
            return target.Or().WhereEnds(column, value, escapeCharacter);
        }

        /// <summary>Adds a negated condition using LIKE with a leading % wildcard, joined with OR.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public static T OrWhereNotEnds<T>(this T target, string column, object value, string escapeCharacter = null) where T : IConditional
        {
            return target.Or().Not().WhereEnds(column, value, escapeCharacter);
        }

        /// <summary>Adds a condition using LIKE with % wildcards on both sides of the value.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public static T WhereContains<T>(this T target, string column, object value, string escapeCharacter = null) where T : IConditional
        {
            target.AddComponent("where", new BasicStringCondition
            {
                Operator = "contains",
                Column = column,
                Value = value,
                EscapeCharacter = escapeCharacter,
                IsOr = target.GetOr(),
                IsNot = target.GetNot(),
            });

            return target;
        }

        /// <summary>Adds a negated condition using LIKE with % wildcards on both sides of the value.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public static T WhereNotContains<T>(this T target, string column, object value, string escapeCharacter = null) where T : IConditional
        {
            return target.Not().WhereContains(column, value, escapeCharacter);
        }

        /// <summary>Adds a condition using LIKE with % wildcards on both sides of the value, joined with OR.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public static T OrWhereContains<T>(this T target, string column, object value, string escapeCharacter = null) where T : IConditional
        {
            return target.Or().WhereContains(column, value, escapeCharacter);
        }

        /// <summary>Adds a negated condition using LIKE with % wildcards on both sides of the value, joined with OR.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public static T OrWhereNotContains<T>(this T target, string column, object value, string escapeCharacter = null) where T : IConditional
        {
            return target.Or().Not().WhereContains(column, value, escapeCharacter);
        }

        /// <summary>Adds a condition using BETWEEN with inclusive bounds.</summary>
        public static T WhereBetween<T, TVal>(this T target, string column, TVal lower, TVal higher) where T : IConditional
        {
            target.AddComponent("where", new BetweenCondition
            {
                Column = column,
                IsOr = target.GetOr(),
                IsNot = target.GetNot(),
                Lower = lower,
                Higher = higher
            });

            return target;
        }

        /// <summary>Adds a condition using BETWEEN with inclusive bounds, joined with OR.</summary>
        public static T OrWhereBetween<T, TVal>(this T target, string column, TVal lower, TVal higher) where T : IConditional
        {
            return target.Or().WhereBetween(column, lower, higher);
        }

        /// <summary>Adds a condition using NOT BETWEEN with inclusive bounds.</summary>
        public static T WhereNotBetween<T, TVal>(this T target, string column, TVal lower, TVal higher) where T : IConditional
        {
            return target.Not().WhereBetween(column, lower, higher);
        }

        /// <summary>Adds a condition using NOT BETWEEN with inclusive bounds, joined with OR.</summary>
        public static T OrWhereNotBetween<T, TVal>(this T target, string column, TVal lower, TVal higher) where T : IConditional
        {
            return target.Or().Not().WhereBetween(column, lower, higher);
        }

        /// <summary>Adds a condition using IN with the distinct input values.</summary>
        /// <remarks>A string counts as one value. An empty sequence makes this condition false.</remarks>
        public static T WhereIn<T, TVal>(this T target, string column, IEnumerable<TVal> values) where T : IConditional
        {
            if (values is string val)
            {
                target.AddComponent("where", new InCondition
                {
                    Column = column,
                    IsOr = target.GetOr(),
                    IsNot = target.GetNot(),
                    Values = new List<object> { val }
                });

                return target;
            }

            target.AddComponent("where", new InCondition
            {
                Column = column,
                IsOr = target.GetOr(),
                IsNot = target.GetNot(),
                Values = values.Distinct().Cast<object>().ToList()
            });

            return target;
        }

        /// <summary>Adds a condition using IN with the distinct input values, joined with OR.</summary>
        /// <remarks>A string counts as one value. An empty sequence makes this condition false.</remarks>
        public static T OrWhereIn<T, TVal>(this T target, string column, IEnumerable<TVal> values) where T : IConditional
        {
            return target.Or().WhereIn(column, values);
        }

        /// <summary>Adds a condition using NOT IN with the distinct input values.</summary>
        /// <remarks>A string counts as one value. An empty sequence makes this condition true.</remarks>
        public static T WhereNotIn<T, TVal>(this T target, string column, IEnumerable<TVal> values) where T : IConditional
        {
            return target.Not().WhereIn(column, values);
        }

        /// <summary>Adds a condition using NOT IN with the distinct input values, joined with OR.</summary>
        /// <remarks>A string counts as one value. An empty sequence makes this condition true.</remarks>
        public static T OrWhereNotIn<T, TVal>(this T target, string column, IEnumerable<TVal> values) where T : IConditional
        {
            return target.Or().Not().WhereIn(column, values);
        }

        /// <summary>Adds a condition using IN with the supplied subquery.</summary>
        public static T WhereIn<T>(this T target, string column, Query query) where T : IConditional
        {
            target.AddComponent("where", new InQueryCondition
            {
                Column = column,
                IsOr = target.GetOr(),
                IsNot = target.GetNot(),
                Query = query,
            });

            return target;
        }

        /// <summary>Adds a condition using IN with the subquery returned by the callback.</summary>
        public static T WhereIn<T>(this T target, string column, Func<Query, Query> callback) where T : IConditional
        {
            return target.WhereIn(column, callback.Invoke(new Query()));
        }

        /// <summary>Adds a condition using IN with the supplied subquery, joined with OR.</summary>
        public static T OrWhereIn<T>(this T target, string column, Query query) where T : IConditional
        {
            return target.Or().WhereIn(column, query);
        }

        /// <summary>Adds a condition using IN with the subquery returned by the callback, joined with OR.</summary>
        public static T OrWhereIn<T>(this T target, string column, Func<Query, Query> callback) where T : IConditional
        {
            return target.Or().WhereIn(column, callback);
        }

        /// <summary>Adds a condition using NOT IN with the supplied subquery.</summary>
        public static T WhereNotIn<T>(this T target, string column, Query query) where T : IConditional
        {
            return target.Not().WhereIn(column, query);
        }

        /// <summary>Adds a condition using NOT IN with the subquery returned by the callback.</summary>
        public static T WhereNotIn<T>(this T target, string column, Func<Query, Query> callback) where T : IConditional
        {
            return target.Not().WhereIn(column, callback);
        }

        /// <summary>Adds a condition using NOT IN with the supplied subquery, joined with OR.</summary>
        public static T OrWhereNotIn<T>(this T target, string column, Query query) where T : IConditional
        {
            return target.Or().Not().WhereIn(column, query);
        }

        /// <summary>Adds a condition using NOT IN with the subquery returned by the callback, joined with OR.</summary>
        public static T OrWhereNotIn<T>(this T target, string column, Func<Query, Query> callback) where T : IConditional
        {
            return target.Or().Not().WhereIn(column, callback);
        }

        /// <summary>Adds a comparison between a column and the supplied subquery.</summary>
        public static T Where<T>(this T target, string column, string op, Query query) where T : IConditional
        {
            target.AddComponent("where", new QueryCondition
            {
                Column = column,
                Operator = op,
                Query = query,
                IsNot = target.GetNot(),
                IsOr = target.GetOr(),
            });

            return target;
        }

        /// <summary>Adds a comparison between a column and the subquery returned by the callback.</summary>
        public static T Where<T>(this T target, string column, string op, Func<Query, Query> callback) where T : IConditional
        {
            return target.Where(column, op, callback.Invoke(new Query()));
        }

        /// <summary>Adds an equality test between a scalar subquery and a value.</summary>
        public static T WhereSub<T>(this T target, Query query, object value) where T : IConditional
        {
            return target.WhereSub(query, "=", value);
        }

        /// <summary>Adds a comparison between a scalar subquery and a value.</summary>
        public static T WhereSub<T>(this T target, Query query, string op, object value) where T : IConditional
        {
            target.AddComponent("where", new SubQueryCondition
            {
                Value = value,
                Operator = op,
                Query = query,
                IsNot = target.GetNot(),
                IsOr = target.GetOr(),
            });

            return target;
        }

        /// <summary>Adds an equality test between a scalar subquery and a value, joined with OR.</summary>
        public static T OrWhereSub<T>(this T target, Query query, object value) where T : IConditional
        {
            return target.Or().WhereSub(query, value);
        }

        /// <summary>Adds a comparison between a scalar subquery and a value, joined with OR.</summary>
        public static T OrWhereSub<T>(this T target, Query query, string op, object value) where T : IConditional
        {
            return target.Or().WhereSub(query, op, value);
        }

        /// <summary>Adds a comparison between a column and the supplied subquery, joined with OR.</summary>
        public static T OrWhere<T>(this T target, string column, string op, Query query) where T : IConditional
        {
            return target.Or().Where(column, op, query);
        }

        /// <summary>Adds a comparison between a column and the subquery returned by the callback, joined with OR.</summary>
        public static T OrWhere<T>(this T target, string column, string op, Func<Query, Query> callback) where T : IConditional
        {
            return target.Or().Where(column, op, callback);
        }

        /// <summary>Adds a condition using EXISTS for the supplied subquery.</summary>
        /// <exception cref="ArgumentException">The subquery has no FROM clause.</exception>
        public static T WhereExists<T>(this T target, Query query) where T : IConditional
        {
            if (!query.FromClauses.Any())
            {
                throw new ArgumentException($"'{nameof(FromClause)}' cannot be empty if used inside a '{nameof(WhereExists)}' condition");
            }

            target.AddComponent("where", new ExistsCondition
            {
                Query = query,
                IsNot = target.GetNot(),
                IsOr = target.GetOr(),
            });

            return target;
        }

        /// <summary>Adds a condition using EXISTS for the subquery returned by the callback.</summary>
        /// <exception cref="ArgumentException">The subquery has no FROM clause.</exception>
        public static T WhereExists<T>(this T target, Func<Query, Query> callback) where T : IConditional
        {
            return target.WhereExists(callback.Invoke(new Query()));
        }

        /// <summary>Adds a condition using NOT EXISTS for the supplied subquery.</summary>
        /// <exception cref="ArgumentException">The subquery has no FROM clause.</exception>
        public static T WhereNotExists<T>(this T target, Query query) where T : IConditional
        {
            return target.Not().WhereExists(query);
        }

        /// <summary>Adds a condition using NOT EXISTS for the subquery returned by the callback.</summary>
        /// <exception cref="ArgumentException">The subquery has no FROM clause.</exception>
        public static T WhereNotExists<T>(this T target, Func<Query, Query> callback) where T : IConditional
        {
            return target.Not().WhereExists(callback);
        }

        /// <summary>Adds a condition using EXISTS for the supplied subquery, joined with OR.</summary>
        /// <exception cref="ArgumentException">The subquery has no FROM clause.</exception>
        public static T OrWhereExists<T>(this T target, Query query) where T : IConditional
        {
            return target.Or().WhereExists(query);
        }

        /// <summary>Adds a condition using EXISTS for the subquery returned by the callback, joined with OR.</summary>
        /// <exception cref="ArgumentException">The subquery has no FROM clause.</exception>
        public static T OrWhereExists<T>(this T target, Func<Query, Query> callback) where T : IConditional
        {
            return target.Or().WhereExists(callback);
        }

        /// <summary>Adds a condition using NOT EXISTS for the supplied subquery, joined with OR.</summary>
        /// <exception cref="ArgumentException">The subquery has no FROM clause.</exception>
        public static T OrWhereNotExists<T>(this T target, Query query) where T : IConditional
        {
            return target.Or().Not().WhereExists(query);
        }

        /// <summary>Adds a condition using NOT EXISTS for the subquery returned by the callback, joined with OR.</summary>
        /// <exception cref="ArgumentException">The subquery has no FROM clause.</exception>
        public static T OrWhereNotExists<T>(this T target, Func<Query, Query> callback) where T : IConditional
        {
            return target.Or().Not().WhereExists(callback);
        }

        #region date
        /// <summary>Adds a comparison between the specified date part and a value.</summary>
        public static T WhereDatePart<T>(this T target, string part, string column, string op, object value) where T : IConditional
        {
            target.AddComponent("where", new BasicDateCondition
            {
                Operator = op,
                Column = column,
                Value = value,
                Part = part?.ToLowerInvariant(),
                IsOr = target.GetOr(),
                IsNot = target.GetNot(),
            });

            return target;
        }

        /// <summary>Adds a negated comparison between the specified date part and a value.</summary>
        public static T WhereNotDatePart<T>(this T target, string part, string column, string op, object value) where T : IConditional
        {
            return target.Not().WhereDatePart(part, column, op, value);
        }

        /// <summary>Adds a comparison between the specified date part and a value, joined with OR.</summary>
        public static T OrWhereDatePart<T>(this T target, string part, string column, string op, object value) where T : IConditional
        {
            return target.Or().WhereDatePart(part, column, op, value);
        }

        /// <summary>Adds a negated comparison between the specified date part and a value, joined with OR.</summary>
        public static T OrWhereNotDatePart<T>(this T target, string part, string column, string op, object value) where T : IConditional
        {
            return target.Or().Not().WhereDatePart(part, column, op, value);
        }

        /// <summary>Adds a comparison between the date portion of the column and a value.</summary>
        public static T WhereDate<T>(this T target, string column, string op, object value) where T : IConditional
        {
            return target.WhereDatePart("date", column, op, value);
        }

        /// <summary>Adds a negated comparison between the date portion of the column and a value.</summary>
        public static T WhereNotDate<T>(this T target, string column, string op, object value) where T : IConditional
        {
            return target.Not().WhereDate(column, op, value);
        }

        /// <summary>Adds a comparison between the date portion of the column and a value, joined with OR.</summary>
        public static T OrWhereDate<T>(this T target, string column, string op, object value) where T : IConditional
        {
            return target.Or().WhereDate(column, op, value);
        }

        /// <summary>Adds a negated comparison between the date portion of the column and a value, joined with OR.</summary>
        public static T OrWhereNotDate<T>(this T target, string column, string op, object value) where T : IConditional
        {
            return target.Or().Not().WhereDate(column, op, value);
        }

        /// <summary>Adds a comparison between the time portion of the column and a value.</summary>
        public static T WhereTime<T>(this T target, string column, string op, object value) where T : IConditional
        {
            return target.WhereDatePart("time", column, op, value);
        }

        /// <summary>Adds a negated comparison between the time portion of the column and a value.</summary>
        public static T WhereNotTime<T>(this T target, string column, string op, object value) where T : IConditional
        {
            return target.Not().WhereTime(column, op, value);
        }

        /// <summary>Adds a comparison between the time portion of the column and a value, joined with OR.</summary>
        public static T OrWhereTime<T>(this T target, string column, string op, object value) where T : IConditional
        {
            return target.Or().WhereTime(column, op, value);
        }

        /// <summary>Adds a negated comparison between the time portion of the column and a value, joined with OR.</summary>
        public static T OrWhereNotTime<T>(this T target, string column, string op, object value) where T : IConditional
        {
            return target.Or().Not().WhereTime(column, op, value);
        }

        /// <summary>Adds an equality test between the specified date part and a value.</summary>
        public static T WhereDatePart<T>(this T target, string part, string column, object value) where T : IConditional
        {
            return target.WhereDatePart(part, column, "=", value);
        }

        /// <summary>Adds a negated equality test between the specified date part and a value.</summary>
        public static T WhereNotDatePart<T>(this T target, string part, string column, object value) where T : IConditional
        {
            return target.WhereNotDatePart(part, column, "=", value);
        }

        /// <summary>Adds an equality test between the specified date part and a value, joined with OR.</summary>
        public static T OrWhereDatePart<T>(this T target, string part, string column, object value) where T : IConditional
        {
            return target.OrWhereDatePart(part, column, "=", value);
        }

        /// <summary>Adds a negated equality test between the specified date part and a value, joined with OR.</summary>
        public static T OrWhereNotDatePart<T>(this T target, string part, string column, object value) where T : IConditional
        {
            return target.OrWhereNotDatePart(part, column, "=", value);
        }

        /// <summary>Adds an equality test between the date portion of the column and a value.</summary>
        public static T WhereDate<T>(this T target, string column, object value) where T : IConditional
        {
            return target.WhereDate(column, "=", value);
        }

        /// <summary>Adds a negated equality test between the date portion of the column and a value.</summary>
        public static T WhereNotDate<T>(this T target, string column, object value) where T : IConditional
        {
            return target.WhereNotDate(column, "=", value);
        }

        /// <summary>Adds an equality test between the date portion of the column and a value, joined with OR.</summary>
        public static T OrWhereDate<T>(this T target, string column, object value) where T : IConditional
        {
            return target.OrWhereDate(column, "=", value);
        }

        /// <summary>Adds a negated equality test between the date portion of the column and a value, joined with OR.</summary>
        public static T OrWhereNotDate<T>(this T target, string column, object value) where T : IConditional
        {
            return target.OrWhereNotDate(column, "=", value);
        }

        /// <summary>Adds an equality test between the time portion of the column and a value.</summary>
        public static T WhereTime<T>(this T target, string column, object value) where T : IConditional
        {
            return target.WhereTime(column, "=", value);
        }

        /// <summary>Adds a negated equality test between the time portion of the column and a value.</summary>
        public static T WhereNotTime<T>(this T target, string column, object value) where T : IConditional
        {
            return target.WhereNotTime(column, "=", value);
        }

        /// <summary>Adds an equality test between the time portion of the column and a value, joined with OR.</summary>
        public static T OrWhereTime<T>(this T target, string column, object value) where T : IConditional
        {
            return target.OrWhereTime(column, "=", value);
        }

        /// <summary>Adds a negated equality test between the time portion of the column and a value, joined with OR.</summary>
        public static T OrWhereNotTime<T>(this T target, string column, object value) where T : IConditional
        {
            return target.OrWhereNotTime(column, "=", value);
        }
        #endregion
    }
}
