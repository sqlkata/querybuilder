using System;
using System.Collections.Generic;

namespace SqlKata
{
    public partial class Query
    {
        /// <summary>Adds a WHERE comparison between a column and a value using <paramref name="op"/>.</summary>
        /// <remarks>For null values, <c>=</c> produces IS NULL and all other operators produce IS NOT NULL. For Boolean values, operators other than <c>=</c> produce inequality.</remarks>
        public Query Where(string column, string op, object value)
        {
            Wheres.Where(column, op, value);
            return this;
        }

        /// <summary>Adds a negated WHERE comparison between a column and a value using <paramref name="op"/>.</summary>
        /// <remarks>For null values, <c>=</c> produces IS NULL and all other operators produce IS NOT NULL. Boolean values always use inequality.</remarks>
        public Query WhereNot(string column, string op, object value)
        {
            Wheres.WhereNot(column, op, value);
            return this;
        }

        /// <summary>Adds a WHERE comparison between a column and a value using <paramref name="op"/>, joined with OR.</summary>
        /// <remarks>For null values, <c>=</c> produces IS NULL and all other operators produce IS NOT NULL. For Boolean values, operators other than <c>=</c> produce inequality.</remarks>
        public Query OrWhere(string column, string op, object value)
        {
            Wheres.OrWhere(column, op, value);
            return this;
        }

        /// <summary>Adds a negated WHERE comparison between a column and a value using <paramref name="op"/>, joined with OR.</summary>
        /// <remarks>For null values, <c>=</c> produces IS NULL and all other operators produce IS NOT NULL. Boolean values always use inequality.</remarks>
        public Query OrWhereNot(string column, string op, object value)
        {
            Wheres.OrWhereNot(column, op, value);
            return this;
        }

        /// <summary>Adds a WHERE equality test between a column and a value.</summary>
        /// <remarks>A null value produces IS NULL.</remarks>
        public Query Where(string column, object value) => Where(column, "=", value);
        /// <summary>Adds a negated WHERE equality test between a column and a value.</summary>
        /// <remarks>A null value produces IS NULL, even for this negated overload.</remarks>
        public Query WhereNot(string column, object value) => WhereNot(column, "=", value);
        /// <summary>Adds a WHERE equality test between a column and a value, joined with OR.</summary>
        /// <remarks>A null value produces IS NULL.</remarks>
        public Query OrWhere(string column, object value) => OrWhere(column, "=", value);
        /// <summary>Adds a negated WHERE equality test between a column and a value, joined with OR.</summary>
        /// <remarks>A null value produces IS NULL, even for this negated overload.</remarks>
        public Query OrWhereNot(string column, object value) => OrWhereNot(column, "=", value);

        /// <summary>Adds a WHERE condition for each property, using the property name as the column name.</summary>
        /// <remarks>Each comparison uses equality, with IS NULL for null values.</remarks>
        /// <example><code>new Query("Posts").Where(new { AuthorId = 42, Published = true });</code></example>
        public Query Where(object constraints)
        {
            Wheres.Where(constraints);
            return this;
        }

        /// <summary>Adds a WHERE condition for each column and value pair.</summary>
        /// <remarks>Each comparison uses equality, with IS NULL for null values.</remarks>
        public Query Where(IEnumerable<KeyValuePair<string, object>> values)
        {
            Wheres.Where(values);
            return this;
        }

        /// <summary>Adds a WHERE condition using raw SQL and positional bindings.</summary>
        /// <remarks>Use trusted SQL and supply values in placeholder order through <paramref name="bindings"/>.</remarks>
        public Query WhereRaw(string sql, params object[] bindings)
        {
            Wheres.WhereRaw(sql, bindings);
            return this;
        }

        /// <summary>Adds a WHERE condition using raw SQL and positional bindings, joined with OR.</summary>
        /// <remarks>Use trusted SQL and supply values in placeholder order through <paramref name="bindings"/>.</remarks>
        public Query OrWhereRaw(string sql, params object[] bindings)
        {
            Wheres.OrWhereRaw(sql, bindings);
            return this;
        }

