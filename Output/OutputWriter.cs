using System.Text;
using SantaLP.Models;

namespace SantaLP.Output
{
    public class OutputWriter
    {
        public void WriteSolution(
            string filePath,
            LinearProgram model,
            Solution solution)
        {
            StringBuilder output = new StringBuilder();

            output.AppendLine("======================================");
            output.AppendLine("          SantaLP Solver Output");
            output.AppendLine("======================================");
            output.AppendLine();

            output.AppendLine(
                $"Problem Type: {model.ObjectiveFunction.Type}");

            output.AppendLine(
                $"Number of Variables: {model.NumberOfVariables}");

            output.AppendLine(
                $"Number of Constraints: {model.NumberOfConstraints}");

            output.AppendLine();

            // ---------------------------------------
            // CANONICAL FORM
            // ---------------------------------------

            if (solution.CanonicalForm != null)
            {
                WriteCanonicalForm(
                    output,
                    solution.CanonicalForm);
            }

            // ---------------------------------------
            // SIMPLEX TABLEAU ITERATIONS
            // ---------------------------------------

            output.AppendLine();
            output.AppendLine("======================================");
            output.AppendLine("       SIMPLEX TABLEAU ITERATIONS");
            output.AppendLine("======================================");

            for (int iteration = 0;
                 iteration < solution.Iterations.Count;
                 iteration++)
            {
                Tableau tableau =
                    solution.Iterations[iteration];

                string label =
                    solution.IterationLabels[iteration];

                output.AppendLine();
                output.AppendLine(label);

                output.Append("BV\t");

                foreach (string column
                         in tableau.ColumnNames)
                {
                    output.Append($"{column}\t");
                }

                output.AppendLine("RHS");

                int constraintRows =
                    tableau.Values.GetLength(0) - 1;

                int variableColumns =
                    tableau.ColumnNames.Count;

                for (int row = 0;
                     row < constraintRows;
                     row++)
                {
                    output.Append(
                        $"{tableau.BasicVariables[row]}\t");

                    for (int column = 0;
                         column < variableColumns;
                         column++)
                    {
                        output.Append(
                            $"{tableau.Values[row, column]:F3}\t");
                    }

                    output.AppendLine(
                        $"{tableau.Values[row, variableColumns]:F3}");
                }

                int objectiveRow =
                    tableau.Values.GetLength(0) - 1;

                output.Append("OBJ\t");

                for (int column = 0;
                     column < variableColumns;
                     column++)
                {
                    output.Append(
                        $"{tableau.Values[objectiveRow, column]:F3}\t");
                }

                output.AppendLine(
                    $"{tableau.Values[objectiveRow, variableColumns]:F3}");
            }

            // ---------------------------------------
            // FINAL RESULT
            // ---------------------------------------

            output.AppendLine();
            output.AppendLine("======================================");
            output.AppendLine("                RESULT");
            output.AppendLine("======================================");

            if (solution.IsInfeasible)
            {
                output.AppendLine(
                    "Model is INFEASIBLE.");
            }
            else if (solution.IsUnbounded)
            {
                output.AppendLine(
                    "Model is UNBOUNDED.");
            }
            else if (solution.IsOptimal)
            {
                output.AppendLine(
                    "Optimal solution found.");

                output.AppendLine();

                foreach (var variable
                         in solution.VariableValues)
                {
                    output.AppendLine(
                        $"{variable.Key} = " +
                        $"{variable.Value:F3}");
                }

                output.AppendLine();

                output.AppendLine(
                    $"Objective Value = " +
                    $"{solution.ObjectiveValue:F3}");
            }
            else
            {
                output.AppendLine(
                    solution.Message);
            }

            File.WriteAllText(
                filePath,
                output.ToString());
        }

        private void WriteCanonicalForm(
            StringBuilder output,
            CanonicalForm canonical)
        {
            output.AppendLine("======================================");
            output.AppendLine("           CANONICAL FORM");
            output.AppendLine("======================================");
            output.AppendLine();

            output.Append("Variable\t");

            foreach (string variable
                     in canonical.VariableNames)
            {
                output.Append(
                    $"{variable}\t");
            }

            output.AppendLine("RHS");

            output.Append("Objective\t");

            foreach (double coefficient
                     in canonical.ObjectiveCoefficients)
            {
                output.Append(
                    $"{coefficient:F3}\t");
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

                output.Append(
                    $"{basicVariable}\t\t");

                foreach (double coefficient
                         in canonical.ConstraintCoefficients[i])
                {
                    output.Append(
                        $"{coefficient:F3}\t");
                }

                output.AppendLine(
                    $"{canonical.RightHandSides[i]:F3}");
            }

            output.AppendLine();

            output.AppendLine(
                "Basic Variables:");

            output.AppendLine(
                string.Join(
                    ", ",
                    canonical.BasicVariables));

            output.AppendLine();

            if (canonical.ArtificialVariables.Count > 0)
            {
                output.AppendLine(
                    "Artificial Variables:");

                output.AppendLine(
                    string.Join(
                        ", ",
                        canonical.ArtificialVariables));
            }
            else
            {
                output.AppendLine(
                    "Artificial Variables: None");
            }
        }
    }
}