using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SantaLP.Models
{
    //Everything we need to return from the branch and bound algorithm, including the best solution found, the best objective value, and the list of nodes explored
    internal class BranchAndBoundResult
    {
        public bool IsOptimal { get; set; }
        //true only if all branches were fathomed as infeasible
        public bool IsInfeasible { get; set; }
        //true only if the ROOT relaxation was unbounded, or if a branch was fathomed as unbounded
        public bool IsUnbounded { get; set; }
        
        public string Message { get; set; } = string.Empty;
        
        public CanonicalForm? CanonicalForm { get; set; }
        //Full table of iterations of all sub-problems solved, including the root problem and all branches
        public List<BranchAndBoundNode> Nodes { get; set; } = new();
        //Node that produced the best integer-feasible solution, if any
        public BranchAndBoundNode? BestNode { get; set; }

        public Dictionary<string, double> VariableValues { get; set; } = new();
        public double ObjectiveValue { get; set; }
    }
}
