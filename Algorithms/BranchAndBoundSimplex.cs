using SantaLP.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SantaLP.Algorithms
{
    internal class BranchAndBoundSimplex
    {
        private const double IntegerTolerance = 0.000001;
        private int _nextNodeId;
        public BranchAndBoundResult Solve(LinearProgram model)
        {
            if (model == null)
            {
                throw new ArgumentNullException(nameof(model));
            }

            BranchAndBoundResult result = new BranchAndBoundResult();
            PrimalSimplex simplex = new PrimalSimplex();

            _nextNodeId = 0;

            BranchAndBoundNode root = new BranchAndBoundNode
            {
                Id = _nextNodeId++,
                ParentId = null,
                Depth = 0,
                BranchDescription = "Root",
                Model = model,
            };

            Stack<BranchAndBoundNode> pending = new();
            pending.Push(root);

            BranchAndBoundNode? bestNode = null;

            while (pending.Count > 0)
            {
                BranchAndBoundNode node = pending.Pop();

                //STEP 1: Solve the LP relaxation of the current node

                node.Solution = simplex.Solve(node.Model);
                result.Nodes.Add(node);


                if (result.CanonicalForm == null && node.Solution.CanonicalForm != null)
                {
                    result.CanonicalForm = node.Solution?.CanonicalForm;
                }

                //STEP 2:FATHOM CASE 1 - INFEASIBLE

                if (node.Solution.IsInfeasible)
                {
                    node.Status = BranchAndBoundNodeStatus.FathomedInfeasible;
                    continue;
                }

                //STEP 3: FATHOM CASE 2 - UNBOUNDED

                if (node.Solution.IsUnbounded)
                {
                    node.Status = BranchAndBoundNodeStatus.FathomedUnbounded;
                    if (node.ParentId == null)
                    {
                        result.IsUnbounded = true;
                        result.Message = "Programming model is unbounded";
                        return result;
                    }

                    continue;
                }

                //STEP 4: FATHOM CASE 3 - CANNOT IMPROVE BEST KNOWN SOLUTION

                if (bestNode != null && !IsStrictlyBetter(node.Solution.ObjectiveValue, bestNode.Solution!.ObjectiveValue, model.ObjectiveFunction.Type))
                {
                    node.Status = BranchAndBoundNodeStatus.FathomedByBound;
                    continue;
                }

                //STEP 5: LOOK FOR INTEGER/BINARY VIOLATIONS

                BranchingChoice? choice = FindBranchingVariable(model, node.Solution);

                if (choice == null)
                {
                    node.Status = BranchAndBoundNodeStatus.FathomedByInteger;

                    if (bestNode == null || IsStrictlyBetter(node.Solution.ObjectiveValue, bestNode.Solution!.ObjectiveValue, model.ObjectiveFunction.Type))
                    {
                        bestNode = node;
                    }
                    continue;
                }

                //STEP 6: BRANCHING - CREATE CHILD NODES

                node.Status = BranchAndBoundNodeStatus.Branched;

                BranchAndBoundNode lowerChild = CreateChildNode(node, choice.VariableIndex, ConstraintRelation.LessThanOrEqual, choice.LowerBranchBound);

                BranchAndBoundNode upperChild = CreateChildNode(node, choice.VariableIndex, ConstraintRelation.GreaterThanOrEqual, choice.UpperBranchBound);

                pending.Push(upperChild);
                pending.Push(lowerChild);
            }
        

                //STEP 7: REPORTING FINAL SOLUTION

                if (bestNode == null)
                {
                    result.IsInfeasible = true;
                    result.Message =
                        "No integer-feasible solution found,Programming model is infeasible";
                    return result;
                }


                result.BestNode = bestNode;
                result.IsOptimal = true;
                result.Message = "Optimal solution found";
                result.ObjectiveValue = bestNode.Solution!.ObjectiveValue;
                result.VariableValues = new Dictionary<string, double>(bestNode.Solution.VariableValues);

                return result;
        }

        //DECIDING WHETHER A NODE IS WORTH BRANCHING ON

        private BranchingChoice? FindBranchingVariable(
            LinearProgram model, Solution solution)
        {
            for (int i = 0; i < model.Variables.Count; i++)
            {
                DecisionVariable variable = model.Variables[i];

                if (!variable.IsInteger)
                {
                    //never branch on non-integer variables
                    continue;
                }

                string key = $"x{i + 1}";

                double value = solution.VariableValues.TryGetValue(key, out double v) ? v : 0.0;

                if (variable.IsBinary)
                {
                    bool IsZero = Math.Abs(value) < IntegerTolerance;
                    bool IsOne = Math.Abs(value - 1.0) < IntegerTolerance;

                    if (IsZero || IsOne)
                    {
                        continue;
                    }

                    return new BranchingChoice
                    {
                        VariableIndex = i,
                        LowerBranchBound = 0.0,
                        UpperBranchBound = 1.0
                    };
                }

                double nearestWhole = Math.Round(value);

                if (Math.Abs(value-nearestWhole) < IntegerTolerance)
                {
                    continue;
                }

                return new BranchingChoice
                {
                    VariableIndex = i,
                    LowerBranchBound = Math.Floor(value),
                    UpperBranchBound = Math.Ceiling(value)
                };
            }

            return null;
        }

        //BUILD ONE CHILD NODE: SAME AS PARENT NODE

        private BranchAndBoundNode CreateChildNode(BranchAndBoundNode parent, int variableIndex, ConstraintRelation relation, double bound)
        {
            LinearProgram childModel = new LinearProgram
            {
                ObjectiveFunction = parent.Model.ObjectiveFunction,
                Variables = parent.Model.Variables,
                Constraints = new List<Constraint>(parent.Model.Constraints)
            };

            double[] coefficients = new double[parent.Model.Variables.Count];
            coefficients[variableIndex] = 1.0;

            childModel.Constraints.Add(new Constraint
            {
                Coefficients = coefficients.ToList(),
                Relation = relation,
                RightHandSide = bound
            });

            string symbol = relation == ConstraintRelation.LessThanOrEqual ? "<=" : ">=";

            return new BranchAndBoundNode
            {
                Id = _nextNodeId++,
                ParentId = parent.Id,
                Depth = parent.Depth + 1,
                Model = childModel,
                BranchDescription = $"x{variableIndex + 1} {symbol} {bound:F3}"
            };
        }

        //CHECKING IF CANDIDATE IS STRICTLY THE BETTER OBJECTIVE(OPTION)

        private bool IsStrictlyBetter(double candidate, double incumbent, OptimizationType type)
        {
            return type == OptimizationType.Maximize?candidate > incumbent + IntegerTolerance : candidate < incumbent - IntegerTolerance;
        }

        private class BranchingChoice
        {
            public int VariableIndex { get; set; }
            public double LowerBranchBound { get; set; }
            public double UpperBranchBound { get; set; }
        }
    }
}