        /// <summary>Adds a nested group of WHERE conditions from the query returned by the callback.</summary>
        /// <remarks>An empty group is skipped without consuming pending OR or NOT flags.</remarks>
        /// <example>
        /// <code>
        /// new Query("Posts")
        ///     .Where("Published", true)
        ///     .Where(q => q.Where("AuthorId", 42).OrWhere("EditorId", 42));
        /// </code>
        /// </example>
        public Query Where(Func<Query, Query> callback)
        {
            var query = callback.Invoke(NewQuery());

            if (query.Wheres.HasConditions(EngineScope))
            {
                Wheres.Clauses.Add(new NestedCondition
                {
                    Conditions = query.Wheres,
                    IsNot = Wheres.GetNot(),
                    IsOr = Wheres.GetOr(),
                    Engine = EngineScope,
                    Component = "where"
                });
            }

            return this;
        }

        /// <summary>Adds a nested group of WHERE conditions.</summary>
        /// <remarks>An empty group is skipped without consuming pending OR or NOT flags.</remarks>
        public Query Where(ConditionGroup group)
        {
            if (group.HasConditions(EngineScope))
            {
                Wheres.Clauses.Add(new NestedCondition
                {
                    Conditions = group,
                    IsNot = Wheres.GetNot(),
                    IsOr = Wheres.GetOr(),
                    Engine = EngineScope,
                    Component = "where"
                });
            }

            return this;
        }

        /// <summary>Adds a negated nested group of WHERE conditions from the query returned by the callback.</summary>
        /// <remarks>An empty group is skipped without consuming pending OR or NOT flags.</remarks>
        public Query WhereNot(Func<Query, Query> callback)
        {
            Wheres.Not();
            return Where(callback);
        }

        /// <summary>Adds a negated nested group of WHERE conditions.</summary>
        /// <remarks>An empty group is skipped without consuming pending OR or NOT flags.</remarks>
        public Query WhereNot(ConditionGroup group)
        {
            Wheres.Not();
            return Where(group);
        }

        /// <summary>Adds a nested group of WHERE conditions from the query returned by the callback, joined with OR.</summary>
        /// <remarks>An empty group is skipped without consuming pending OR or NOT flags.</remarks>
        public Query OrWhere(Func<Query, Query> callback)
        {
            Wheres.Or();
            return Where(callback);
        }

        /// <summary>Adds a nested group of WHERE conditions, joined with OR.</summary>
        /// <remarks>An empty group is skipped without consuming pending OR or NOT flags.</remarks>
        public Query OrWhere(ConditionGroup group)
        {
            Wheres.Or();
            return Where(group);
        }

        /// <summary>Adds a negated nested group of WHERE conditions from the query returned by the callback, joined with OR.</summary>
        /// <remarks>An empty group is skipped without consuming pending OR or NOT flags.</remarks>
        public Query OrWhereNot(Func<Query, Query> callback)
        {
            Wheres.Or().Not();
            return Where(callback);
        }

        /// <summary>Adds a negated nested group of WHERE conditions, joined with OR.</summary>
        /// <remarks>An empty group is skipped without consuming pending OR or NOT flags.</remarks>
        public Query OrWhereNot(ConditionGroup group)
        {
            Wheres.Or().Not();
            return Where(group);
        }

        /// <summary>Adds a WHERE comparison between two columns using <paramref name="op"/>.</summary>
        public Query WhereColumns(string first, string op, string second)
        {
            Wheres.WhereColumns(first, op, second);
            return this;
        }

        /// <summary>Adds a WHERE comparison between two columns using <paramref name="op"/>, joined with OR.</summary>
        public Query OrWhereColumns(string first, string op, string second)
        {
            Wheres.OrWhereColumns(first, op, second);
            return this;
        }

        /// <summary>Adds a WHERE condition that tests the column with IS NULL.</summary>
        public Query WhereNull(string column)
        {
            Wheres.WhereNull(column);
            return this;
        }

