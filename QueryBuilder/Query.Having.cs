using System;
using System.Collections.Generic;

namespace SqlKata
{
    public partial class Query
    {
        /// <summary>Adds a HAVING comparison between a column and a value using <paramref name="op"/>.</summary>
        /// <remarks>For null values, <c>=</c> produces IS NULL and all other operators produce IS NOT NULL. For Boolean values, operators other than <c>=</c> produce inequality.</remarks>
        public Query Having(string column, string op, object value)
        {
            Havings.Where(column, op, value);
            return this;
        }

        /// <summary>Adds a negated HAVING comparison between a column and a value using <paramref name="op"/>.</summary>
        /// <remarks>For null values, <c>=</c> produces IS NULL and all other operators produce IS NOT NULL. Boolean values always use inequality.</remarks>
        public Query HavingNot(string column, string op, object value)
        {
            Havings.WhereNot(column, op, value);
            return this;
        }

        /// <summary>Adds a HAVING comparison between a column and a value using <paramref name="op"/>, joined with OR.</summary>
        /// <remarks>For null values, <c>=</c> produces IS NULL and all other operators produce IS NOT NULL. For Boolean values, operators other than <c>=</c> produce inequality.</remarks>
        public Query OrHaving(string column, string op, object value)
        {
            Havings.OrWhere(column, op, value);
            return this;
        }

        /// <summary>Adds a negated HAVING comparison between a column and a value using <paramref name="op"/>, joined with OR.</summary>
        /// <remarks>For null values, <c>=</c> produces IS NULL and all other operators produce IS NOT NULL. Boolean values always use inequality.</remarks>
        public Query OrHavingNot(string column, string op, object value)
        {
            Havings.OrWhereNot(column, op, value);
            return this;
        }

        /// <summary>Adds a HAVING equality test between a column and a value.</summary>
        /// <remarks>A null value produces IS NULL.</remarks>
        public Query Having(string column, object value) => Having(column, "=", value);
        /// <summary>Adds a negated HAVING equality test between a column and a value.</summary>
        /// <remarks>A null value produces IS NULL, even for this negated overload.</remarks>
        public Query HavingNot(string column, object value) => HavingNot(column, "=", value);
        /// <summary>Adds a HAVING equality test between a column and a value, joined with OR.</summary>
        /// <remarks>A null value produces IS NULL.</remarks>
        public Query OrHaving(string column, object value) => OrHaving(column, "=", value);
        /// <summary>Adds a negated HAVING equality test between a column and a value, joined with OR.</summary>
        /// <remarks>A null value produces IS NULL, even for this negated overload.</remarks>
        public Query OrHavingNot(string column, object value) => OrHavingNot(column, "=", value);

        /// <summary>Adds a HAVING condition for each property, using the property name as the column name.</summary>
        /// <remarks>Each comparison uses equality, with IS NULL for null values.</remarks>
        public Query Having(object constraints)
        {
            Havings.Where(constraints);
            return this;
        }

        /// <summary>Adds a HAVING condition for each column and value pair.</summary>
        /// <remarks>Each comparison uses equality, with IS NULL for null values.</remarks>
        public Query Having(IEnumerable<KeyValuePair<string, object>> values)
        {
            Havings.Where(values);
            return this;
        }

        /// <summary>Adds a HAVING condition using raw SQL and positional bindings.</summary>
        /// <remarks>Use trusted SQL and supply values in placeholder order through <paramref name="bindings"/>.</remarks>
        /// <example>
        /// <code>
        /// new Query("Posts").Select("AuthorId").GroupBy("AuthorId")
        ///     .HavingRaw("COUNT(*) > ?", 5);
        /// </code>
        /// </example>
        public Query HavingRaw(string sql, params object[] bindings)
        {
            Havings.WhereRaw(sql, bindings);
            return this;
        }

