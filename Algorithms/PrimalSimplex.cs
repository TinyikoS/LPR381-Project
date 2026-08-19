using SantaLP.Models;

namespace SantaLP.Algorithms
{
    public class PrimalSimplex
    {
        private const double Epsilon = 0.000000001;
        private const int MaxIterations = 1000;

        public Solution Solve(LinearProgram model)
        {
            if (model == null)
            {
                throw new ArgumentNullException(nameof(model));
            }

            CanonicalFormConverter converter =
                new CanonicalFormConverter();

            CanonicalForm canonical =
                converter.Convert(model);

            Solution solution = new Solution
            {
                CanonicalForm = canonical
            };

            List<string> variableNames =
                new List<string>(canonical.VariableNames);

            List<double> originalCosts =
                new List<double>(
                    canonical.ObjectiveCoefficients);

            int constraintCount =
                canonical.ConstraintCoefficients.Count;

            int variableCount =
                variableNames.Count;

            if (constraintCount == 0)
            {
                solution.Message =
                    "The model contains no constraints.";

                return solution;
            }

            // ----------------------------------------
            // CREATE INITIAL TABLEAU
            // ----------------------------------------

            double[,] tableau =
                new double[
                    constraintCount + 1,
                    variableCount + 1];

            for (int i = 0;
                 i < constraintCount;
                 i++)
            {
                if (canonical
                        .ConstraintCoefficients[i]
                        .Count != variableCount)
                {
                    throw new InvalidOperationException(
                        "The canonical form contains " +
                        "an invalid constraint row.");
                }

                for (int j = 0;
                     j < variableCount;
                     j++)
                {
                    tableau[i, j] =
                        canonical
                            .ConstraintCoefficients[i][j];
                }

                tableau[i, variableCount] =
                    canonical.RightHandSides[i];
            }

            // ----------------------------------------
            // DETERMINE INITIAL BASIC VARIABLES
            // ----------------------------------------

            List<int> basis = new();

            foreach (string basicVariable
                     in canonical.BasicVariables)
            {
                int index =
                    variableNames.IndexOf(
                        basicVariable);

                if (index < 0)
                {
                    throw new InvalidOperationException(
                        $"Basic variable {basicVariable} " +
                        "was not found.");
                }

                basis.Add(index);
            }

            if (basis.Count != constraintCount)
            {
                throw new InvalidOperationException(
                    "The number of basic variables " +
                    "does not match the constraints.");
            }

            // ----------------------------------------
            // FIND ARTIFICIAL VARIABLES
            // ----------------------------------------

            HashSet<int> artificialColumns =
                canonical
                    .ArtificialVariables
                    .Select(
                        name =>
                            variableNames.IndexOf(name))
                    .Where(index => index >= 0)
                    .ToHashSet();

            // ========================================
            // PHASE I
            // ========================================

            if (artificialColumns.Count > 0)
            {
                List<double> phaseOneCosts =
                    Enumerable
                        .Repeat(
                            0.0,
                            variableCount)
                        .ToList();

                foreach (int artificial
                         in artificialColumns)
                {
                    // Maximise negative sum of
                    // artificial variables.
                    phaseOneCosts[artificial] = -1.0;
                }

                BuildObjectiveRow(
                    tableau,
                    basis,
                    phaseOneCosts);

                SaveTableau(
                    solution,
                    tableau,
                    variableNames,
                    basis,
                    "Phase I - Initial Tableau");

                SimplexStatus phaseOneStatus =
                    RunSimplex(
                        tableau,
                        basis,
                        variableNames,
                        solution,
                        "Phase I",
                        column =>
                            !artificialColumns
                                .Contains(column));

                if (phaseOneStatus ==
                    SimplexStatus.IterationLimit)
                {
                    solution.Message =
                        "Phase I exceeded the " +
                        "maximum number of iterations.";

                    return solution;
                }

                if (phaseOneStatus ==
                    SimplexStatus.Unbounded)
                {
                    solution.IsInfeasible = true;

                    solution.Message =
                        "The model could not obtain " +
                        "a feasible Phase I solution.";

                    return solution;
                }

                int objectiveRow =
                    tableau.GetLength(0) - 1;

                int rhsColumn =
                    tableau.GetLength(1) - 1;

                // Phase I maximises -sum(a).
                // The optimum must be zero.
                if (tableau[
                        objectiveRow,
                        rhsColumn] < -0.0000001)
                {
                    solution.IsInfeasible = true;

                    solution.Message =
                        "The programming model " +
                        "is infeasible.";

                    return solution;
                }

                // Check if any artificial basic
                // variable remains positive.
                for (int i = 0;
                     i < basis.Count;
                     i++)
                {
                    if (artificialColumns
                            .Contains(basis[i])
                        &&
                        tableau[
                            i,
                            rhsColumn] > 0.0000001)
                    {
                        solution.IsInfeasible = true;

                        solution.Message =
                            "The programming model " +
                            "is infeasible.";

                        return solution;
                    }
                }

                // ------------------------------------
                // REMOVE ARTIFICIAL VARIABLES
                // FROM THE BASIS
                // ------------------------------------

                int row = 0;

                while (row < basis.Count)
                {
                    if (!artificialColumns
                            .Contains(basis[row]))
                    {
                        row++;
                        continue;
                    }

                    int enteringColumn = -1;

                    HashSet<int> currentBasis =
                        basis.ToHashSet();

                    for (int j = 0;
                         j < variableCount;
                         j++)
                    {
                        if (artificialColumns
                                .Contains(j))
                        {
                            continue;
                        }

                        if (currentBasis.Contains(j))
                        {
                            continue;
                        }

                        if (Math.Abs(
                                tableau[row, j])
                            > Epsilon)
                        {
                            enteringColumn = j;
                            break;
                        }
                    }

                    if (enteringColumn >= 0)
                    {
                        Pivot(
                            tableau,
                            row,
                            enteringColumn);

                        basis[row] =
                            enteringColumn;

                        SaveTableau(
                            solution,
                            tableau,
                            variableNames,
                            basis,
                            "Phase I - Artificial " +
                            "Variable Removed");

                        row++;
                    }
                    else
                    {
                        // If the artificial variable
                        // equals zero and cannot be
                        // replaced, this is a
                        // redundant constraint.

                        int currentRhs =
                            tableau.GetLength(1) - 1;

                        if (Math.Abs(
                                tableau[
                                    row,
                                    currentRhs])
                            > 0.0000001)
                        {
                            solution.IsInfeasible = true;

                            solution.Message =
                                "The programming model " +
                                "is infeasible.";

                            return solution;
                        }

                        tableau =
                            RemoveConstraintRow(
                                tableau,
                                row);

                        basis.RemoveAt(row);
                    }
                }

                // ------------------------------------
                // REMOVE ARTIFICIAL COLUMNS
                // ------------------------------------

                var cleaned =
                    RemoveArtificialColumns(
                        tableau,
                        variableNames,
                        originalCosts,
                        basis,
                        artificialColumns);

                tableau = cleaned.Tableau;
                variableNames = cleaned.Names;
                originalCosts = cleaned.Costs;
                basis = cleaned.Basis;

                variableCount =
                    variableNames.Count;
            }

            // ========================================
            // PHASE II - ORIGINAL OBJECTIVE
            // ========================================

            List<double> phaseTwoCosts =
                new List<double>();

            foreach (double cost
                     in originalCosts)
            {
                if (model.ObjectiveFunction.Type ==
                    OptimizationType.Minimize)
                {
                    phaseTwoCosts.Add(-cost);
                }
                else
                {
                    phaseTwoCosts.Add(cost);
                }
            }

            BuildObjectiveRow(
                tableau,
                basis,
                phaseTwoCosts);

            SaveTableau(
                solution,
                tableau,
                variableNames,
                basis,
                "Phase II - Initial Tableau");

            SimplexStatus phaseTwoStatus =
                RunSimplex(
                    tableau,
                    basis,
                    variableNames,
                    solution,
                    "Phase II",
                    column => true);

            if (phaseTwoStatus ==
                SimplexStatus.Unbounded)
            {
                solution.IsUnbounded = true;

                solution.Message =
                    "The programming model is unbounded.";

                return solution;
            }

            if (phaseTwoStatus ==
                SimplexStatus.IterationLimit)
            {
                solution.Message =
                    "The maximum number of simplex " +
                    "iterations was reached.";

                return solution;
            }

            // ========================================
            // GET FINAL SOLUTION
            // ========================================

            ExtractSolution(
                model,
                tableau,
                basis,
                variableNames,
                solution);

            solution.IsOptimal = true;

            solution.Message =
                "Optimal solution found.";

            return solution;
        }

