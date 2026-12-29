using System;

namespace SqlKata
{
    /// <summary>Base class for clauses that join table sources.</summary>
    public abstract class AbstractJoin : AbstractClause
    {

    }

    /// <summary>Represents a join defined by a <see cref="SqlKata.Join"/> object.</summary>
    public class BaseJoin : AbstractJoin
    {
        /// <summary>Gets or sets the join type, table source, and conditions as a single join definition.</summary>
        public Join Join { get; set; }

        /// <inheritdoc />
        public override AbstractClause Clone()
        {
            return new BaseJoin
            {
                Engine = Engine,
                Join = Join.Clone(),
                Component = Component,
            };
        }
    }

    /// <summary>Stores a deep join expression and its key naming conventions.</summary>
    public class DeepJoin : AbstractJoin
    {
        /// <summary>Gets or sets the join type.</summary>
        public string Type { get; set; }
        /// <summary>Gets or sets the expression describing the join path.</summary>
        public string Expression { get; set; }
        /// <summary>Gets or sets the suffix for source key names.</summary>
        public string SourceKeySuffix { get; set; }
        /// <summary>Gets or sets the target key name.</summary>
        public string TargetKey { get; set; }
        /// <summary>Gets or sets the function for deriving source key names.</summary>
        public Func<string, string> SourceKeyGenerator { get; set; }
        /// <summary>Gets or sets the function for deriving target key names.</summary>
        public Func<string, string> TargetKeyGenerator { get; set; }

        /// <inheritdoc />
        public override AbstractClause Clone()
        {
            return new DeepJoin
            {
                Engine = Engine,
                Component = Component,
                Type = Type,
                Expression = Expression,
                SourceKeySuffix = SourceKeySuffix,
                TargetKey = TargetKey,
                SourceKeyGenerator = SourceKeyGenerator,
                TargetKeyGenerator = TargetKeyGenerator,
            };
        }
    }
}
