using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using SantaLP.Models;

namespace SantaLP.Output
{
    internal class BranchAndBoundOutputWriter
    {
        public void Write(string filePath, LinearProgram model, BranchAndBoundResult result)
        {
            StringBuilder output = new();

            output.AppendLine("==========================================================================");
            output.AppendLine("     BRANCH AND BOUND SIMPLEX OUTPUT     ");
            output.AppendLine("==========================================================================");
            output.AppendLine();
            output.AppendLine($"Problem Type: {model.ObjectiveFunction.Type}");
            output.AppendLine($"Number of Variables: {model.NumberOfVariables}");
            output.AppendLine($"Number of Constraints: {model.NumberOfConstraints}");

            //ROOT CANONICAL FORM

            if (result.CanonicalForm != null)
            {
                output.AppendLine();
                WriteCanonicalForm(output, result.CanonicalForm);
            }

            //EVERY NODE(SUB-PROBLEM)

            output.AppendLine();
            output.AppendLine("==========================================================================");
            output.AppendLine("     BRANCH AND BOUND TREE - ALL NODES     ");
            output.AppendLine("==========================================================================");

            foreach (BranchAndBoundNode node in result.Nodes)
            {
                WriteNode(output, node);
            }

            //FINAL RESULT: BEST CANDIDATE
            output.AppendLine();
            output.AppendLine("==========================================================================");
            output.AppendLine("     RESULT     ");
            output.AppendLine("==========================================================================");

            if (result.IsInfeasible)
            {
                output.AppendLine("Model is INFEASIBLE!!!");
                output.AppendLine(result.Message);
            }
            else if (result.IsUnbounded)
            {
                output.AppendLine("Model Is UNBOUNDED!!!!");
            }
            else if (result.IsOptimal && result.BestNode != null)
            {
                output.AppendLine(
                    $"Best Candidate: Node {result.BestNode.Id} " +
                    $"({BuildPath(result, result.BestNode)})");
                output.AppendLine();

                foreach (var variable in result.VariableValues)
                {
                    output.AppendLine($"{variable.Key} = {variable.Value:F3}");
                }

                output.AppendLine();
                output.AppendLine($"Objective Value = {result.ObjectiveValue:F3}");
            }
            else
            {
                output.AppendLine(result.Message);
            }

            File.WriteAllText(filePath, output.ToString());
        }

        //A NODE WITH ITS HEQADER AND TABLEAU, INCLUDING ITERATIONS AND OUTCOME

