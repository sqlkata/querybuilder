using System;
using System.Collections.Generic;
using System.Linq;

namespace SqlKata
{
    /// <summary>Base class for predicates in a query.</summary>
    public abstract class AbstractCondition : AbstractClause
    {
        /// <summary>Gets or sets whether to join this predicate to the preceding one with OR instead of AND.</summary>
        public bool IsOr { get; set; } = false;
        /// <summary>Gets or sets whether to negate the predicate.</summary>
        public bool IsNot { get; set; } = false;
    }

    /// <summary>
    /// Represents a comparison between a column and a value.
    /// </summary>
    public class BasicCondition : AbstractCondition
    {
        /// <summary>Gets or sets the name of the column to test.</summary>
        public string Column { get; set; }
        /// <summary>Gets or sets the comparison operator.</summary>
        public string Operator { get; set; }
        /// <summary>Gets or sets the value to compare with the column.</summary>
        public virtual object Value { get; set; }

        /// <inheritdoc />
        public override AbstractClause Clone()
        {
            return new BasicCondition
            {
                Engine = Engine,
                Column = Column,
                Operator = Operator,
                Value = Value,
                IsOr = IsOr,
                IsNot = IsNot,
                Component = Component,
            };
        }
    }

    /// <summary>Represents a string comparison or pattern match.</summary>
    public class BasicStringCondition : BasicCondition
    {
        private string escapeCharacter = null;
        /// <summary>Gets or sets the optional pattern escape character. Blank input clears it.</summary>
        /// <exception cref="ArgumentOutOfRangeException">A nonblank value contains more than one character.</exception>
        public string EscapeCharacter
        {
            get => escapeCharacter;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    value = null;
                else if (value.Length > 1)
                    throw new ArgumentOutOfRangeException($"The {nameof(EscapeCharacter)} can only contain a single character!");
                escapeCharacter = value;
            }
        }
        /// <inheritdoc />
        public override AbstractClause Clone()
        {
            return new BasicStringCondition
            {
                Engine = Engine,
                Column = Column,
                Operator = Operator,
                Value = Value,
                IsOr = IsOr,
                IsNot = IsNot,
                EscapeCharacter = EscapeCharacter,
                Component = Component,
            };
        }
    }

    /// <summary>Represents a comparison against a date, time, or date part.</summary>
    public class BasicDateCondition : BasicCondition
    {
        /// <summary>Gets or sets the part to compare, such as year or month.</summary>
        public string Part { get; set; }

        /// <inheritdoc />
        public override AbstractClause Clone()
        {
            return new BasicDateCondition
            {
                Engine = Engine,
                Column = Column,
                Operator = Operator,
                Value = Value,
                IsOr = IsOr,
                IsNot = IsNot,
                Part = Part,
                Component = Component,
            };
        }
    }

    /// <summary>
    /// Represents a comparison between two columns.
    /// </summary>
    public class TwoColumnsCondition : AbstractCondition
    {
        /// <summary>Gets or sets the column on the left of the comparison.</summary>
        public string First { get; set; }
        /// <summary>Gets or sets the comparison operator.</summary>
        public string Operator { get; set; }
        /// <summary>Gets or sets the column on the right of the comparison.</summary>
        public string Second { get; set; }

        /// <inheritdoc />
        public override AbstractClause Clone()
        {
            return new TwoColumnsCondition
            {
                Engine = Engine,
                First = First,
                Operator = Operator,
                Second = Second,
                IsOr = IsOr,
                IsNot = IsNot,
                Component = Component,
            };
        }
    }

    /// <summary>
    /// Compares a column on the left with a subquery on the right.
    /// </summary>
    public class QueryCondition : AbstractCondition
    {
        /// <summary>Gets or sets the name of the column to test.</summary>
        public string Column { get; set; }
        /// <summary>Gets or sets the comparison operator.</summary>
        public string Operator { get; set; }
        /// <summary>Gets or sets the subquery on the right of the comparison.</summary>
        public Query Query { get; set; }

        /// <inheritdoc />
        public override AbstractClause Clone()
        {
            return new QueryCondition
            {
                Engine = Engine,
                Column = Column,
                Operator = Operator,
                Query = Query.Clone(),
                IsOr = IsOr,
                IsNot = IsNot,
                Component = Component,
            };
        }
    }

    /// <summary>
    /// Compares a subquery on the left with a value on the right.
    /// </summary>
    public class SubQueryCondition : AbstractCondition
    {
        /// <summary>Gets or sets the value to compare with the subquery result.</summary>
        public object Value { get; set; }
        /// <summary>Gets or sets the comparison operator.</summary>
        public string Operator { get; set; }
        /// <summary>Gets or sets the subquery on the left of the comparison.</summary>
        public Query Query { get; set; }

        /// <inheritdoc />
        public override AbstractClause Clone()
        {
            return new SubQueryCondition
            {
                Engine = Engine,
                Value = Value,
                Operator = Operator,
                Query = Query.Clone(),
                IsOr = IsOr,
                IsNot = IsNot,
                Component = Component,
            };
        }
    }

    /// <summary>
    /// Tests membership in a list of values using IN or NOT IN.
    /// </summary>
    public class InCondition : AbstractCondition
    {
        /// <summary>Gets or sets the name of the column to test.</summary>
        public string Column { get; set; }
        /// <summary>Gets or sets the candidate values for the IN predicate.</summary>
        public IEnumerable<object> Values { get; set; }
        /// <inheritdoc />
        public override AbstractClause Clone()
        {
            return new InCondition
            {
                Engine = Engine,
                Column = Column,
                Values = new List<object>(Values),
                IsOr = IsOr,
                IsNot = IsNot,
                Component = Component,
            };
        }

    }

    /// <summary>
    /// Tests membership in the results of a subquery using IN or NOT IN.
    /// </summary>
    public class InQueryCondition : AbstractCondition
    {
        /// <summary>Gets or sets the subquery that supplies the candidate values.</summary>
        public Query Query { get; set; }
        /// <summary>Gets or sets the name of the column to test.</summary>
        public string Column { get; set; }
        /// <inheritdoc />
        public override AbstractClause Clone()
        {
            return new InQueryCondition
            {
                Engine = Engine,
                Column = Column,
                Query = Query.Clone(),
                IsOr = IsOr,
                IsNot = IsNot,
                Component = Component,
            };
        }
    }

    /// <summary>
    /// Tests a range with inclusive bounds using BETWEEN or NOT BETWEEN.
    /// </summary>
    public class BetweenCondition : AbstractCondition
    {
        /// <summary>Gets or sets the name of the column to test.</summary>
        public string Column { get; set; }
        /// <summary>Gets or sets the inclusive upper bound.</summary>
        public object Higher { get; set; }
        /// <summary>Gets or sets the inclusive lower bound.</summary>
        public object Lower { get; set; }
        /// <inheritdoc />
        public override AbstractClause Clone()
        {
            return new BetweenCondition
            {
                Engine = Engine,
                Column = Column,
                Higher = Higher,
                Lower = Lower,
                IsOr = IsOr,
                IsNot = IsNot,
                Component = Component,
            };
        }
    }

    /// <summary>
    /// Tests a column with IS NULL or IS NOT NULL.
    /// </summary>
    public class NullCondition : AbstractCondition
    {
        /// <summary>Gets or sets the name of the column to test.</summary>
        public string Column { get; set; }

        /// <inheritdoc />
        public override AbstractClause Clone()
        {
            return new NullCondition
            {
                Engine = Engine,
                Column = Column,
                IsOr = IsOr,
                IsNot = IsNot,
                Component = Component,
            };
        }
    }

    /// <summary>
    /// Represents a boolean (true/false) condition.
    /// </summary>
    public class BooleanCondition : AbstractCondition
    {
        /// <summary>Gets or sets the name of the column to test.</summary>
        public string Column { get; set; }
        /// <summary>Gets or sets the Boolean value to compare with the column.</summary>
        public bool Value { get; set; }

        /// <inheritdoc />
        public override AbstractClause Clone()
        {
            return new BooleanCondition
            {
                Engine = Engine,
                Column = Column,
                IsOr = IsOr,
                IsNot = IsNot,
                Component = Component,
                Value = Value,
            };
        }
    }

    /// <summary>
    /// Groups conditions in parentheses so they are evaluated together.
    /// </summary>
    public class NestedCondition : AbstractCondition
    {
        /// <summary>Gets or sets the container for the grouped predicates.</summary>
        public IClauseContainer Conditions { get; set; }

        /// <summary>Gets or sets the same container as <see cref="Conditions"/>.</summary>
        [Obsolete("Use Conditions instead.")]
        public IClauseContainer Query
        {
            get => Conditions;
            set => Conditions = value;
        }

        /// <inheritdoc />
        public override AbstractClause Clone()
        {
            return new NestedCondition
            {
                Engine = Engine,
                Conditions = Conditions?.Clone(),
                IsOr = IsOr,
                IsNot = IsNot,
                Component = Component,
            };
        }
    }

    /// <summary>
    /// Tests whether a subquery returns any rows using EXISTS or NOT EXISTS.
    /// </summary>
    public class ExistsCondition : AbstractCondition
    {
        /// <summary>Gets or sets the subquery to test for the presence of rows.</summary>
        public Query Query { get; set; }

        /// <inheritdoc />
        public override AbstractClause Clone()
        {
            return new ExistsCondition
            {
                Engine = Engine,
                Query = Query.Clone(),
                IsOr = IsOr,
                IsNot = IsNot,
                Component = Component,
            };
        }
    }

    /// <summary>Represents a predicate specified as raw SQL.</summary>
    public class RawCondition : AbstractCondition
    {
        /// <summary>Gets or sets the raw SQL predicate.</summary>
        public string Expression { get; set; }
        /// <summary>Gets or sets the values for the placeholders in the raw SQL expression.</summary>
        public object[] Bindings { set; get; }

        /// <inheritdoc />
        public override AbstractClause Clone()
        {
            return new RawCondition
            {
                Engine = Engine,
                Expression = Expression,
                Bindings = Bindings,
                IsOr = IsOr,
                IsNot = IsNot,
                Component = Component,
            };
        }
    }
}