        /// <summary>Adds a HAVING condition using raw SQL and positional bindings, joined with OR.</summary>
        /// <remarks>Use trusted SQL and supply values in placeholder order through <paramref name="bindings"/>.</remarks>
        public Query OrHavingRaw(string sql, params object[] bindings)
        {
            Havings.OrWhereRaw(sql, bindings);
            return this;
        }

        /// <summary>Adds a nested group of HAVING conditions from the query returned by the callback.</summary>
        /// <remarks>An empty group is skipped without consuming pending OR or NOT flags.</remarks>
        public Query Having(Func<Query, Query> callback)
        {
            var query = callback.Invoke(NewQuery());

            if (query.Havings.HasConditions(EngineScope))
            {
                Havings.Clauses.Add(new NestedCondition
                {
                    Conditions = query.Havings,
                    IsNot = Havings.GetNot(),
                    IsOr = Havings.GetOr(),
                    Engine = EngineScope,
                    Component = "having"
                });
            }

            return this;
        }

        /// <summary>Adds a nested group of HAVING conditions.</summary>
        /// <remarks>An empty group is skipped without consuming pending OR or NOT flags.</remarks>
        public Query Having(ConditionGroup group)
        {
            if (group.HasConditions(EngineScope))
            {
                Havings.Clauses.Add(new NestedCondition
                {
                    Conditions = group,
                    IsNot = Havings.GetNot(),
                    IsOr = Havings.GetOr(),
                    Engine = EngineScope,
                    Component = "having"
                });
            }

            return this;
        }

        /// <summary>Adds a negated nested group of HAVING conditions from the query returned by the callback.</summary>
        /// <remarks>An empty group is skipped without consuming pending OR or NOT flags.</remarks>
        public Query HavingNot(Func<Query, Query> callback)
        {
            Havings.Not();
            return Having(callback);
        }

        /// <summary>Adds a negated nested group of HAVING conditions.</summary>
        /// <remarks>An empty group is skipped without consuming pending OR or NOT flags.</remarks>
        public Query HavingNot(ConditionGroup group)
        {
            Havings.Not();
            return Having(group);
        }

        /// <summary>Adds a nested group of HAVING conditions from the query returned by the callback, joined with OR.</summary>
        /// <remarks>An empty group is skipped without consuming pending OR or NOT flags.</remarks>
        public Query OrHaving(Func<Query, Query> callback)
        {
            Havings.Or();
            return Having(callback);
        }

        /// <summary>Adds a nested group of HAVING conditions, joined with OR.</summary>
        /// <remarks>An empty group is skipped without consuming pending OR or NOT flags.</remarks>
        public Query OrHaving(ConditionGroup group)
        {
            Havings.Or();
            return Having(group);
        }

        /// <summary>Adds a negated nested group of HAVING conditions from the query returned by the callback, joined with OR.</summary>
        /// <remarks>An empty group is skipped without consuming pending OR or NOT flags.</remarks>
        public Query OrHavingNot(Func<Query, Query> callback)
        {
            Havings.Or().Not();
            return Having(callback);
        }

        /// <summary>Adds a negated nested group of HAVING conditions, joined with OR.</summary>
        /// <remarks>An empty group is skipped without consuming pending OR or NOT flags.</remarks>
        public Query OrHavingNot(ConditionGroup group)
        {
            Havings.Or().Not();
            return Having(group);
        }

        /// <summary>Adds a HAVING comparison between two columns using <paramref name="op"/>.</summary>
        public Query HavingColumns(string first, string op, string second)
        {
            Havings.WhereColumns(first, op, second);
            return this;
        }

        /// <summary>Adds a HAVING comparison between two columns using <paramref name="op"/>, joined with OR.</summary>
        public Query OrHavingColumns(string first, string op, string second)
        {
            Havings.OrWhereColumns(first, op, second);
            return this;
        }

        /// <summary>Adds a HAVING condition that tests the column with IS NULL.</summary>
        public Query HavingNull(string column)
        {
            Havings.WhereNull(column);
            return this;
        }

