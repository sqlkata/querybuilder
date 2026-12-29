using System.Collections.Generic;
using System.Linq;

namespace SqlKata.Compilers
{
    /// <summary>Collects common table expressions for one engine, visiting each alias once.</summary>
    public class CteFinder
    {
        private readonly Query query;
        private readonly string engineCode;
        private HashSet<string> namesOfPreviousCtes;
        private List<AbstractFrom> orderedCteList;

        /// <summary>Starts a search at the supplied query for clauses applicable to the given engine.</summary>
        public CteFinder(Query query, string engineCode)
        {
            this.query = query;
            this.engineCode = engineCode;
        }

        /// <summary>Returns the cached list after the first search, with nested expressions before their enclosing queries.</summary>
        public List<AbstractFrom> Find()
        {
            if (null != orderedCteList)
                return orderedCteList;

            namesOfPreviousCtes = new HashSet<string>();

            orderedCteList = findInternal(query);

            namesOfPreviousCtes.Clear();
            namesOfPreviousCtes = null;

            return orderedCteList;
        }

        private List<AbstractFrom> findInternal(Query queryToSearch)
        {
            var cteList = queryToSearch.CteClauses.ForEngine(engineCode).ToList();

            var resultList = new List<AbstractFrom>();

            foreach (var cte in cteList)
            {
                if (namesOfPreviousCtes.Contains(cte.Alias))
                    continue;

                namesOfPreviousCtes.Add(cte.Alias);
                resultList.Add(cte);

                if (cte is QueryFromClause queryFromClause)
                {
                    resultList.InsertRange(0, findInternal(queryFromClause.Query));
                }
            }

            return resultList;
        }
    }
}