        private void WriteNode(StringBuilder output, BranchAndBoundNode node)
        {
            output.AppendLine();
            output.AppendLine("--------------------------------------------------");

            string parentLabel = node.ParentId.HasValue? $"Parent: Node {node.ParentId.Value}" : "Parent: None (Root)";

            output.AppendLine($"NODE {node.Id} | {parentLabel} | " +
                $"Depth: {node.Depth}");

            output.AppendLine($"Branch Condition: {node.BranchDescription}");
            output.AppendLine("---------------------------------------------------");

            if (node.Solution == null)
            {
                output.AppendLine("(Node was never solved.)");
                return;
            }

            //every tableau iteration Primal Simplex produced while sovling the node's LP relaxation

            for (int i = 0 i < node.Solution.Iterations.Count; i++)
            {
                Tableau tableau = node.Solution.Iterations[i];
                string label = node.Solution.IterationLabels[i];

                output.AppendLine();
                output.AppendLine(label);

                output.Append("BV\t");

                foreach (string column in tableau.ColumnNames)
                {
                    output.Append($"{column}\t");
                }

                output.AppendLine("RHS") ;

                int variableColumns = tableau.ColumnNames.Count;
                int objectiveRow = tableau.Values.GetLength(0) - 1;

                for (int row = 0; row < variableColumns; row++)
                {
                    output.Append($"{tableau.BasicVariables[row]}\t");

                    for (int column = 0;
                         column < variableColumns;
                         column++)
                    {
                        output.Append(
                            $"{tableau.Values[row, column]:F3}\t");
                    }

                    output.AppendLine($"{tableau.Values[row, variableColumns]:F3}");
                }

                output.Append("OBJ\t");

                for (int column = 0;
                     column < variableColumns;
                     column++)
                {
                    output.Append(
                        $"{tableau.Values[objectiveRow, column]:F3}\t");
                }

                output.AppendLine($"{tableau.Values[objectiveRow, variableColumns]:F3}");

            }

            // This node's own outcome (why it stopped being explored).
            output.AppendLine();

            switch (node.Status)
            {
                case BranchAndBoundNodeStatus.FathomedInfeasible:
                    output.AppendLine(
                        "Node outcome: INFEASIBLE - fathomed.");
                    break;

                case BranchAndBoundNodeStatus.FathomedUnbounded:
                    output.AppendLine(
                        "Node outcome: UNBOUNDED - fathomed.");
                    break;

                case BranchAndBoundNodeStatus.FathomedByBound:
                    output.AppendLine(
                        "Node outcome: FATHOMED - relaxed objective " +
                        $"{node.Solution.ObjectiveValue:F3} cannot " +
                        "improve on the current best candidate.");
                    break;

                case BranchAndBoundNodeStatus.FathomedByInteger:
                    output.AppendLine(
                        "Node outcome: INTEGER-FEASIBLE CANDIDATE. " +
                        $"Objective = {node.Solution.ObjectiveValue:F3}");
                    break;

                case BranchAndBoundNodeStatus.Branched:
                    output.AppendLine(
                        "Node outcome: FRACTIONAL - branched into " +
                        "two child sub-problems.");
                    break;
            }

        }

        private string BuildPath(
            BranchAndBoundResult result,
            BranchAndBoundNode node)
        {
            List<string> steps = new();
            BranchAndBoundNode? current = node;

            Dictionary<int, BranchAndBoundNode> byId =
                result.Nodes.ToDictionary(n => n.Id);

            while (current != null)
            {
                steps.Insert(0, current.BranchDescription);

                current = current.ParentId.HasValue
                    ? byId[current.ParentId.Value]
                    : null;
            }

            return string.Join(" -> ", steps);
        }

        //CANONICAL FORM

        private void WriteCanonicalForm(
            StringBuilder output,
            CanonicalForm canonical)
        {
            output.AppendLine(
                "==============================================");
            output.AppendLine(
                "           ROOT CANONICAL FORM");
            output.AppendLine(
                "==============================================");
            output.AppendLine();

            output.Append("Variable\t");

            foreach (string variable in canonical.VariableNames)
            {
                output.Append($"{variable}\t");
            }

            output.AppendLine("RHS");

            output.Append("Objective\t");

            foreach (double coefficient
                     in canonical.ObjectiveCoefficients)
            {
                output.Append($"{coefficient:F3}\t");
            }

            output.AppendLine("-");

            for (int i = 0;
                 i < canonical.ConstraintCoefficients.Count;
                 i++)
            {
                string basicVariable =
                    canonical.BasicVariables.Count > i
                        ? canonical.BasicVariables[i]
                        : $"C{i + 1}";

                output.Append($"{basicVariable}\t\t");

                foreach (double coefficient
                         in canonical.ConstraintCoefficients[i])
                {
                    output.Append($"{coefficient:F3}\t");
                }

                output.AppendLine(
                    $"{canonical.RightHandSides[i]:F3}");
            }

            output.AppendLine();

            output.AppendLine("Basic Variables:");
            output.AppendLine(
                string.Join(", ", canonical.BasicVariables));

            output.AppendLine();

            if (canonical.ArtificialVariables.Count > 0)
            {
                output.AppendLine("Artificial Variables:");
                output.AppendLine(
                    string.Join(", ", canonical.ArtificialVariables));
            }
            else
            {
                output.AppendLine("Artificial Variables: None");
            }
        }

    }
}