        // ============================================
        // SIMPLEX ITERATIONS
        // ============================================

        private SimplexStatus RunSimplex(
            double[,] tableau,
            List<int> basis,
            List<string> variableNames,
            Solution solution,
            string phaseName,
            Func<int, bool> canEnter)
        {
            int iteration = 1;

            while (iteration <= MaxIterations)
            {
                int objectiveRow =
                    tableau.GetLength(0) - 1;

                int variableCount =
                    tableau.GetLength(1) - 1;

                int enteringColumn = -1;

                // Bland-style rule:
                // choose first negative reduced cost.
                for (int j = 0;
                     j < variableCount;
                     j++)
                {
                    if (!canEnter(j))
                    {
                        continue;
                    }

                    if (tableau[
                            objectiveRow,
                            j] < -Epsilon)
                    {
                        enteringColumn = j;
                        break;
                    }
                }

                // No negative reduced cost:
                // optimal tableau.
                if (enteringColumn == -1)
                {
                    return SimplexStatus.Optimal;
                }

                int leavingRow = -1;

                double bestRatio =
                    double.PositiveInfinity;

                for (int i = 0;
                     i < objectiveRow;
                     i++)
                {
                    double pivotColumnValue =
                        tableau[i, enteringColumn];

                    if (pivotColumnValue >
                        Epsilon)
                    {
                        double rhs =
                            tableau[
                                i,
                                variableCount];

                        double ratio =
                            rhs /
                            pivotColumnValue;

                        if (ratio >= -Epsilon)
                        {
                            if (leavingRow == -1
                                ||
                                ratio <
                                bestRatio - Epsilon)
                            {
                                bestRatio = ratio;
                                leavingRow = i;
                            }
                            else if (
                                Math.Abs(
                                    ratio -
                                    bestRatio)
                                <= Epsilon
                                &&
                                basis[i] <
                                basis[leavingRow])
                            {
                                leavingRow = i;
                            }
                        }
                    }
                }

                if (leavingRow == -1)
                {
                    return SimplexStatus.Unbounded;
                }

                Pivot(
                    tableau,
                    leavingRow,
                    enteringColumn);

                basis[leavingRow] =
                    enteringColumn;

                SaveTableau(
                    solution,
                    tableau,
                    variableNames,
                    basis,
                    $"{phaseName} - Iteration " +
                    $"{iteration}");

                iteration++;
            }

            return SimplexStatus.IterationLimit;
        }

