using SantaLP.Algorithms;
using SantaLP.Input;
using SantaLP.Models;
using SantaLP.Output;

namespace SantaLP
{
    internal class Program
    {
        static void Main(string[] args)
        {
            bool running = true;

            while (running)
            {
                Console.Clear();

                Console.WriteLine("========================================");
                Console.WriteLine("             SantaLP Solver");
                Console.WriteLine("========================================");
                Console.WriteLine();
                Console.WriteLine("1. Solve using Primal Simplex");
                Console.WriteLine("4. Solve using Branch and Bound Simplex");
                Console.WriteLine("0. Exit");
                Console.WriteLine();
                Console.Write("Select an option: ");

                string? choice = Console.ReadLine();

                switch (choice)
                {
                    case "1":
                        RunPrimalSimplex();
                        break;

                    case "4":
                        RunBranchAndBoundSimplex();
                        break;

                    case "0":
                        running = false;
                        break;

                    default:
                        Console.WriteLine();
                        Console.WriteLine("Invalid option.");
                        Console.WriteLine("Press any key to continue...");
                        Console.ReadKey();
                        break;
                }
            }
        }

        private static void RunPrimalSimplex()
        {
            Console.Clear();

            Console.WriteLine("========================================");
            Console.WriteLine("            PRIMAL SIMPLEX");
            Console.WriteLine("========================================");
            Console.WriteLine();

            Console.Write(
                "Enter input file path or press ENTER to use input.txt: ");

            string? enteredPath = Console.ReadLine();

            string inputPath =
                string.IsNullOrWhiteSpace(enteredPath)
                    ? "input.txt"
                    : enteredPath.Trim().Trim('"');

            try
            {
                // ------------------------------------
                // READ INPUT FILE
                // ------------------------------------

                InputParser parser = new InputParser();

                LinearProgram model =
                    parser.ParseFile(inputPath);

                Console.WriteLine();
                Console.WriteLine(
                    "Input file loaded successfully!");

                Console.WriteLine(
                    $"Problem Type: {model.ObjectiveFunction.Type}");

                Console.WriteLine(
                    $"Number of Variables: {model.NumberOfVariables}");

                Console.WriteLine(
                    $"Number of Constraints: {model.NumberOfConstraints}");

                // ------------------------------------
                // SOLVE
                // ------------------------------------

                PrimalSimplex solver =
                    new PrimalSimplex();

                Solution solution =
                    solver.Solve(model);

                // ------------------------------------
                // DISPLAY CANONICAL FORM
                // ------------------------------------

                if (solution.CanonicalForm != null)
                {
                    DisplayCanonicalForm(
                        solution.CanonicalForm);
                }

                // ------------------------------------
                // DISPLAY TABLEAUS
                // ------------------------------------

                DisplayIterations(solution);

                // ------------------------------------
                // DISPLAY RESULT
                // ------------------------------------

                DisplayResult(solution);

                // ------------------------------------
                // EXPORT OUTPUT FILE
                // ------------------------------------

                string fullInputPath =
                    Path.GetFullPath(inputPath);

                string? folder =
                    Path.GetDirectoryName(fullInputPath);

                string outputPath =
                    Path.Combine(
                        folder ?? Directory.GetCurrentDirectory(),
                        "output.txt");

                OutputWriter writer =
                    new OutputWriter();

                writer.WriteSolution(
                    outputPath,
                    model,
                    solution);

                Console.WriteLine();
                Console.WriteLine(
                    "Results exported successfully.");

                Console.WriteLine(
                    $"Output file: {outputPath}");
            }
            catch (Exception ex)
            {
                Console.WriteLine();
                Console.WriteLine("ERROR:");
                Console.WriteLine(ex.Message);
            }

            Console.WriteLine();
            Console.WriteLine(
                "Press any key to return to the menu...");

            Console.ReadKey();
        }

        private static void DisplayCanonicalForm(
            CanonicalForm canonical)
        {
            Console.WriteLine();
            Console.WriteLine(
                "========================================");

            Console.WriteLine(
                "            CANONICAL FORM");

            Console.WriteLine(
                "========================================");

            Console.WriteLine();

            Console.Write("BV\t");

            foreach (string variable
                     in canonical.VariableNames)
            {
                Console.Write(
                    $"{variable}\t");
            }

            Console.WriteLine("RHS");

            for (int i = 0;
                 i < canonical.ConstraintCoefficients.Count;
                 i++)
            {
                string basicVariable =
                    canonical.BasicVariables.Count > i
                        ? canonical.BasicVariables[i]
                        : $"C{i + 1}";

                Console.Write(
                    $"{basicVariable}\t");

                foreach (double coefficient
                         in canonical.ConstraintCoefficients[i])
                {
                    Console.Write(
                        $"{coefficient:F3}\t");
                }

                Console.WriteLine(
                    $"{canonical.RightHandSides[i]:F3}");
            }

            Console.WriteLine();

            Console.Write("Objective\t");

            foreach (double coefficient
                     in canonical.ObjectiveCoefficients)
            {
                Console.Write(
                    $"{coefficient:F3}\t");
            }

            Console.WriteLine();
        }

