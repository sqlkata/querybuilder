using System.Collections.Generic;

namespace SqlKata
{
    /// <summary>Provides engine-aware access to a collection of SQL clauses.</summary>
    public interface IClauseContainer
    {
        /// <summary>Checks whether the container has clauses applicable to the component and engine.</summary>
        bool HasComponent(string component, string engineCode = null);
        /// <summary>Gets the applicable clauses for a component as a list of the requested type.</summary>
        List<C> GetComponents<C>(string component, string engineCode = null) where C : AbstractClause;
        /// <summary>Creates a new container with copies of its clauses.</summary>
        IClauseContainer Clone();
    }
}
