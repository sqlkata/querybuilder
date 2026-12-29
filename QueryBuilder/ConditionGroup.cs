using System;
using System.Collections.Generic;
using System.Linq;

namespace SqlKata
{
    /// <summary>Collects conditions for a WHERE, HAVING or JOIN predicate, including nested groups.</summary>
    /// <remarks>Component lookups ignore the component name because the group already identifies the predicate.
    /// A null engine argument defaults to <see cref="EngineScope"/>.</remarks>
    public class ConditionGroup : IConditional
    {
        private bool orFlag = false;
        private bool notFlag = false;

        /// <summary>Gets or sets the callback invoked after each read and reset of the OR flag.</summary>
        public Action OnGetOr { get; set; }
        /// <summary>Gets or sets the callback invoked after each read and reset of the NOT flag.</summary>
        public Action OnGetNot { get; set; }

        /// <summary>Gets or sets the default engine for adding, selecting and clearing clauses.</summary>
        public string EngineScope { get; set; } = null;
        /// <summary>Gets or sets the mutable list of clauses in insertion order.</summary>
        public List<AbstractClause> Clauses { get; set; }

        /// <summary>Creates an empty condition group.</summary>
        public ConditionGroup()
        {
            Clauses = [];
        }

        /// <summary>Copies the engine scope and clones each clause into a new group.</summary>
        /// <remarks>Pending OR and NOT flags and their callbacks are omitted.</remarks>
        public virtual ConditionGroup Clone()
        {
            return new ConditionGroup
            {
                EngineScope = EngineScope,
                Clauses = Clauses.Select(x => x.Clone()).ToList()
            };
        }

        IClauseContainer IClauseContainer.Clone() => Clone();

        /// <summary>Checks for applicable conditions, recursively skipping empty nested groups.</summary>
        public bool HasConditions(string engineCode = null)
        {
            engineCode ??= EngineScope;

            return Clauses.Any(x =>
            {
                if (engineCode != null && x.Engine != null && engineCode != x.Engine)
                {
                    return false;
                }

                if (x is NestedCondition nested)
                {
                    if (nested.Conditions is ConditionGroup group)
                    {
                        return group.HasConditions(engineCode);
                    }

                    if (nested.Conditions != null)
                    {
                        var component = nested.Component ?? "where";
                        return nested.Conditions.HasComponent(component, engineCode);
                    }

                    return false;
                }

                return true;
            });
        }

        /// <summary>Lists applicable conditions in order, preserving nested conditions as single entries.</summary>
        public List<AbstractCondition> GetConditions(string engineCode = null)
        {
            return GetComponents<AbstractCondition>(null, engineCode);
        }

        /// <summary>Lists clauses of the requested type for the effective engine, including shared clauses.</summary>
        /// <remarks>Without an engine or scope, clauses for all engines are included.</remarks>
        public List<C> GetComponents<C>(string component = null, string engineCode = null) where C : AbstractClause
        {
            engineCode ??= EngineScope;

            return Clauses
                .Where(x => engineCode == null || x.Engine == null || engineCode == x.Engine)
                .OfType<C>()
                .ToList();
        }

        /// <summary>Returns a new list of applicable clauses regardless of component name.</summary>
        public List<AbstractClause> GetComponents(string component = null, string engineCode = null)
        {
            return GetComponents<AbstractClause>(component, engineCode);
        }

        /// <summary>Finds the first clause of the requested type for the effective engine, falling back to a shared clause or null.</summary>
        public C GetOneComponent<C>(string component, string engineCode = null) where C : AbstractClause
        {
            engineCode ??= EngineScope;

            var all = GetComponents<C>(component, engineCode);
            return all.FirstOrDefault(c => c.Engine == engineCode) ?? all.FirstOrDefault(c => c.Engine == null);
        }

        /// <summary>Returns the first exact engine match, the first shared clause, or null, in that order.</summary>
        public AbstractClause GetOneComponent(string component, string engineCode = null)
        {
            return GetOneComponent<AbstractClause>(component, engineCode);
        }

        /// <summary>Checks for any applicable clause, counting even an empty nested group.</summary>
        public bool HasComponent(string component, string engineCode = null)
        {
            engineCode ??= EngineScope;
            return GetComponents(component, engineCode).Count != 0;
        }

        /// <summary>Removes shared and matching engine clauses, or all clauses when no engine or scope is set.</summary>
        /// <returns>This group.</returns>
        public ConditionGroup Clear(string engineCode = null)
        {
            engineCode ??= EngineScope;

            if (engineCode == null)
            {
                Clauses.Clear();
            }
            else
            {
                Clauses.RemoveAll(x => x.Engine == null || x.Engine == engineCode);
            }

            return this;
        }

        /// <summary>Clears the OR flag, invokes <see cref="OnGetOr"/> if set and returns the previous flag.</summary>
        public bool GetOr()
        {
            var ret = orFlag;
            orFlag = false;
            OnGetOr?.Invoke();
            return ret;
        }

        /// <summary>Clears the NOT flag, invokes <see cref="OnGetNot"/> if set and returns the previous flag.</summary>
        public bool GetNot()
        {
            var ret = notFlag;
            notFlag = false;
            OnGetNot?.Invoke();
            return ret;
        }

        /// <summary>Sets whether to connect the next condition with OR.</summary>
        public void SetOr(bool value)
        {
            orFlag = value;
        }

        /// <summary>Sets whether to negate the next condition.</summary>
        public void SetNot(bool value)
        {
            notFlag = value;
        }

        /// <summary>Sets the clause's engine, fills in a missing component name and appends the clause to this group.</summary>
        public void AddComponent(string component, AbstractClause clause, string engineCode = null)
        {
            clause.Engine = engineCode ?? EngineScope;
            if (component != null && clause.Component == null)
            {
                clause.Component = component;
            }
            Clauses.Add(clause);
        }

        /// <summary>Assigns the effective engine to the supplied clause and appends it to this group.</summary>
        /// <returns>This group.</returns>
        public IClauseContainer Add(AbstractClause clause, string engineCode = null)
        {
            AddComponent(clause.Component, clause, engineCode);
            return this;
        }

        /// <summary>Assigns the effective engine to each supplied clause and appends the clauses in enumeration order.</summary>
        /// <returns>This group.</returns>
        public IClauseContainer Add(IReadOnlyCollection<AbstractClause> clauses, string engineCode = null)
        {
            foreach (var clause in clauses)
            {
                Add(clause, engineCode);
            }
            return this;
        }

        /// <summary>Creates an empty, unattached group with the same engine scope.</summary>
        public IConditional NewChild() => new ConditionGroup { EngineScope = this.EngineScope };
    }
}