        /// <summary>Adds a HAVING condition that tests the column with IS NOT NULL.</summary>
        public Query HavingNotNull(string column)
        {
            Havings.WhereNotNull(column);
            return this;
        }

        /// <summary>Adds a HAVING condition that tests the column with IS NULL, joined with OR.</summary>
        public Query OrHavingNull(string column)
        {
            Havings.OrWhereNull(column);
            return this;
        }

        /// <summary>Adds a HAVING condition that tests the column with IS NOT NULL, joined with OR.</summary>
        public Query OrHavingNotNull(string column)
        {
            Havings.OrWhereNotNull(column);
            return this;
        }

        /// <summary>Adds a HAVING condition that tests whether the column equals true.</summary>
        public Query HavingTrue(string column)
        {
            Havings.WhereTrue(column);
            return this;
        }

        /// <summary>Adds a HAVING condition that tests whether the column equals false.</summary>
        public Query HavingFalse(string column)
        {
            Havings.WhereFalse(column);
            return this;
        }

        /// <summary>Adds a HAVING condition that tests whether the column equals true, joined with OR.</summary>
        public Query OrHavingTrue(string column)
        {
            Havings.OrWhereTrue(column);
            return this;
        }

        /// <summary>Adds a HAVING condition that tests whether the column equals false, joined with OR.</summary>
        public Query OrHavingFalse(string column)
        {
            Havings.OrWhereFalse(column);
            return this;
        }

        /// <summary>Adds a HAVING condition using LIKE with the supplied pattern.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public Query HavingLike(string column, object value, string escapeCharacter = null)
        {
            Havings.WhereLike(column, value, escapeCharacter);
            return this;
        }

        /// <summary>Adds a negated HAVING condition using LIKE with the supplied pattern.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public Query HavingNotLike(string column, object value, string escapeCharacter = null)
        {
            Havings.WhereNotLike(column, value, escapeCharacter);
            return this;
        }

        /// <summary>Adds a HAVING condition using LIKE with the supplied pattern, joined with OR.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public Query OrHavingLike(string column, object value, string escapeCharacter = null)
        {
            Havings.OrWhereLike(column, value, escapeCharacter);
            return this;
        }

        /// <summary>Adds a negated HAVING condition using LIKE with the supplied pattern, joined with OR.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public Query OrHavingNotLike(string column, object value, string escapeCharacter = null)
        {
            Havings.OrWhereNotLike(column, value, escapeCharacter);
            return this;
        }

        /// <summary>Adds a HAVING condition using LIKE with a trailing % wildcard.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public Query HavingStarts(string column, object value, string escapeCharacter = null)
        {
            Havings.WhereStarts(column, value, escapeCharacter);
            return this;
        }

        /// <summary>Adds a negated HAVING condition using LIKE with a trailing % wildcard.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public Query HavingNotStarts(string column, object value, string escapeCharacter = null)
        {
            Havings.WhereNotStarts(column, value, escapeCharacter);
            return this;
        }

        /// <summary>Adds a HAVING condition using LIKE with a trailing % wildcard, joined with OR.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public Query OrHavingStarts(string column, object value, string escapeCharacter = null)
        {
            Havings.OrWhereStarts(column, value, escapeCharacter);
            return this;
        }

        /// <summary>Adds a negated HAVING condition using LIKE with a trailing % wildcard, joined with OR.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public Query OrHavingNotStarts(string column, object value, string escapeCharacter = null)
        {
            Havings.OrWhereNotStarts(column, value, escapeCharacter);
            return this;
        }

        /// <summary>Adds a HAVING condition using LIKE with a leading % wildcard.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public Query HavingEnds(string column, object value, string escapeCharacter = null)
        {
            Havings.WhereEnds(column, value, escapeCharacter);
            return this;
        }

        /// <summary>Adds a negated HAVING condition using LIKE with a leading % wildcard.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public Query HavingNotEnds(string column, object value, string escapeCharacter = null)
        {
            Havings.WhereNotEnds(column, value, escapeCharacter);
            return this;
        }