        /// <summary>Adds a WHERE condition that tests the column with IS NOT NULL.</summary>
        public Query WhereNotNull(string column)
        {
            Wheres.WhereNotNull(column);
            return this;
        }

        /// <summary>Adds a WHERE condition that tests the column with IS NULL, joined with OR.</summary>
        public Query OrWhereNull(string column)
        {
            Wheres.OrWhereNull(column);
            return this;
        }

        /// <summary>Adds a WHERE condition that tests the column with IS NOT NULL, joined with OR.</summary>
        public Query OrWhereNotNull(string column)
        {
            Wheres.OrWhereNotNull(column);
            return this;
        }

        /// <summary>Adds a WHERE condition that tests whether the column equals true.</summary>
        public Query WhereTrue(string column)
        {
            Wheres.WhereTrue(column);
            return this;
        }

        /// <summary>Adds a WHERE condition that tests whether the column equals false.</summary>
        public Query WhereFalse(string column)
        {
            Wheres.WhereFalse(column);
            return this;
        }

        /// <summary>Adds a WHERE condition that tests whether the column equals true, joined with OR.</summary>
        public Query OrWhereTrue(string column)
        {
            Wheres.OrWhereTrue(column);
            return this;
        }

        /// <summary>Adds a WHERE condition that tests whether the column equals false, joined with OR.</summary>
        public Query OrWhereFalse(string column)
        {
            Wheres.OrWhereFalse(column);
            return this;
        }

        /// <summary>Adds a WHERE condition using LIKE with the supplied pattern.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public Query WhereLike(string column, object value, string escapeCharacter = null)
        {
            Wheres.WhereLike(column, value, escapeCharacter);
            return this;
        }

        /// <summary>Adds a negated WHERE condition using LIKE with the supplied pattern.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public Query WhereNotLike(string column, object value, string escapeCharacter = null)
        {
            Wheres.WhereNotLike(column, value, escapeCharacter);
            return this;
        }

        /// <summary>Adds a WHERE condition using LIKE with the supplied pattern, joined with OR.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public Query OrWhereLike(string column, object value, string escapeCharacter = null)
        {
            Wheres.OrWhereLike(column, value, escapeCharacter);
            return this;
        }

        /// <summary>Adds a negated WHERE condition using LIKE with the supplied pattern, joined with OR.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public Query OrWhereNotLike(string column, object value, string escapeCharacter = null)
        {
            Wheres.OrWhereNotLike(column, value, escapeCharacter);
            return this;
        }

        /// <summary>Adds a WHERE condition using LIKE with a trailing % wildcard.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public Query WhereStarts(string column, object value, string escapeCharacter = null)
        {
            Wheres.WhereStarts(column, value, escapeCharacter);
            return this;
        }

        /// <summary>Adds a negated WHERE condition using LIKE with a trailing % wildcard.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public Query WhereNotStarts(string column, object value, string escapeCharacter = null)
        {
            Wheres.WhereNotStarts(column, value, escapeCharacter);
            return this;
        }

        /// <summary>Adds a WHERE condition using LIKE with a trailing % wildcard, joined with OR.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public Query OrWhereStarts(string column, object value, string escapeCharacter = null)
        {
            Wheres.OrWhereStarts(column, value, escapeCharacter);
            return this;
        }

        /// <summary>Adds a negated WHERE condition using LIKE with a trailing % wildcard, joined with OR.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public Query OrWhereNotStarts(string column, object value, string escapeCharacter = null)
        {
            Wheres.OrWhereNotStarts(column, value, escapeCharacter);
            return this;
        }

        /// <summary>Adds a WHERE condition using LIKE with a leading % wildcard.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public Query WhereEnds(string column, object value, string escapeCharacter = null)
        {
            Wheres.WhereEnds(column, value, escapeCharacter);
            return this;
        }

