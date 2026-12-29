using System;
using System.Collections.Generic;
using System.Linq;

namespace SqlKata.Compilers
{
    public partial class Compiler
    {
        private static readonly string[] stringOperators = ["starts", "ends", "contains", "like"];

        /// <summary>Joins nonempty predicates with AND or OR, skipping conditions that produce no SQL.</summary>
        public virtual void VisitConditions(CompileContext ctx, List<AbstractCondition> conditions)
        {
            var isFirst = true;

            for (var i = 0; i < conditions.Count; i++)
            {
                var cond = conditions[i];
                var beforeLen = ctx.Buffer.Length;

                if (!isFirst)
                {
                    ctx.Write(cond.IsOr ? "OR " : "AND ");
                }

                var condStart = ctx.Buffer.Length;
                VisitCondition(ctx, cond);

                if (ctx.Buffer.Length == condStart)
                {
                    // Nothing was written for this condition, rollback operator if added
                    ctx.Buffer.Length = beforeLen;
                }
                else
                {
                    isFirst = false;
                    if (i < conditions.Count - 1)
                    {
                        ctx.Write(" ");
                    }
                }
            }

            // trim the ending whitespace
            if (!isFirst && ctx.Buffer.Length > 0 && ctx.Buffer[^1] == ' ')
            {
                ctx.Buffer.Length--;
            }
        }

        /// <summary>Dispatches one predicate to the visitor for its condition type.</summary>
        public virtual void VisitCondition(CompileContext ctx, AbstractCondition clause)
        {
            switch (clause)
            {
                case BasicDateCondition date:
                    VisitBasicDateCondition(ctx, date);
                    break;
                case BasicStringCondition str:
                    VisitBasicStringCondition(ctx, str);
                    break;
                case BasicCondition basic:
                    VisitBasicCondition(ctx, basic);
                    break;
                case TwoColumnsCondition two:
                    VisitTwoColumnsCondition(ctx, two);
                    break;
                case BetweenCondition between:
                    VisitBetweenCondition(ctx, between);
                    break;
                case InCondition inCondition:
                    VisitInCondition(ctx, inCondition);
                    break;
                case InQueryCondition inQuery:
                    VisitInQueryCondition(ctx, inQuery);
                    break;
                case NullCondition nullCondition:
                    VisitNullCondition(ctx, nullCondition);
                    break;
                case BooleanCondition booleanCondition:
                    VisitBooleanCondition(ctx, booleanCondition);
                    break;
                case NestedCondition nested:
                    VisitNestedCondition(ctx, nested);
                    break;
                case ExistsCondition exists:
                    VisitExistsCondition(ctx, exists);
                    break;
                case QueryCondition queryCondition:
                    VisitQueryCondition(ctx, queryCondition);
                    break;
                case SubQueryCondition subQuery:
                    VisitSubQueryCondition(ctx, subQuery);
                    break;
                case RawCondition raw:
                    VisitRawCondition(ctx, raw);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(clause), $"Unsupported condition type: {clause.GetType().Name}");
            }
        }

        /// <summary>Writes a raw predicate with dialect-specific identifier delimiters and collects its bindings.</summary>
        protected virtual void VisitRawCondition(CompileContext ctx, RawCondition x)
        {
            ctx.Bindings.AddRange(x.Bindings);
            ctx.Write(WrapIdentifiers(x.Expression));
        }

        /// <summary>Compares a column on the left with a parenthesized SELECT on the right.</summary>
        protected virtual void VisitQueryCondition(CompileContext ctx, QueryCondition x)
        {
            ctx.Write(Wrap(x.Column)).Write(" ").Write(checkOperator(x.Operator)).Write(" (");
            CompileSubQuery(ctx, x.Query);
            ctx.Write(")");
        }