        /// <summary>Adds a HAVING condition using LIKE with a leading % wildcard, joined with OR.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public Query OrHavingEnds(string column, object value, string escapeCharacter = null)
        {
            Havings.OrWhereEnds(column, value, escapeCharacter);
            return this;
        }

        /// <summary>Adds a negated HAVING condition using LIKE with a leading % wildcard, joined with OR.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public Query OrHavingNotEnds(string column, object value, string escapeCharacter = null)
        {
            Havings.OrWhereNotEnds(column, value, escapeCharacter);
            return this;
        }

        /// <summary>Adds a HAVING condition using LIKE with % wildcards on both sides of the value.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public Query HavingContains(string column, object value, string escapeCharacter = null)
        {
            Havings.WhereContains(column, value, escapeCharacter);
            return this;
        }

        /// <summary>Adds a negated HAVING condition using LIKE with % wildcards on both sides of the value.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public Query HavingNotContains(string column, object value, string escapeCharacter = null)
        {
            Havings.WhereNotContains(column, value, escapeCharacter);
            return this;
        }

        /// <summary>Adds a HAVING condition using LIKE with % wildcards on both sides of the value, joined with OR.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public Query OrHavingContains(string column, object value, string escapeCharacter = null)
        {
            Havings.OrWhereContains(column, value, escapeCharacter);
            return this;
        }

        /// <summary>Adds a negated HAVING condition using LIKE with % wildcards on both sides of the value, joined with OR.</summary>
        /// <remarks>Use a trusted escape character for SQL ESCAPE. Wildcards in the pattern are preserved.</remarks>
        public Query OrHavingNotContains(string column, object value, string escapeCharacter = null)
        {
            Havings.OrWhereNotContains(column, value, escapeCharacter);
            return this;
        }

        /// <summary>Adds a HAVING condition using BETWEEN with inclusive bounds.</summary>
        public Query HavingBetween<T>(string column, T lower, T higher)
        {
            Havings.WhereBetween(column, lower, higher);
            return this;
        }

        /// <summary>Adds a HAVING condition using NOT BETWEEN with inclusive bounds.</summary>
        public Query HavingNotBetween<T>(string column, T lower, T higher)
        {
            Havings.WhereNotBetween(column, lower, higher);
            return this;
        }

        /// <summary>Adds a HAVING condition using BETWEEN with inclusive bounds, joined with OR.</summary>
        public Query OrHavingBetween<T>(string column, T lower, T higher)
        {
            Havings.OrWhereBetween(column, lower, higher);
            return this;
        }

        /// <summary>Adds a HAVING condition using NOT BETWEEN with inclusive bounds, joined with OR.</summary>
        public Query OrHavingNotBetween<T>(string column, T lower, T higher)
        {
            Havings.OrWhereNotBetween(column, lower, higher);
            return this;
        }

        /// <summary>Adds a HAVING condition using IN with the distinct input values.</summary>
        /// <remarks>A string counts as one value. An empty sequence makes this condition false.</remarks>
        public Query HavingIn<T>(string column, IEnumerable<T> values)
        {
            Havings.WhereIn(column, values);
            return this;
        }

        /// <summary>Adds a HAVING condition using NOT IN with the distinct input values.</summary>
        /// <remarks>A string counts as one value. An empty sequence makes this condition true.</remarks>
        public Query HavingNotIn<T>(string column, IEnumerable<T> values)
        {
            Havings.WhereNotIn(column, values);
            return this;
        }

        /// <summary>Adds a HAVING condition using IN with the distinct input values, joined with OR.</summary>
        /// <remarks>A string counts as one value. An empty sequence makes this condition false.</remarks>
        public Query OrHavingIn<T>(string column, IEnumerable<T> values)
        {
            Havings.OrWhereIn(column, values);
            return this;
        }