        /// <summary>Adds a negated WHERE condition using LIKE with a leading % wildcard.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public Query WhereNotEnds(string column, object value, string escapeCharacter = null)
        {
            Wheres.WhereNotEnds(column, value, escapeCharacter);
            return this;
        }

        /// <summary>Adds a WHERE condition using LIKE with a leading % wildcard, joined with OR.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public Query OrWhereEnds(string column, object value, string escapeCharacter = null)
        {
            Wheres.OrWhereEnds(column, value, escapeCharacter);
            return this;
        }

        /// <summary>Adds a negated WHERE condition using LIKE with a leading % wildcard, joined with OR.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public Query OrWhereNotEnds(string column, object value, string escapeCharacter = null)
        {
            Wheres.OrWhereNotEnds(column, value, escapeCharacter);
            return this;
        }

        /// <summary>Adds a WHERE condition using LIKE with % wildcards on both sides of the value.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public Query WhereContains(string column, object value, string escapeCharacter = null)
        {
            Wheres.WhereContains(column, value, escapeCharacter);
            return this;
        }

        /// <summary>Adds a negated WHERE condition using LIKE with % wildcards on both sides of the value.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public Query WhereNotContains(string column, object value, string escapeCharacter = null)
        {
            Wheres.WhereNotContains(column, value, escapeCharacter);
            return this;
        }

        /// <summary>Adds a WHERE condition using LIKE with % wildcards on both sides of the value, joined with OR.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public Query OrWhereContains(string column, object value, string escapeCharacter = null)
        {
            Wheres.OrWhereContains(column, value, escapeCharacter);
            return this;
        }

        /// <summary>Adds a negated WHERE condition using LIKE with % wildcards on both sides of the value, joined with OR.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public Query OrWhereNotContains(string column, object value, string escapeCharacter = null)
        {
            Wheres.OrWhereNotContains(column, value, escapeCharacter);
            return this;
        }

        /// <summary>Adds a WHERE condition using BETWEEN with inclusive bounds.</summary>
        public Query WhereBetween<T>(string column, T lower, T higher)
        {
            Wheres.WhereBetween(column, lower, higher);
            return this;
        }

        /// <summary>Adds a WHERE condition using NOT BETWEEN with inclusive bounds.</summary>
        public Query WhereNotBetween<T>(string column, T lower, T higher)
        {
            Wheres.WhereNotBetween(column, lower, higher);
            return this;
        }

        /// <summary>Adds a WHERE condition using BETWEEN with inclusive bounds, joined with OR.</summary>
        public Query OrWhereBetween<T>(string column, T lower, T higher)
        {
            Wheres.OrWhereBetween(column, lower, higher);
            return this;
        }

        /// <summary>Adds a WHERE condition using NOT BETWEEN with inclusive bounds, joined with OR.</summary>
        public Query OrWhereNotBetween<T>(string column, T lower, T higher)
        {
            Wheres.OrWhereNotBetween(column, lower, higher);
            return this;
        }

        /// <summary>Adds a WHERE condition using IN with the distinct input values.</summary>
        /// <remarks>A string counts as one value. An empty sequence makes this condition false.</remarks>
        public Query WhereIn<T>(string column, IEnumerable<T> values)
        {
            Wheres.WhereIn(column, values);
            return this;
        }

        /// <summary>Adds a WHERE condition using NOT IN with the distinct input values.</summary>
        /// <remarks>A string counts as one value. An empty sequence makes this condition true.</remarks>
        public Query WhereNotIn<T>(string column, IEnumerable<T> values)
        {
            Wheres.WhereNotIn(column, values);
            return this;
        }

        /// <summary>Adds a WHERE condition using IN with the distinct input values, joined with OR.</summary>
        /// <remarks>A string counts as one value. An empty sequence makes this condition false.</remarks>
        public Query OrWhereIn<T>(string column, IEnumerable<T> values)
        {
            Wheres.OrWhereIn(column, values);
            return this;
        }

