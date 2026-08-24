using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SantaLP.Models
{
    public class BranchAndBoundNode
    {
        //unique id, assigned in order of node creation
        public int Id { get; set; }
        //id of node that branched to create this node, null if this is the root node
        public int? ParentId { get; set; }
        //how deep in the tree the node is, root node has depth 0

        public int Depth { get; set; }
        //description of the branch that created this node, e.g. "x1 <= 3"
        public string BranchDescription { get; set; }
        //the linear program that represents the relaxation of this node
        public LinearProgram Model { get; set; } = null!;
        //the solution to the linear program relaxation, if it has been solved
        public Solution? Solution { get; set; }
        //the status of the node, e.g. whether it has been solved, fathomed, or branched
        public BranchAndBoundNodeStatus Status { get; set; } = BranchAndBoundNodeStatus.Pending;
    }

    public enum BranchAndBoundNodeStatus
    {
        Pending,                    //not solved yet
        FathomedUnbounded,          // LP relaxation has no feasible region
        FathomedInfeasible,         //LP relaxation is unbounded
        FathomedByBound,            //relaxation can't beat current best candidate
        FathomedByInteger,          //relaxation is feasible and integer, so we have a candidate solution
        Branched                    //relaxation is fractional
    }
}
