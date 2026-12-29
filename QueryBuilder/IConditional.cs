using System;
using System.Collections.Generic;

namespace SqlKata
{
    /// <summary>Builds conditions with optional grouping, disjunction and negation.</summary>
    public interface IConditional : IClauseContainer
    {
        /// <summary>Gets the current engine scope, or null for unrestricted use.</summary>
        string EngineScope { get; }
        /// <summary>Gets the clauses. Implementations may return a snapshot of the list.</summary>
        List<AbstractClause> Clauses { get; }
        /// <summary>Returns and clears the pending OR flag.</summary>
        bool GetOr();
        /// <summary>Returns and clears the pending NOT flag.</summary>
        bool GetNot();
        /// <summary>Sets whether to connect the next condition with OR.</summary>
        void SetOr(bool value);
        /// <summary>Sets whether to negate the next condition.</summary>
        void SetNot(bool value);
        /// <summary>Adds a condition clause to this builder for the specified or default engine scope.</summary>
        void AddComponent(string component, AbstractClause clause, string engineCode = null);
        /// <summary>Creates an unattached builder in the same engine scope for nested conditions.</summary>
        IConditional NewChild();
    }
}