        /// <summary>Adds a WHERE condition using NOT IN with the distinct input values, joined with OR.</summary>
        /// <remarks>A string counts as one value. An empty sequence makes this condition true.</remarks>
        public Query OrWhereNotIn<T>(string column, IEnumerable<T> values)
        {
            Wheres.OrWhereNotIn(column, values);
            return this;
        }

        /// <summary>Adds a WHERE condition using IN with the supplied subquery.</summary>
        public Query WhereIn(string column, Query query)
        {
            Wheres.WhereIn(column, query);
            return this;
        }

        /// <summary>Adds a WHERE condition using IN with the subquery returned by the callback.</summary>
        /// <example>
        /// <code>
        /// new Query("Posts").WhereIn("AuthorId", q =>
        ///     q.From("Users").Select("Id").Where("Active", true));
        /// </code>
        /// </example>
        public Query WhereIn(string column, Func<Query, Query> callback)
        {
            return WhereIn(column, callback.Invoke(NewQuery()));
        }

        /// <summary>Adds a WHERE condition using NOT IN with the supplied subquery.</summary>
        public Query WhereNotIn(string column, Query query)
        {
            Wheres.WhereNotIn(column, query);
            return this;
        }

        /// <summary>Adds a WHERE condition using NOT IN with the subquery returned by the callback.</summary>
        public Query WhereNotIn(string column, Func<Query, Query> callback)
        {
            return WhereNotIn(column, callback.Invoke(NewQuery()));
        }

        /// <summary>Adds a WHERE condition using IN with the supplied subquery, joined with OR.</summary>
        public Query OrWhereIn(string column, Query query)
        {
            Wheres.OrWhereIn(column, query);
            return this;
        }

        /// <summary>Adds a WHERE condition using IN with the subquery returned by the callback, joined with OR.</summary>
        public Query OrWhereIn(string column, Func<Query, Query> callback)
        {
            return OrWhereIn(column, callback.Invoke(NewQuery()));
        }

        /// <summary>Adds a WHERE condition using NOT IN with the supplied subquery, joined with OR.</summary>
        public Query OrWhereNotIn(string column, Query query)
        {
            Wheres.OrWhereNotIn(column, query);
            return this;
        }

        /// <summary>Adds a WHERE condition using NOT IN with the subquery returned by the callback, joined with OR.</summary>
        public Query OrWhereNotIn(string column, Func<Query, Query> callback)
        {
            return OrWhereNotIn(column, callback.Invoke(NewQuery()));
        }

        /// <summary>Adds a WHERE comparison between a column and the supplied subquery.</summary>
        public Query Where(string column, string op, Query query)
        {
            Wheres.Where(column, op, query);
            return this;
        }

        /// <summary>Adds a WHERE comparison between a column and the subquery returned by the callback.</summary>
        public Query Where(string column, string op, Func<Query, Query> callback)
        {
            return Where(column, op, callback.Invoke(NewQuery()));
        }

        /// <summary>Adds a WHERE comparison between a column and the supplied subquery, joined with OR.</summary>
        public Query OrWhere(string column, string op, Query query)
        {
            Wheres.OrWhere(column, op, query);
            return this;
        }

        /// <summary>Adds a WHERE comparison between a column and the subquery returned by the callback, joined with OR.</summary>
        public Query OrWhere(string column, string op, Func<Query, Query> callback)
        {
            return OrWhere(column, op, callback.Invoke(NewQuery()));
        }

        /// <summary>Adds a WHERE equality test between a scalar subquery and a value.</summary>
        public Query WhereSub(Query query, object value)
        {
            Wheres.WhereSub(query, value);
            return this;
        }

        /// <summary>Adds a WHERE comparison between a scalar subquery and a value.</summary>
        public Query WhereSub(Query query, string op, object value)
        {
            Wheres.WhereSub(query, op, value);
            return this;
        }

        /// <summary>Adds a WHERE equality test between a scalar subquery and a value, joined with OR.</summary>
        public Query OrWhereSub(Query query, object value)
        {
            Wheres.OrWhereSub(query, value);
            return this;
        }

