using System;
using System.Collections.Generic;
using System.Linq;

namespace SqlKata
{
    /// <summary>Builds a JOIN by specifying its type, source and ON conditions.</summary>
    /// <remarks>Fluent configuration methods modify and return this join.</remarks>
    public class Join : IConditional
    {
        /// <summary>Stores the SQL join type, initially <c>inner join</c>.</summary>
        protected string _type = "inner join";
        private bool orFlag = false;
        private bool notFlag = false;
        /// <summary>Stores legacy clauses other than the joined source and conditions.</summary>
        protected List<AbstractClause> _clauses = new List<AbstractClause>();

        /// <summary>Gets or sets the group of ON conditions.</summary>
        public ConditionGroup Conditions { get; set; } = new ConditionGroup();
        /// <summary>Gets or sets the table, subquery or raw expression being joined.</summary>
        public AbstractFrom FromClause { get; set; }

        /// <summary>Gets or sets the default engine for new join sources and child joins.</summary>
        public string EngineScope { get; set; } = null;

        /// <summary>Gets a combined list of clause references or replaces the join's clauses from a list.</summary>
        /// <remarks>Changing the returned list does not change the join. Assignment retains only the last source.</remarks>
        [Obsolete("Use dedicated properties (Conditions, FromClause) instead.")]
        public List<AbstractClause> Clauses
        {
            get
            {
                var all = new List<AbstractClause>(_clauses);
                if (FromClause != null)
                {
                    all.Add(FromClause);
                }
                all.AddRange(Conditions.Clauses);
                return all;
            }
            set
            {
                _clauses.Clear();
                Conditions.Clauses.Clear();
                FromClause = null;
                if (value != null)
                {
                    foreach (var clause in value)
                    {
                        if (clause is AbstractFrom from)
                        {
                            FromClause = from;
                        }
                        else if (clause is AbstractCondition)
                        {
                            Conditions.Clauses.Add(clause);
                        }
                        else
                        {
                            _clauses.Add(clause);
                        }
                    }
                }
            }
        }

        /// <summary>Gets the SQL join type or sets it using invariant uppercase.</summary>
        public string Type
        {
            get => _type;
            set => _type = value?.ToUpperInvariant();
        }

        /// <summary>Creates an inner join with no source or conditions.</summary>
        public Join()
        {
        }

        /// <summary>Copies the type and scope and clones the source, conditions and remaining clauses.</summary>
        /// <returns>A new join with no pending OR or NOT flags.</returns>
        public virtual Join Clone()
        {
            var clone = new Join
            {
                _type = _type,
                EngineScope = EngineScope,
                FromClause = FromClause?.Clone() as AbstractFrom,
                Conditions = Conditions.Clone(),
                _clauses = _clauses.Select(x => x.Clone()).ToList()
            };
            return clone;
        }

        IClauseContainer IClauseContainer.Clone() => Clone();

        /// <summary>Sets the full join type, such as <c>LEFT JOIN</c>, without validating the SQL.</summary>
        public Join AsType(string type)
        {
            Type = type;
            return this;
        }

        /// <summary>Sets the type to INNER JOIN.</summary>
        public Join AsInner() => AsType("inner join");
        /// <summary>Sets the type to OUTER JOIN.</summary>
        public Join AsOuter() => AsType("outer join");
        /// <summary>Sets the type to LEFT JOIN.</summary>
        public Join AsLeft() => AsType("left join");
        /// <summary>Sets the type to RIGHT JOIN.</summary>
        public Join AsRight() => AsType("right join");
        /// <summary>Sets the type to CROSS JOIN.</summary>
        public Join AsCross() => AsType("cross join");

        /// <summary>Replaces the join source with the specified table.</summary>
        public Join JoinWith(string table)
        {
            FromClause = new FromClause { Table = table, Engine = EngineScope, Component = "from" };
            return this;
        }

        /// <summary>Replaces the source with a clone of the query, overriding its alias when supplied.</summary>
        public Join JoinWith(Query query, string alias = null)
        {
            query = query.Clone();
            if (alias != null)
            {
                query.As(alias);
            }
            FromClause = new QueryFromClause { Query = query, Engine = EngineScope, Component = "from" };
            return this;
        }

        /// <summary>Passes a new query to the callback and joins a clone of its result with an optional alias.</summary>
        public Join JoinWith(Func<Query, Query> callback, string alias = null)
        {
            return JoinWith(callback.Invoke(new Query()), alias);
        }

        /// <summary>Replaces the source with a raw SQL expression and its bindings.</summary>
        /// <param name="sql">Trusted SQL for the join source.</param>
        /// <param name="bindings">Values for the expression's placeholders.</param>
        public Join JoinWithRaw(string sql, params object[] bindings)
        {
            FromClause = new RawFromClause { Expression = sql, Bindings = bindings, Engine = EngineScope, Component = "from" };
            return this;
        }

        /// <summary>
        /// Sets the joined table by calling <see cref="JoinWith(string)"/>.
        /// </summary>
        public Join From(string table) => JoinWith(table);
        /// <summary>Sets the source to a clone of the query with an optional alias.</summary>
        public Join From(Query query, string alias = null) => JoinWith(query, alias);
        /// <summary>Sets the source to a clone of the callback's result with an optional alias.</summary>
        public Join From(Func<Query, Query> callback, string alias = null) => JoinWith(callback, alias);
        /// <summary>Sets the source to a trusted raw SQL expression with bindings.</summary>
        public Join FromRaw(string sql, params object[] bindings) => JoinWithRaw(sql, bindings);