        /// <summary>Compares a parenthesized SELECT on the left with a value on the right.</summary>
        protected virtual void VisitSubQueryCondition(CompileContext ctx, SubQueryCondition x)
        {
            ctx.Write("(");
            CompileSubQuery(ctx, x.Query);
            ctx.Write(") ").Write(checkOperator(x.Operator)).Write(" ").Write(Parameter(ctx, x.Value));
        }

        /// <summary>Writes a column-to-value comparison, optionally negating the whole predicate.</summary>
        protected virtual void VisitBasicCondition(CompileContext ctx, BasicCondition x)
        {
            if (x.IsNot)
            {
                ctx.Write("NOT (");
            }

            ctx.Write(Wrap(x.Column)).Write(" ").Write(checkOperator(x.Operator)).Write(" ").Write(Parameter(ctx, x.Value));

            if (x.IsNot)
            {
                ctx.Write(")");
            }
        }

        /// <summary>Writes a string comparison, adding LIKE wildcards for starts, ends and contains and an optional ESCAPE clause.</summary>
        protected virtual void VisitBasicStringCondition(CompileContext ctx, BasicStringCondition x)
        {
            var column = Wrap(x.Column);


            if (Resolve(ctx, x.Value) is not string value)
            {
                throw new ArgumentException("Expecting a non nullable string");
            }

            var method = x.Operator;

            if (stringOperators.Contains(x.Operator))
            {
                method = "LIKE";

                switch (x.Operator)
                {
                    case "starts":
                        value = $"{value}%";
                        break;
                    case "ends":
                        value = $"%{value}";
                        break;
                    case "contains":
                        value = $"%{value}%";
                        break;
                }
            }

            if (x.IsNot)
            {
                ctx.Write("NOT (");
            }

            if (x.Value is UnsafeLiteral)
            {
                ctx.Write(column).Write(" ").Write(checkOperator(method)).Write(" ").Write(value);
            }
            else
            {
                ctx.Write(column).Write(" ").Write(checkOperator(method)).Write(" ").Write(Parameter(ctx, value));
            }

            if (!string.IsNullOrEmpty(x.EscapeCharacter))
            {
                ctx.Write(" ESCAPE '").Write(x.EscapeCharacter).Write("'");
            }

            if (x.IsNot)
            {
                ctx.Write(")");
            }
        }

        /// <summary>Compares the result of a date or time function on a column with a value.</summary>
        protected virtual void VisitBasicDateCondition(CompileContext ctx, BasicDateCondition x)
        {
            var column = Wrap(x.Column);
            var op = checkOperator(x.Operator);

            if (x.IsNot)
            {
                ctx.Write("NOT (");
            }

            ctx.Write(x.Part.ToUpperInvariant()).Write("(").Write(column).Write(") ").Write(op).Write(" ").Write(Parameter(ctx, x.Value));

            if (x.IsNot)
            {
                ctx.Write(")");
            }
        }

        /// <summary>Writes a nonempty predicate group in parentheses, with optional negation.</summary>
        protected virtual void VisitNestedCondition(CompileContext ctx, NestedCondition x)
        {
            List<AbstractCondition> clauses;

            if (x.Conditions is ConditionGroup group)
            {
                if (!group.HasConditions(EngineCode))
                {
                    return;
                }

                clauses = group.GetConditions(EngineCode);
            }
            else
            {
                if (!(x.Conditions.HasComponent("where", EngineCode) || x.Conditions.HasComponent("having", EngineCode)))
                {
                    return;
                }

                var clause = x.Conditions.HasComponent("where", EngineCode) ? "where" : "having";
                clauses = x.Conditions.GetComponents<AbstractCondition>(clause, EngineCode);
            }

            var startLen = ctx.Buffer.Length;

            if (x.IsNot)
            {
                ctx.Write("NOT ");
            }

            ctx.Write("(");
            var innerStart = ctx.Buffer.Length;

            VisitConditions(ctx, clauses);

            if (ctx.Buffer.Length == innerStart)
            {
                // Nothing was written inside the nested group, roll back
                ctx.Buffer.Length = startLen;
                return;
            }

            ctx.Write(")");
        }