        /// <summary>Adds a WHERE comparison between a scalar subquery and a value, joined with OR.</summary>
        public Query OrWhereSub(Query query, string op, object value)
        {
            Wheres.OrWhereSub(query, op, value);
            return this;
        }

        /// <summary>Adds a WHERE condition using EXISTS for the supplied subquery.</summary>
        /// <exception cref="ArgumentException">The subquery has no FROM clause.</exception>
        public Query WhereExists(Query query)
        {
            Wheres.WhereExists(query);
            return this;
        }

        /// <summary>Adds a WHERE condition using EXISTS for the subquery returned by the callback.</summary>
        /// <exception cref="ArgumentException">The subquery has no FROM clause.</exception>
        public Query WhereExists(Func<Query, Query> callback)
        {
            return WhereExists(callback.Invoke(NewQuery()));
        }

        /// <summary>Adds a WHERE condition using NOT EXISTS for the supplied subquery.</summary>
        /// <exception cref="ArgumentException">The subquery has no FROM clause.</exception>
        public Query WhereNotExists(Query query)
        {
            Wheres.WhereNotExists(query);
            return this;
        }

        /// <summary>Adds a WHERE condition using NOT EXISTS for the subquery returned by the callback.</summary>
        /// <exception cref="ArgumentException">The subquery has no FROM clause.</exception>
        public Query WhereNotExists(Func<Query, Query> callback)
        {
            return WhereNotExists(callback.Invoke(NewQuery()));
        }

        /// <summary>Adds a WHERE condition using EXISTS for the supplied subquery, joined with OR.</summary>
        /// <exception cref="ArgumentException">The subquery has no FROM clause.</exception>
        public Query OrWhereExists(Query query)
        {
            Wheres.OrWhereExists(query);
            return this;
        }

        /// <summary>Adds a WHERE condition using EXISTS for the subquery returned by the callback, joined with OR.</summary>
        /// <exception cref="ArgumentException">The subquery has no FROM clause.</exception>
        public Query OrWhereExists(Func<Query, Query> callback)
        {
            return OrWhereExists(callback.Invoke(NewQuery()));
        }

        /// <summary>Adds a WHERE condition using NOT EXISTS for the supplied subquery, joined with OR.</summary>
        /// <exception cref="ArgumentException">The subquery has no FROM clause.</exception>
        public Query OrWhereNotExists(Query query)
        {
            Wheres.OrWhereNotExists(query);
            return this;
        }

        /// <summary>Adds a WHERE condition using NOT EXISTS for the subquery returned by the callback, joined with OR.</summary>
        /// <exception cref="ArgumentException">The subquery has no FROM clause.</exception>
        public Query OrWhereNotExists(Func<Query, Query> callback)
        {
            return OrWhereNotExists(callback.Invoke(NewQuery()));
        }

        #region Date
        /// <summary>Adds a WHERE comparison between the specified date part and a value.</summary>
        public Query WhereDatePart(string part, string column, string op, object value)
        {
            Wheres.WhereDatePart(part, column, op, value);
            return this;
        }

        /// <summary>Adds a negated WHERE comparison between the specified date part and a value.</summary>
        public Query WhereNotDatePart(string part, string column, string op, object value)
        {
            Wheres.WhereNotDatePart(part, column, op, value);
            return this;
        }

        /// <summary>Adds a WHERE comparison between the specified date part and a value, joined with OR.</summary>
        public Query OrWhereDatePart(string part, string column, string op, object value)
        {
            Wheres.OrWhereDatePart(part, column, op, value);
            return this;
        }

        /// <summary>Adds a negated WHERE comparison between the specified date part and a value, joined with OR.</summary>
        public Query OrWhereNotDatePart(string part, string column, string op, object value)
        {
            Wheres.OrWhereNotDatePart(part, column, op, value);
            return this;
        }

        /// <summary>Adds a WHERE comparison between the date portion of the column and a value.</summary>
        public Query WhereDate(string column, string op, object value)
        {
            Wheres.WhereDate(column, op, value);
            return this;
        }