        /// <summary>Adds a HAVING condition using NOT IN with the distinct input values, joined with OR.</summary>
        /// <remarks>A string counts as one value. An empty sequence makes this condition true.</remarks>
        public Query OrHavingNotIn<T>(string column, IEnumerable<T> values)
        {
            Havings.OrWhereNotIn(column, values);
            return this;
        }

        /// <summary>Adds a HAVING condition using IN with the supplied subquery.</summary>
        public Query HavingIn(string column, Query query)
        {
            Havings.WhereIn(column, query);
            return this;
        }

        /// <summary>Adds a HAVING condition using IN with the subquery returned by the callback.</summary>
        public Query HavingIn(string column, Func<Query, Query> callback)
        {
            return HavingIn(column, callback.Invoke(NewQuery()));
        }

        /// <summary>Adds a HAVING condition using NOT IN with the supplied subquery.</summary>
        public Query HavingNotIn(string column, Query query)
        {
            Havings.WhereNotIn(column, query);
            return this;
        }

        /// <summary>Adds a HAVING condition using NOT IN with the subquery returned by the callback.</summary>
        public Query HavingNotIn(string column, Func<Query, Query> callback)
        {
            return HavingNotIn(column, callback.Invoke(NewQuery()));
        }

        /// <summary>Adds a HAVING condition using IN with the supplied subquery, joined with OR.</summary>
        public Query OrHavingIn(string column, Query query)
        {
            Havings.OrWhereIn(column, query);
            return this;
        }

        /// <summary>Adds a HAVING condition using IN with the subquery returned by the callback, joined with OR.</summary>
        public Query OrHavingIn(string column, Func<Query, Query> callback)
        {
            return OrHavingIn(column, callback.Invoke(NewQuery()));
        }

        /// <summary>Adds a HAVING condition using NOT IN with the supplied subquery, joined with OR.</summary>
        public Query OrHavingNotIn(string column, Query query)
        {
            Havings.OrWhereNotIn(column, query);
            return this;
        }

        /// <summary>Adds a HAVING condition using NOT IN with the subquery returned by the callback, joined with OR.</summary>
        public Query OrHavingNotIn(string column, Func<Query, Query> callback)
        {
            return OrHavingNotIn(column, callback.Invoke(NewQuery()));
        }

        /// <summary>Adds a HAVING comparison between a column and the supplied subquery.</summary>
        public Query Having(string column, string op, Query query)
        {
            Havings.Where(column, op, query);
            return this;
        }

        /// <summary>Adds a HAVING comparison between a column and the subquery returned by the callback.</summary>
        public Query Having(string column, string op, Func<Query, Query> callback)
        {
            return Having(column, op, callback.Invoke(NewQuery()));
        }

        /// <summary>Adds a HAVING comparison between a column and the supplied subquery, joined with OR.</summary>
        public Query OrHaving(string column, string op, Query query)
        {
            Havings.OrWhere(column, op, query);
            return this;
        }

        /// <summary>Adds a HAVING comparison between a column and the subquery returned by the callback, joined with OR.</summary>
        public Query OrHaving(string column, string op, Func<Query, Query> callback)
        {
            return OrHaving(column, op, callback.Invoke(NewQuery()));
        }

        /// <summary>Adds a HAVING equality test between a scalar subquery and a value.</summary>
        public Query HavingSub(Query query, object value)
        {
            Havings.WhereSub(query, value);
            return this;
        }

        /// <summary>Adds a HAVING comparison between a scalar subquery and a value.</summary>
        public Query HavingSub(Query query, string op, object value)
        {
            Havings.WhereSub(query, op, value);
            return this;
        }

        /// <summary>Adds a HAVING equality test between a scalar subquery and a value, joined with OR.</summary>
        public Query OrHavingSub(Query query, object value)
        {
            Havings.OrWhereSub(query, value);
            return this;
        }

        /// <summary>Adds a HAVING comparison between a scalar subquery and a value, joined with OR.</summary>
        public Query OrHavingSub(Query query, string op, object value)
        {
            Havings.OrWhereSub(query, op, value);
            return this;
        }