        /// <summary>Compares two quoted column references using a validated operator.</summary>
        protected virtual void VisitTwoColumnsCondition(CompileContext ctx, TwoColumnsCondition clause)
        {
            if (clause.IsNot)
            {
                ctx.Write("NOT ");
            }

            ctx.Write(Wrap(clause.First)).Write(" ").Write(checkOperator(clause.Operator)).Write(" ").Write(Wrap(clause.Second));
        }

        /// <summary>Writes BETWEEN or NOT BETWEEN with lower and upper bounds.</summary>
        protected virtual void VisitBetweenCondition(CompileContext ctx, BetweenCondition item)
        {
            var between = item.IsNot ? "NOT BETWEEN" : "BETWEEN";
            ctx.Write(Wrap(item.Column)).Write(" ").Write(between).Write(" ")
               .Write(Parameter(ctx, item.Lower)).Write(" AND ").Write(Parameter(ctx, item.Higher));
        }

        /// <summary>Tests list membership. An empty list yields false for IN and true for NOT IN.</summary>
        protected virtual void VisitInCondition(CompileContext ctx, InCondition item)
        {
            if (!item.Values.Any())
            {
                ctx.Write(item.IsNot ? "1 = 1 /* NOT IN [empty list] */" : "1 = 0 /* IN [empty list] */");
                return;
            }

            var inOperator = item.IsNot ? " NOT IN (" : " IN (";
            ctx.Write(Wrap(item.Column)).Write(inOperator).Write(Parameterize(ctx, item.Values)).Write(")");
        }

        /// <summary>Writes IN or NOT IN with a SELECT as the source of values.</summary>
        protected virtual void VisitInQueryCondition(CompileContext ctx, InQueryCondition item)
        {
            var inOperator = item.IsNot ? " NOT IN (" : " IN (";
            ctx.Write(Wrap(item.Column)).Write(inOperator);
            CompileSubQuery(ctx, item.Query);
            ctx.Write(")");
        }

        /// <summary>Tests a column with IS NULL or IS NOT NULL.</summary>
        protected virtual void VisitNullCondition(CompileContext ctx, NullCondition item)
        {
            var op = item.IsNot ? "IS NOT NULL" : "IS NULL";
            ctx.Write(Wrap(item.Column)).Write(" ").Write(op);
        }

        /// <summary>Compares a column with the dialect's expression for true or false.</summary>
        protected virtual void VisitBooleanCondition(CompileContext ctx, BooleanCondition item)
        {
            var value = item.Value ? CompileTrue() : CompileFalse();
            var op = item.IsNot ? "!=" : "=";
            ctx.Write(Wrap(item.Column)).Write(" ").Write(op).Write(" ").Write(value);
        }

        /// <summary>Writes EXISTS or NOT EXISTS using a copy of the subquery.</summary>
        protected virtual void VisitExistsCondition(CompileContext ctx, ExistsCondition item)
        {
            var op = item.IsNot ? "NOT EXISTS (" : "EXISTS (";

            var query = item.Query.Clone();
            if (OmitSelectInsideExists)
            {
                query.SelectClauses.Clear();
                query.SelectRaw("1");
            }

            ctx.Write(op);
            CompileSubQuery(ctx, query);
            ctx.Write(")");
        }

        // Backward compatibility wrappers delegating to visitor methods
        /// <summary>Returns one predicate as SQL and adds its bindings without changing the context's SQL buffer.</summary>
        protected virtual string CompileCondition(CompileContext ctx, AbstractCondition clause)
        {
            var temp = new CompileContext(ctx);
            VisitCondition(temp, clause);
            ctx.Bindings.AddRange(temp.Bindings);
            return temp.Buffer.ToString();
        }

        /// <summary>Returns the joined predicates as SQL and adds their bindings without changing the context's SQL buffer.</summary>
        protected virtual string CompileConditions(CompileContext ctx, List<AbstractCondition> conditions)
        {
            var temp = new CompileContext(ctx);
            VisitConditions(temp, conditions);
            ctx.Bindings.AddRange(temp.Bindings);
            return temp.Buffer.ToString();
        }