        // ============================================
        // CREATE OBJECTIVE ROW
        // ============================================

        private void BuildObjectiveRow(
            double[,] tableau,
            List<int> basis,
            List<double> costs)
        {
            int objectiveRow =
                tableau.GetLength(0) - 1;

            int variableCount =
                tableau.GetLength(1) - 1;

            if (costs.Count != variableCount)
            {
                throw new InvalidOperationException(
                    "Objective cost count does not " +
                    "match the tableau.");
            }

            // Start with -Cj.
            for (int j = 0;
                 j < variableCount;
                 j++)
            {
                tableau[
                    objectiveRow,
                    j] = -costs[j];
            }

            tableau[
                objectiveRow,
                variableCount] = 0;

            // Make basic-variable coefficients zero.
            for (int i = 0;
                 i < basis.Count;
                 i++)
            {
                double basicCost =
                    costs[basis[i]];

                if (Math.Abs(basicCost)
                    <= Epsilon)
                {
                    continue;
                }

                for (int j = 0;
                     j <= variableCount;
                     j++)
                {
                    tableau[
                        objectiveRow,
                        j]
                        +=
                        basicCost *
                        tableau[i, j];
                }
            }
        }

        // ============================================
        // PIVOT
        // ============================================

        private void Pivot(
            double[,] tableau,
            int pivotRow,
            int pivotColumn)
        {
            int rows =
                tableau.GetLength(0);

            int columns =
                tableau.GetLength(1);

            double pivotValue =
                tableau[
                    pivotRow,
                    pivotColumn];

            if (Math.Abs(pivotValue)
                <= Epsilon)
            {
                throw new InvalidOperationException(
                    "Cannot pivot on zero.");
            }

            // Divide pivot row by pivot value.
            for (int j = 0;
                 j < columns;
                 j++)
            {
                tableau[
                    pivotRow,
                    j] /= pivotValue;
            }

            // Make all other values in
            // pivot column equal to zero.
            for (int i = 0;
                 i < rows;
                 i++)
            {
                if (i == pivotRow)
                {
                    continue;
                }

                double multiplier =
                    tableau[
                        i,
                        pivotColumn];

                if (Math.Abs(multiplier)
                    <= Epsilon)
                {
                    continue;
                }

                for (int j = 0;
                     j < columns;
                     j++)
                {
                    tableau[i, j]
                        -=
                        multiplier *
                        tableau[
                            pivotRow,
                            j];

                    if (Math.Abs(
                            tableau[i, j])
                        < Epsilon)
                    {
                        tableau[i, j] = 0;
                    }
                }
            }
        }