        /// <summary>Adds a HAVING condition using EXISTS for the supplied subquery.</summary>
        /// <exception cref="ArgumentException">The subquery has no FROM clause.</exception>
        public Query HavingExists(Query query)
        {
            Havings.WhereExists(query);
            return this;
        }

        /// <summary>Adds a HAVING condition using EXISTS for the subquery returned by the callback.</summary>
        /// <exception cref="ArgumentException">The subquery has no FROM clause.</exception>
        public Query HavingExists(Func<Query, Query> callback)
        {
            return HavingExists(callback.Invoke(NewQuery()));
        }

        /// <summary>Adds a HAVING condition using NOT EXISTS for the supplied subquery.</summary>
        /// <exception cref="ArgumentException">The subquery has no FROM clause.</exception>
        public Query HavingNotExists(Query query)
        {
            Havings.WhereNotExists(query);
            return this;
        }

        /// <summary>Adds a HAVING condition using NOT EXISTS for the subquery returned by the callback.</summary>
        /// <exception cref="ArgumentException">The subquery has no FROM clause.</exception>
        public Query HavingNotExists(Func<Query, Query> callback)
        {
            return HavingNotExists(callback.Invoke(NewQuery()));
        }

        /// <summary>Adds a HAVING condition using EXISTS for the supplied subquery, joined with OR.</summary>
        /// <exception cref="ArgumentException">The subquery has no FROM clause.</exception>
        public Query OrHavingExists(Query query)
        {
            Havings.OrWhereExists(query);
            return this;
        }

        /// <summary>Adds a HAVING condition using EXISTS for the subquery returned by the callback, joined with OR.</summary>
        /// <exception cref="ArgumentException">The subquery has no FROM clause.</exception>
        public Query OrHavingExists(Func<Query, Query> callback)
        {
            return OrHavingExists(callback.Invoke(NewQuery()));
        }

        /// <summary>Adds a HAVING condition using NOT EXISTS for the supplied subquery, joined with OR.</summary>
        /// <exception cref="ArgumentException">The subquery has no FROM clause.</exception>
        public Query OrHavingNotExists(Query query)
        {
            Havings.OrWhereNotExists(query);
            return this;
        }

        /// <summary>Adds a HAVING condition using NOT EXISTS for the subquery returned by the callback, joined with OR.</summary>
        /// <exception cref="ArgumentException">The subquery has no FROM clause.</exception>
        public Query OrHavingNotExists(Func<Query, Query> callback)
        {
            return OrHavingNotExists(callback.Invoke(NewQuery()));
        }

        #region Date
        /// <summary>Adds a HAVING comparison between the specified date part and a value.</summary>
        public Query HavingDatePart(string part, string column, string op, object value)
        {
            Havings.WhereDatePart(part, column, op, value);
            return this;
        }

        /// <summary>Adds a negated HAVING comparison between the specified date part and a value.</summary>
        public Query HavingNotDatePart(string part, string column, string op, object value)
        {
            Havings.WhereNotDatePart(part, column, op, value);
            return this;
        }

        /// <summary>Adds a HAVING comparison between the specified date part and a value, joined with OR.</summary>
        public Query OrHavingDatePart(string part, string column, string op, object value)
        {
            Havings.OrWhereDatePart(part, column, op, value);
            return this;
        }

        /// <summary>Adds a negated HAVING comparison between the specified date part and a value, joined with OR.</summary>
        public Query OrHavingNotDatePart(string part, string column, string op, object value)
        {
            Havings.OrWhereNotDatePart(part, column, op, value);
            return this;
        }

        /// <summary>Adds a HAVING comparison between the date portion of the column and a value.</summary>
        public Query HavingDate(string column, string op, object value)
        {
            Havings.WhereDate(column, op, value);
            return this;
        }