        private static void DisplayIterations(
            Solution solution)
        {
            Console.WriteLine();
            Console.WriteLine(
                "========================================");

            Console.WriteLine(
                "       SIMPLEX TABLEAU ITERATIONS");

            Console.WriteLine(
                "========================================");

            for (int iteration = 0;
                 iteration < solution.Iterations.Count;
                 iteration++)
            {
                Tableau tableau =
                    solution.Iterations[iteration];

                string label =
                    solution.IterationLabels[iteration];

                Console.WriteLine();
                Console.WriteLine(label);

                Console.Write("BV\t");

                foreach (string column
                         in tableau.ColumnNames)
                {
                    Console.Write(
                        $"{column}\t");
                }

                Console.WriteLine("RHS");

                int constraintRows =
                    tableau.Values.GetLength(0) - 1;

                int variableColumns =
                    tableau.ColumnNames.Count;

                for (int row = 0;
                     row < constraintRows;
                     row++)
                {
                    Console.Write(
                        $"{tableau.BasicVariables[row]}\t");

                    for (int column = 0;
                         column < variableColumns;
                         column++)
                    {
                        Console.Write(
                            $"{tableau.Values[row, column]:F3}\t");
                    }

                    Console.WriteLine(
                        $"{tableau.Values[row, variableColumns]:F3}");
                }

                int objectiveRow =
                    tableau.Values.GetLength(0) - 1;

                Console.Write("OBJ\t");

                for (int column = 0;
                     column < variableColumns;
                     column++)
                {
                    Console.Write(
                        $"{tableau.Values[objectiveRow, column]:F3}\t");
                }

                Console.WriteLine(
                    $"{tableau.Values[objectiveRow, variableColumns]:F3}");
            }
        }

        private static void DisplayResult(
            Solution solution)
        {
            Console.WriteLine();
            Console.WriteLine(
                "========================================");

            Console.WriteLine(
                "                RESULT");

            Console.WriteLine(
                "========================================");

            if (solution.IsInfeasible)
            {
                Console.WriteLine(
                    "Model is INFEASIBLE.");

                return;
            }

            if (solution.IsUnbounded)
            {
                Console.WriteLine(
                    "Model is UNBOUNDED.");

                return;
            }

            if (!solution.IsOptimal)
            {
                Console.WriteLine(
                    solution.Message);

                return;
            }

            Console.WriteLine(
                "Optimal solution found.");

            Console.WriteLine();

            foreach (var variable
                     in solution.VariableValues)
            {
                Console.WriteLine(
                    $"{variable.Key} = " +
                    $"{variable.Value:F3}");
            }

            Console.WriteLine();

            Console.WriteLine(
                $"Objective Value = " +
                $"{solution.ObjectiveValue:F3}");
        }

        private static void RunBranchAndBoundSimplex()
        {
            Console.Clear();

            Console.WriteLine("========================================");
            Console.WriteLine("        BRANCH & BOUND SIMPLEX");
            Console.WriteLine("========================================");
            Console.WriteLine();

            Console.Write(
                "Enter input file path or press ENTER to use input.txt: ");

            string? enteredPath = Console.ReadLine();

            string inputPath =
                string.IsNullOrWhiteSpace(enteredPath)
                    ? "input.txt"
                    : enteredPath.Trim().Trim('"');

            try
            {
                InputParser parser = new InputParser();

                LinearProgram model =
                    parser.ParseFile(inputPath);

                Console.WriteLine();
                Console.WriteLine("Input file loaded successfully!");

                Console.WriteLine(
                    $"Problem Type: {model.ObjectiveFunction.Type}");

                Console.WriteLine(
                    $"Number of Variables: {model.NumberOfVariables}");

                Console.WriteLine(
                    $"Number of Constraints: {model.NumberOfConstraints}");

                BranchAndBoundSimplex solver =
                    new BranchAndBoundSimplex();

                BranchAndBoundResult result =
                    solver.Solve(model);

                if (result.CanonicalForm != null)
                {
                    DisplayCanonicalForm(result.CanonicalForm);
                }

                DisplayBranchAndBoundNodes(result);

                DisplayBranchAndBoundResult(result);

                string fullInputPath =
                    Path.GetFullPath(inputPath);

                string? folder =
                    Path.GetDirectoryName(fullInputPath);

                string outputPath =
                    Path.Combine(
                        folder ?? Directory.GetCurrentDirectory(),
                        "output_branch_and_bound.txt");

                BranchAndBoundOutputWriter writer =
                    new BranchAndBoundOutputWriter();

                writer.Write(outputPath, model, result);

                Console.WriteLine();
                Console.WriteLine("Results exported successfully.");
                Console.WriteLine($"Output file: {outputPath}");
            }
            catch (Exception ex)
            {
                Console.WriteLine();
                Console.WriteLine("ERROR:");
                Console.WriteLine(ex.Message);
            }

            Console.WriteLine();
            Console.WriteLine("Press any key to return to the menu...");
            Console.ReadKey();
        }