        /// <summary>Assigns the component and engine to the clause, then replaces the source or appends the clause by type.</summary>
        [Obsolete("Use dedicated properties (Conditions, FromClause) instead.")]
        public Join AddComponent(string component, AbstractClause clause, string engineCode = null)
        {
            engineCode ??= EngineScope;
            clause.Engine = engineCode;
            clause.Component = component;

            if (clause is AbstractFrom from)
            {
                FromClause = from;
            }
            else if (clause is AbstractCondition)
            {
                Conditions.AddComponent(component, clause, engineCode);
            }
            else
            {
                _clauses.Add(clause);
            }

            return this;
        }



        /// <summary>Lists applicable clauses for a component as the requested type. Use <c>where</c> for ON conditions.</summary>
        [Obsolete("Use dedicated properties (Conditions, FromClause) instead.")]
        public List<C> GetComponents<C>(string component, string engineCode = null) where C : AbstractClause
        {
            engineCode ??= EngineScope;

            if (component == "from" && FromClause is C cFrom && (engineCode == null || FromClause.Engine == null || FromClause.Engine == engineCode))
            {
                return new List<C> { cFrom };
            }

            if (component == "where")
            {
                return Conditions.GetComponents<C>(null, engineCode);
            }

            return _clauses
                .Where(x => x.Component == component)
                .Where(x => engineCode == null || x.Engine == null || engineCode == x.Engine)
                .Cast<C>()
                .ToList();
        }

        /// <summary>Lists applicable clauses for a component, including shared clauses.</summary>
        [Obsolete("Use dedicated properties (Conditions, FromClause) instead.")]
        public List<AbstractClause> GetComponents(string component, string engineCode = null)
        {
            return GetComponents<AbstractClause>(component, engineCode);
        }

        /// <summary>Gets a component as the requested type, preferring an exact engine match over a shared clause.</summary>
        [Obsolete("Use dedicated properties (Conditions, FromClause) instead.")]
        public C GetOneComponent<C>(string component, string engineCode = null) where C : AbstractClause
        {
            engineCode ??= EngineScope;
            var all = GetComponents<C>(component, engineCode);
            return all.FirstOrDefault(c => c.Engine == engineCode) ?? all.FirstOrDefault(c => c.Engine == null);
        }

        /// <summary>Returns the first component for the effective engine, the first shared match, or null.</summary>
        [Obsolete("Use dedicated properties (Conditions, FromClause) instead.")]
        public AbstractClause GetOneComponent(string component, string engineCode = null)
        {
            return GetOneComponent<AbstractClause>(component, engineCode);
        }

        /// <summary>Checks for an applicable component, ignoring empty nested groups for <c>where</c>.</summary>
        [Obsolete("Use dedicated properties (Conditions, FromClause) instead.")]
        public bool HasComponent(string component, string engineCode = null)
        {
            engineCode ??= EngineScope;
            if (component == "from") return FromClause != null && (engineCode == null || FromClause.Engine == null || FromClause.Engine == engineCode);
            if (component == "where") return Conditions.HasConditions(engineCode);
            return _clauses.Any(x => x.Component == component && (engineCode == null || x.Engine == null || engineCode == x.Engine));
        }

        /// <summary>Removes clauses for the component and effective engine.</summary>
        /// <remarks>With an engine selected, shared conditions and legacy clauses are removed but a shared source is retained.</remarks>
        [Obsolete("Use dedicated properties (Conditions, FromClause) instead.")]
        public Join ClearComponent(string component, string engineCode = null)
        {
            engineCode ??= EngineScope;

            if (component == "from")
            {
                if (engineCode == null || FromClause?.Engine == engineCode)
                {
                    FromClause = null;
                }
            }
            else if (component == "where")
            {
                Conditions.Clear(engineCode);
            }
            else
            {
                _clauses.RemoveAll(x => x.Component == component && (engineCode == null || x.Engine == null || engineCode == x.Engine));
            }

            return this;
        }

        /// <summary>Marks the next condition for connection with OR.</summary>
        public Join Or()
        {
            orFlag = true;
            return this;
        }

        /// <summary>Enables or cancels negation of the next condition.</summary>
        public Join Not(bool flag = true)
        {
            notFlag = flag;
            return this;
        }

        /// <summary>Returns and clears the pending OR flag.</summary>
        public bool GetOr()
        {
            var ret = orFlag;
            orFlag = false;
            return ret;
        }

        /// <summary>Returns and clears the pending NOT flag.</summary>
        public bool GetNot()
        {
            var ret = notFlag;
            notFlag = false;
            return ret;
        }

        /// <summary>Sets whether to connect the next condition with OR.</summary>
        public void SetOr(bool value) => orFlag = value;
        /// <summary>Sets whether to negate the next condition.</summary>
        public void SetNot(bool value) => notFlag = value;

        void IConditional.AddComponent(string component, AbstractClause clause, string engineCode)
        {
            Conditions.AddComponent("where", clause, engineCode);
        }

        IConditional IConditional.NewChild() => new Join { EngineScope = this.EngineScope };

        /// <summary>Adds an ON comparison between two columns, using equality by default.</summary>
        public Join On(string first, string second, string op = "=") => this.WhereColumns(first, op, second);
        /// <summary>Adds an alternative column comparison to the ON conditions using OR.</summary>
        public Join OrOn(string first, string second, string op = "=") => this.Or().WhereColumns(first, op, second);
    }
}