        /// <summary>Adds a negated HAVING comparison between the date portion of the column and a value.</summary>
        public Query HavingNotDate(string column, string op, object value)
        {
            Havings.WhereNotDate(column, op, value);
            return this;
        }

        /// <summary>Adds a HAVING comparison between the date portion of the column and a value, joined with OR.</summary>
        public Query OrHavingDate(string column, string op, object value)
        {
            Havings.OrWhereDate(column, op, value);
            return this;
        }

        /// <summary>Adds a negated HAVING comparison between the date portion of the column and a value, joined with OR.</summary>
        public Query OrHavingNotDate(string column, string op, object value)
        {
            Havings.OrWhereNotDate(column, op, value);
            return this;
        }

        /// <summary>Adds a HAVING comparison between the time portion of the column and a value.</summary>
        public Query HavingTime(string column, string op, object value)
        {
            Havings.WhereTime(column, op, value);
            return this;
        }

        /// <summary>Adds a negated HAVING comparison between the time portion of the column and a value.</summary>
        public Query HavingNotTime(string column, string op, object value)
        {
            Havings.WhereNotTime(column, op, value);
            return this;
        }

        /// <summary>Adds a HAVING comparison between the time portion of the column and a value, joined with OR.</summary>
        public Query OrHavingTime(string column, string op, object value)
        {
            Havings.OrWhereTime(column, op, value);
            return this;
        }

        /// <summary>Adds a negated HAVING comparison between the time portion of the column and a value, joined with OR.</summary>
        public Query OrHavingNotTime(string column, string op, object value)
        {
            Havings.OrWhereNotTime(column, op, value);
            return this;
        }

        /// <summary>Adds a HAVING equality test between the specified date part and a value.</summary>
        public Query HavingDatePart(string part, string column, object value) => HavingDatePart(part, column, "=", value);
        /// <summary>Adds a negated HAVING equality test between the specified date part and a value.</summary>
        public Query HavingNotDatePart(string part, string column, object value) => HavingNotDatePart(part, column, "=", value);
        /// <summary>Adds a HAVING equality test between the specified date part and a value, joined with OR.</summary>
        public Query OrHavingDatePart(string part, string column, object value) => OrHavingDatePart(part, column, "=", value);
        /// <summary>Adds a negated HAVING equality test between the specified date part and a value, joined with OR.</summary>
        public Query OrHavingNotDatePart(string part, string column, object value) => OrHavingNotDatePart(part, column, "=", value);

        /// <summary>Adds a HAVING equality test between the date portion of the column and a value.</summary>
        public Query HavingDate(string column, object value) => HavingDate(column, "=", value);
        /// <summary>Adds a negated HAVING equality test between the date portion of the column and a value.</summary>
        public Query HavingNotDate(string column, object value) => HavingNotDate(column, "=", value);
        /// <summary>Adds a HAVING equality test between the date portion of the column and a value, joined with OR.</summary>
        public Query OrHavingDate(string column, object value) => OrHavingDate(column, "=", value);
        /// <summary>Adds a negated HAVING equality test between the date portion of the column and a value, joined with OR.</summary>
        public Query OrHavingNotDate(string column, object value) => OrHavingNotDate(column, "=", value);

        /// <summary>Adds a HAVING equality test between the time portion of the column and a value.</summary>
        public Query HavingTime(string column, object value) => HavingTime(column, "=", value);
        /// <summary>Adds a negated HAVING equality test between the time portion of the column and a value.</summary>
        public Query HavingNotTime(string column, object value) => HavingNotTime(column, "=", value);
        /// <summary>Adds a HAVING equality test between the time portion of the column and a value, joined with OR.</summary>
        public Query OrHavingTime(string column, object value) => OrHavingTime(column, "=", value);
        /// <summary>Adds a negated HAVING equality test between the time portion of the column and a value, joined with OR.</summary>
        public Query OrHavingNotTime(string column, object value) => OrHavingNotTime(column, "=", value);
        #endregion
    }
}