        /// <summary>Returns SQL for a raw predicate and appends any bindings to the context.</summary>
        protected virtual string CompileRawCondition(CompileContext ctx, RawCondition x) => RunToString(ctx, c => VisitRawCondition(c, x));
        /// <summary>Returns SQL for a column compared with a subquery and appends any bindings to the context.</summary>
        protected virtual string CompileQueryCondition(CompileContext ctx, QueryCondition x) => RunToString(ctx, c => VisitQueryCondition(c, x));
        /// <summary>Returns SQL for a subquery compared with a value and appends any bindings to the context.</summary>
        protected virtual string CompileSubQueryCondition(CompileContext ctx, SubQueryCondition x) => RunToString(ctx, c => VisitSubQueryCondition(c, x));
        /// <summary>Returns SQL for a column compared with a value and appends any bindings to the context.</summary>
        protected virtual string CompileBasicCondition(CompileContext ctx, BasicCondition x) => RunToString(ctx, c => VisitBasicCondition(c, x));
        /// <summary>Returns SQL for a string comparison and appends any bindings to the context.</summary>
        protected virtual string CompileBasicStringCondition(CompileContext ctx, BasicStringCondition x) => RunToString(ctx, c => VisitBasicStringCondition(c, x));
        /// <summary>Returns SQL for a date or time comparison and appends any bindings to the context.</summary>
        protected virtual string CompileBasicDateCondition(CompileContext ctx, BasicDateCondition x) => RunToString(ctx, c => VisitBasicDateCondition(c, x));
        /// <summary>Returns SQL for a nested predicate group and appends any bindings to the context.</summary>
        protected virtual string CompileNestedCondition(CompileContext ctx, NestedCondition x) => RunToString(ctx, c => VisitNestedCondition(c, x));
        /// <summary>Returns SQL for a comparison of two columns and appends any bindings to the context.</summary>
        protected virtual string CompileTwoColumnsCondition(CompileContext ctx, TwoColumnsCondition clause) => RunToString(ctx, c => VisitTwoColumnsCondition(c, clause));
        /// <summary>Returns SQL for a range test and appends any bindings to the context.</summary>
        protected virtual string CompileBetweenCondition(CompileContext ctx, BetweenCondition item) => RunToString(ctx, c => VisitBetweenCondition(c, item));
        /// <summary>Returns SQL for a list membership test and appends any bindings to the context.</summary>
        protected virtual string CompileInCondition(CompileContext ctx, InCondition item) => RunToString(ctx, c => VisitInCondition(c, item));
        /// <summary>Returns SQL for a subquery membership test and appends any bindings to the context.</summary>
        protected virtual string CompileInQueryCondition(CompileContext ctx, InQueryCondition item) => RunToString(ctx, c => VisitInQueryCondition(c, item));
        /// <summary>Returns SQL for a null test and appends any bindings to the context.</summary>
        protected virtual string CompileNullCondition(CompileContext ctx, NullCondition item) => RunToString(ctx, c => VisitNullCondition(c, item));
        /// <summary>Returns SQL for a Boolean comparison and appends any bindings to the context.</summary>
        protected virtual string CompileBooleanCondition(CompileContext ctx, BooleanCondition item) => RunToString(ctx, c => VisitBooleanCondition(c, item));
        /// <summary>Returns SQL for an existence test and appends any bindings to the context.</summary>
        protected virtual string CompileExistsCondition(CompileContext ctx, ExistsCondition item) => RunToString(ctx, c => VisitExistsCondition(c, item));

        private static string RunToString(CompileContext ctx, Action<CompileContext> action)
        {
            var temp = new CompileContext(ctx);
            action(temp);
            ctx.Bindings.AddRange(temp.Bindings);
            return temp.Buffer.ToString();
        }
    }
}
