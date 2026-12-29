using System;

namespace SqlKata
{
    public partial class Query
    {

        private Query Join(Func<Join, Join> callback)
        {
            var join = callback.Invoke(new Join().AsInner());

            var baseJoin = new BaseJoin
            {
                Join = join,
                Component = "join",
                Engine = EngineScope
            };
            Joins.Add(baseJoin);

            return this;
        }

        /// <summary>Appends a join that compares two columns.</summary>
        /// <param name="table">The table to join, optionally with an alias.</param>
        /// <param name="first">The left column of the comparison.</param>
        /// <param name="second">The right column of the comparison.</param>
        /// <param name="op">The comparison operator, defaulting to equality.</param>
        /// <param name="type">The trusted SQL join type, defaulting to <c>inner join</c>.</param>
        /// <returns>This query.</returns>
        public Query Join(
            string table,
            string first,
            string second,
            string op = "=",
            string type = "inner join"
        )
        {
            return Join(j => j.JoinWith(table).WhereColumns(first, op, second).AsType(type));
        }

        /// <summary>Appends a join to a table with custom ON conditions.</summary>
        /// <param name="table">The table to join, optionally with an alias.</param>
        /// <param name="callback">A callback that builds the ON conditions.</param>
        /// <param name="type">The trusted SQL join type, defaulting to <c>inner join</c>.</param>
        /// <returns>This query.</returns>
        public Query Join(string table, Func<Join, Join> callback, string type = "inner join")
        {
            return Join(j => j.JoinWith(table).Where(callback).AsType(type));
        }

        /// <summary>Appends a join to a derived table with custom ON conditions.</summary>
        /// <param name="query">The subquery to clone for the join, including its alias.</param>
        /// <param name="onCallback">A callback that builds the ON conditions.</param>
        /// <param name="type">The trusted SQL join type, defaulting to <c>inner join</c>.</param>
        /// <returns>This query.</returns>
        public Query Join(Query query, Func<Join, Join> onCallback, string type = "inner join")
        {
            return Join(j => j.JoinWith(query).Where(onCallback).AsType(type));
        }

        /// <summary>Appends a left join that compares two columns.</summary>
        /// <param name="table">The table to join, optionally with an alias.</param>
        /// <param name="first">The left column of the comparison.</param>
        /// <param name="second">The right column of the comparison.</param>
        /// <param name="op">The comparison operator, defaulting to equality.</param>
        /// <returns>This query.</returns>
        public Query LeftJoin(string table, string first, string second, string op = "=")
        {
            return Join(table, first, second, op, "left join");
        }

        /// <summary>Appends a left join to a table with custom ON conditions.</summary>
        /// <param name="table">The table to join, optionally with an alias.</param>
        /// <param name="callback">A callback that builds the ON conditions.</param>
        /// <returns>This query.</returns>
        public Query LeftJoin(string table, Func<Join, Join> callback)
        {
            return Join(table, callback, "left join");
        }

        /// <summary>Appends a left join to a derived table with custom ON conditions.</summary>
        /// <param name="query">The subquery to clone for the join, including its alias.</param>
        /// <param name="onCallback">A callback that builds the ON conditions.</param>
        /// <returns>This query.</returns>
        public Query LeftJoin(Query query, Func<Join, Join> onCallback)
        {
            return Join(query, onCallback, "left join");
        }

        /// <summary>Appends a right join that compares two columns.</summary>
        /// <param name="table">The table to join, optionally with an alias.</param>
        /// <param name="first">The left column of the comparison.</param>
        /// <param name="second">The right column of the comparison.</param>
        /// <param name="op">The comparison operator, defaulting to equality.</param>
        /// <returns>This query.</returns>
        public Query RightJoin(string table, string first, string second, string op = "=")
        {
            return Join(table, first, second, op, "right join");
        }

        /// <summary>Appends a right join to a table with custom ON conditions.</summary>
        /// <param name="table">The table to join, optionally with an alias.</param>
        /// <param name="callback">A callback that builds the ON conditions.</param>
        /// <returns>This query.</returns>
        public Query RightJoin(string table, Func<Join, Join> callback)
        {
            return Join(table, callback, "right join");
        }

        /// <summary>Appends a right join to a derived table with custom ON conditions.</summary>
        /// <param name="query">The subquery to clone for the join, including its alias.</param>
        /// <param name="onCallback">A callback that builds the ON conditions.</param>
        /// <returns>This query.</returns>
        public Query RightJoin(Query query, Func<Join, Join> onCallback)
        {
            return Join(query, onCallback, "right join");
        }

        /// <summary>Appends a cross join, pairing each existing row with every row of the joined table.</summary>
        /// <param name="table">The table to join, optionally with an alias.</param>
        /// <returns>This query.</returns>
        public Query CrossJoin(string table)
        {
            return Join(j => j.JoinWith(table).AsCross());
        }

    }
}