        private static void DisplayBranchAndBoundNodes(
    BranchAndBoundResult result)
        {
            Console.WriteLine();
            Console.WriteLine("========================================");
            Console.WriteLine(" BRANCH & BOUND TREE - ALL SUB-PROBLEMS");
            Console.WriteLine("========================================");

            foreach (BranchAndBoundNode node in result.Nodes)
            {
                string indent = new string(' ', node.Depth * 2);

                string parentLabel =
                    node.ParentId.HasValue
                        ? $"Parent: Node {node.ParentId.Value}"
                        : "Parent: None (Root)";

                Console.WriteLine();
                Console.WriteLine(
                    $"{indent}NODE {node.Id}  |  {parentLabel}  |  " +
                    $"{node.BranchDescription}");

                if (node.Solution == null)
                {
                    Console.WriteLine($"{indent}(not solved)");
                    continue;
                }

                for (int i = 0; i < node.Solution.Iterations.Count; i++)
                {
                    Tableau tableau = node.Solution.Iterations[i];

                    Console.WriteLine();
                    Console.WriteLine(
                        $"{indent}{node.Solution.IterationLabels[i]}");

                    Console.Write($"{indent}BV\t");

                    foreach (string column in tableau.ColumnNames)
                    {
                        Console.Write($"{column}\t");
                    }

                    Console.WriteLine("RHS");

                    int constraintRows = tableau.Values.GetLength(0) - 1;
                    int variableColumns = tableau.ColumnNames.Count;

                    for (int row = 0; row < constraintRows; row++)
                    {
                        Console.Write($"{indent}{tableau.BasicVariables[row]}\t");

                        for (int column = 0; column < variableColumns; column++)
                        {
                            Console.Write($"{tableau.Values[row, column]:F3}\t");
                        }

                        Console.WriteLine(
                            $"{tableau.Values[row, variableColumns]:F3}");
                    }

                    int objectiveRow = tableau.Values.GetLength(0) - 1;

                    Console.Write($"{indent}OBJ\t");

                    for (int column = 0; column < variableColumns; column++)
                    {
                        Console.Write($"{tableau.Values[objectiveRow, column]:F3}\t");
                    }

                    Console.WriteLine(
                        $"{tableau.Values[objectiveRow, variableColumns]:F3}");
                }

                Console.WriteLine();

                switch (node.Status)
                {
                    case BranchAndBoundNodeStatus.FathomedInfeasible:
                        Console.WriteLine($"{indent}-> Fathomed: INFEASIBLE.");
                        break;

                    case BranchAndBoundNodeStatus.FathomedUnbounded:
                        Console.WriteLine($"{indent}-> Fathomed: UNBOUNDED.");
                        break;

                    case BranchAndBoundNodeStatus.FathomedByBound:
                        Console.WriteLine(
                            $"{indent}-> Fathomed: cannot improve on the " +
                            "current best candidate (relaxed objective = " +
                            $"{node.Solution.ObjectiveValue:F3}).");
                        break;

                    case BranchAndBoundNodeStatus.FathomedByInteger:
                        Console.WriteLine(
                            $"{indent}-> Integer-feasible candidate. " +
                            $"Objective = {node.Solution.ObjectiveValue:F3}");
                        break;

                    case BranchAndBoundNodeStatus.Branched:
                        Console.WriteLine(
                            $"{indent}-> Fractional. Branching into two " +
                            "sub-problems.");
                        break;
                }
            }
        }

        private static void DisplayBranchAndBoundResult(
        BranchAndBoundResult result)
        {
            Console.WriteLine();
            Console.WriteLine("==============================================");
            Console.WriteLine(" RESULT");
            Console.WriteLine("==============================================");

            if (result.IsInfeasible)
            {
                Console.WriteLine(
                "Model is INFEASIBLE.");
                return;
            }

            if (result.IsUnbounded)
            {
                Console.WriteLine(
                "Model is UNBOUNDED.");
                return;
            }

            if (!result.IsOptimal || result.BestNode == null)
            {
                Console.WriteLine(
                result.Message);
                return;
            }

            Console.WriteLine(
            $"Best Candidate: Node {result.BestNode.Id}");

            Console.WriteLine();

            foreach (var pair
            in result.VariableValues)
            {
                Console.WriteLine(
                $"{pair.Key} = {pair.Value:F3}");
            }

            Console.WriteLine();

            Console.WriteLine(
            $"Objective Value = {result.ObjectiveValue:F3}");
        }


    }

}