        /// <summary>Adds a negated WHERE comparison between the date portion of the column and a value.</summary>
        public Query WhereNotDate(string column, string op, object value)
        {
            Wheres.WhereNotDate(column, op, value);
            return this;
        }

        /// <summary>Adds a WHERE comparison between the date portion of the column and a value, joined with OR.</summary>
        public Query OrWhereDate(string column, string op, object value)
        {
            Wheres.OrWhereDate(column, op, value);
            return this;
        }

        /// <summary>Adds a negated WHERE comparison between the date portion of the column and a value, joined with OR.</summary>
        public Query OrWhereNotDate(string column, string op, object value)
        {
            Wheres.OrWhereNotDate(column, op, value);
            return this;
        }

        /// <summary>Adds a WHERE comparison between the time portion of the column and a value.</summary>
        public Query WhereTime(string column, string op, object value)
        {
            Wheres.WhereTime(column, op, value);
            return this;
        }

        /// <summary>Adds a negated WHERE comparison between the time portion of the column and a value.</summary>
        public Query WhereNotTime(string column, string op, object value)
        {
            Wheres.WhereNotTime(column, op, value);
            return this;
        }

        /// <summary>Adds a WHERE comparison between the time portion of the column and a value, joined with OR.</summary>
        public Query OrWhereTime(string column, string op, object value)
        {
            Wheres.OrWhereTime(column, op, value);
            return this;
        }

        /// <summary>Adds a negated WHERE comparison between the time portion of the column and a value, joined with OR.</summary>
        public Query OrWhereNotTime(string column, string op, object value)
        {
            Wheres.OrWhereNotTime(column, op, value);
            return this;
        }

        /// <summary>Adds a WHERE equality test between the specified date part and a value.</summary>
        public Query WhereDatePart(string part, string column, object value) => WhereDatePart(part, column, "=", value);
        /// <summary>Adds a negated WHERE equality test between the specified date part and a value.</summary>
        public Query WhereNotDatePart(string part, string column, object value) => WhereNotDatePart(part, column, "=", value);
        /// <summary>Adds a WHERE equality test between the specified date part and a value, joined with OR.</summary>
        public Query OrWhereDatePart(string part, string column, object value) => OrWhereDatePart(part, column, "=", value);
        /// <summary>Adds a negated WHERE equality test between the specified date part and a value, joined with OR.</summary>
        public Query OrWhereNotDatePart(string part, string column, object value) => OrWhereNotDatePart(part, column, "=", value);

        /// <summary>Adds a WHERE equality test between the date portion of the column and a value.</summary>
        public Query WhereDate(string column, object value) => WhereDate(column, "=", value);
        /// <summary>Adds a negated WHERE equality test between the date portion of the column and a value.</summary>
        public Query WhereNotDate(string column, object value) => WhereNotDate(column, "=", value);
        /// <summary>Adds a WHERE equality test between the date portion of the column and a value, joined with OR.</summary>
        public Query OrWhereDate(string column, object value) => OrWhereDate(column, "=", value);
        /// <summary>Adds a negated WHERE equality test between the date portion of the column and a value, joined with OR.</summary>
        public Query OrWhereNotDate(string column, object value) => OrWhereNotDate(column, "=", value);

        /// <summary>Adds a WHERE equality test between the time portion of the column and a value.</summary>
        public Query WhereTime(string column, object value) => WhereTime(column, "=", value);
        /// <summary>Adds a negated WHERE equality test between the time portion of the column and a value.</summary>
        public Query WhereNotTime(string column, object value) => WhereNotTime(column, "=", value);
        /// <summary>Adds a WHERE equality test between the time portion of the column and a value, joined with OR.</summary>
        public Query OrWhereTime(string column, object value) => OrWhereTime(column, "=", value);
        /// <summary>Adds a negated WHERE equality test between the time portion of the column and a value, joined with OR.</summary>
        public Query OrWhereNotTime(string column, object value) => OrWhereNotTime(column, "=", value);
        #endregion
    }
}