        // ============================================
        // REMOVE REDUNDANT CONSTRAINT ROW
        // ============================================

        private double[,] RemoveConstraintRow(
            double[,] tableau,
            int rowToRemove)
        {
            int oldRows =
                tableau.GetLength(0);

            int columns =
                tableau.GetLength(1);

            double[,] result =
                new double[
                    oldRows - 1,
                    columns];

            int newRow = 0;

            for (int oldRow = 0;
                 oldRow < oldRows;
                 oldRow++)
            {
                if (oldRow == rowToRemove)
                {
                    continue;
                }

                for (int column = 0;
                     column < columns;
                     column++)
                {
                    result[
                        newRow,
                        column]
                        =
                        tableau[
                            oldRow,
                            column];
                }

                newRow++;
            }

            return result;
        }

        // ============================================
        // REMOVE ARTIFICIAL COLUMNS
        // ============================================

        private (
            double[,] Tableau,
            List<string> Names,
            List<double> Costs,
            List<int> Basis)
            RemoveArtificialColumns(
                double[,] tableau,
                List<string> variableNames,
                List<double> costs,
                List<int> basis,
                HashSet<int> artificialColumns)
        {
            List<int> keepColumns =
                new List<int>();

            for (int j = 0;
                 j < variableNames.Count;
                 j++)
            {
                if (!artificialColumns
                        .Contains(j))
                {
                    keepColumns.Add(j);
                }
            }

            Dictionary<int, int> indexMap =
                new Dictionary<int, int>();

            for (int i = 0;
                 i < keepColumns.Count;
                 i++)
            {
                indexMap[
                    keepColumns[i]] = i;
            }

            int rows =
                tableau.GetLength(0);

            int oldRhs =
                tableau.GetLength(1) - 1;

            double[,] newTableau =
                new double[
                    rows,
                    keepColumns.Count + 1];

            for (int row = 0;
                 row < rows;
                 row++)
            {
                for (int newColumn = 0;
                     newColumn < keepColumns.Count;
                     newColumn++)
                {
                    int oldColumn =
                        keepColumns[newColumn];

                    newTableau[
                        row,
                        newColumn]
                        =
                        tableau[
                            row,
                            oldColumn];
                }

                newTableau[
                    row,
                    keepColumns.Count]
                    =
                    tableau[
                        row,
                        oldRhs];
            }

            List<string> newNames =
                keepColumns
                    .Select(
                        index =>
                            variableNames[index])
                    .ToList();

            List<double> newCosts =
                keepColumns
                    .Select(
                        index =>
                            costs[index])
                    .ToList();

            List<int> newBasis =
                basis
                    .Select(
                        oldIndex =>
                            indexMap[oldIndex])
                    .ToList();

            return (
                newTableau,
                newNames,
                newCosts,
                newBasis);
        }

        // ============================================
        // EXTRACT ORIGINAL DECISION VARIABLES
        // ============================================

        private void ExtractSolution(
            LinearProgram model,
            double[,] tableau,
            List<int> basis,
            List<string> variableNames,
            Solution solution)
        {
            Dictionary<string, double>
                canonicalValues =
                    new Dictionary<
                        string,
                        double>();

            foreach (string name
                     in variableNames)
            {
                canonicalValues[name] = 0;
            }

            int rhsColumn =
                tableau.GetLength(1) - 1;

            for (int row = 0;
                 row < basis.Count;
                 row++)
            {
                string variableName =
                    variableNames[
                        basis[row]];

                double value =
                    tableau[
                        row,
                        rhsColumn];

                if (Math.Abs(value)
                    < Epsilon)
                {
                    value = 0;
                }

                canonicalValues[
                    variableName] = value;
            }

            for (int i = 0;
                 i < model.Variables.Count;
                 i++)
            {
                DecisionVariable variable =
                    model.Variables[i];

                string originalName =
                    $"x{i + 1}";

                double value;

                switch (
                    variable.SignRestriction)
                {
                    case VariableSignRestriction
                        .NonPositive:

                        value =
                            -GetValue(
                                canonicalValues,
                                $"{originalName}_neg");

                        break;

                    case VariableSignRestriction
                        .Unrestricted:

                        value =
                            GetValue(
                                canonicalValues,
                                $"{originalName}_pos")
                            -
                            GetValue(
                                canonicalValues,
                                $"{originalName}_neg");

                        break;

                    default:

                        value =
                            GetValue(
                                canonicalValues,
                                originalName);

                        break;
                }

                if (Math.Abs(value)
                    < Epsilon)
                {
                    value = 0;
                }

                solution.VariableValues[
                    originalName] = value;
            }

            double objectiveValue = 0;

            for (int i = 0;
                 i < model.Variables.Count;
                 i++)
            {
                objectiveValue +=
                    model
                        .ObjectiveFunction
                        .Coefficients[i]
                    *
                    solution
                        .VariableValues[
                            $"x{i + 1}"];
            }

            solution.ObjectiveValue =
                objectiveValue;
        }

        private double GetValue(
            Dictionary<string, double> values,
            string name)
        {
            if (values.TryGetValue(
                    name,
                    out double value))
            {
                return value;
            }

            return 0;
        }

        // ============================================
        // SAVE EACH TABLEAU
        // ============================================

        private void SaveTableau(
            Solution solution,
            double[,] tableau,
            List<string> variableNames,
            List<int> basis,
            string label)
        {
            double[,] copy =
                CopyMatrix(tableau);

            List<string> basicNames =
                basis
                    .Select(
                        index =>
                            variableNames[index])
                    .ToList();

            Tableau savedTableau =
                new Tableau(
                    copy,
                    new List<string>(
                        variableNames),
                    basicNames);

            solution.Iterations.Add(
                savedTableau);

            solution.IterationLabels.Add(
                label);
        }

        private double[,] CopyMatrix(
            double[,] source)
        {
            int rows =
                source.GetLength(0);

            int columns =
                source.GetLength(1);

            double[,] copy =
                new double[
                    rows,
                    columns];

            for (int i = 0;
                 i < rows;
                 i++)
            {
                for (int j = 0;
                     j < columns;
                     j++)
                {
                    copy[i, j] =
                        source[i, j];
                }
            }

            return copy;
        }

        private enum SimplexStatus
        {
            Optimal,
            Unbounded,
            IterationLimit
        }
    }
}