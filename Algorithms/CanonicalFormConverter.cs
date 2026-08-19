using SantaLP.Models;

namespace SantaLP.Algorithms
{
    public class CanonicalFormConverter
    {
        public CanonicalForm Convert(LinearProgram model)
        {
            if (model == null)
            {
                throw new ArgumentNullException(nameof(model));
            }

            if (model.Variables.Count !=
                model.ObjectiveFunction.Coefficients.Count)
            {
                throw new InvalidOperationException(
                    "The number of variables does not match " +
                    "the number of objective coefficients.");
            }

            CanonicalForm canonical = new CanonicalForm
            {
                OptimizationType = model.ObjectiveFunction.Type
            };

            // -------------------------------------------------
            // STEP 1: TRANSFORM DECISION VARIABLES
            // -------------------------------------------------

            List<(string Name, int OriginalIndex, double Multiplier)>
                decisionColumns = new();

            for (int i = 0; i < model.Variables.Count; i++)
            {
                DecisionVariable variable = model.Variables[i];

                switch (variable.SignRestriction)
                {
                    case VariableSignRestriction.NonNegative:

                        decisionColumns.Add(
                            ($"x{i + 1}", i, 1.0));

                        break;

                    case VariableSignRestriction.NonPositive:

                        // x <= 0 becomes:
                        // x = -x_neg
                        // x_neg >= 0

                        decisionColumns.Add(
                            ($"x{i + 1}_neg", i, -1.0));

                        break;

                    case VariableSignRestriction.Unrestricted:

                        // unrestricted x becomes:
                        // x = x_pos - x_neg

                        decisionColumns.Add(
                            ($"x{i + 1}_pos", i, 1.0));

                        decisionColumns.Add(
                            ($"x{i + 1}_neg", i, -1.0));

                        break;
                }
            }

            // Add transformed decision-variable columns.
            foreach (var column in decisionColumns)
            {
                canonical.VariableNames.Add(column.Name);

                double objectiveCoefficient =
                    model.ObjectiveFunction
                         .Coefficients[column.OriginalIndex]
                    * column.Multiplier;

                canonical.ObjectiveCoefficients.Add(
                    objectiveCoefficient);
            }

            // -------------------------------------------------
            // STEP 2: NORMALISE CONSTRAINTS
            // -------------------------------------------------

            List<List<double>> baseRows = new();
            List<ConstraintRelation> relations = new();

            foreach (Constraint constraint in model.Constraints)
            {
                if (constraint.Coefficients.Count !=
                    model.Variables.Count)
                {
                    throw new InvalidOperationException(
                        "A constraint contains the wrong number " +
                        "of coefficients.");
                }

                List<double> transformedRow = new();

                foreach (var column in decisionColumns)
                {
                    double value =
                        constraint
                            .Coefficients[column.OriginalIndex]
                        * column.Multiplier;

                    transformedRow.Add(value);
                }

                double rhs = constraint.RightHandSide;
                ConstraintRelation relation = constraint.Relation;

                // Canonical form should have non-negative RHS.
                if (rhs < 0)
                {
                    for (int j = 0;
                         j < transformedRow.Count;
                         j++)
                    {
                        transformedRow[j] *= -1;
                    }

                    rhs *= -1;

                    relation = ReverseRelation(relation);
                }

                baseRows.Add(transformedRow);
                relations.Add(relation);
                canonical.RightHandSides.Add(rhs);
            }

            // -------------------------------------------------
            // STEP 3: CREATE SLACK, SURPLUS AND ARTIFICIAL
            // VARIABLES
            // -------------------------------------------------

            int constraintCount = baseRows.Count;

            int[] slackIndex =
                Enumerable.Repeat(-1, constraintCount).ToArray();

            int[] surplusIndex =
                Enumerable.Repeat(-1, constraintCount).ToArray();

            int[] artificialIndex =
                Enumerable.Repeat(-1, constraintCount).ToArray();

            int slackNumber = 1;
            int surplusNumber = 1;
            int artificialNumber = 1;

            for (int i = 0; i < constraintCount; i++)
            {
                switch (relations[i])
                {
                    case ConstraintRelation.LessThanOrEqual:
                        {
                            string name = $"s{slackNumber++}";

                            slackIndex[i] =
                                canonical.VariableNames.Count;

                            canonical.VariableNames.Add(name);
                            canonical.ObjectiveCoefficients.Add(0);

                            canonical.BasicVariables.Add(name);

                            break;
                        }

                    case ConstraintRelation.GreaterThanOrEqual:
                        {
                            // Surplus variable.
                            string surplus =
                                $"e{surplusNumber++}";

                            surplusIndex[i] =
                                canonical.VariableNames.Count;

                            canonical.VariableNames.Add(surplus);
                            canonical.ObjectiveCoefficients.Add(0);

                            // Artificial variable.
                            string artificial =
                                $"a{artificialNumber++}";

                            artificialIndex[i] =
                                canonical.VariableNames.Count;

                            canonical.VariableNames.Add(artificial);
                            canonical.ObjectiveCoefficients.Add(0);

                            canonical.ArtificialVariables.Add(
                                artificial);

                            canonical.BasicVariables.Add(
                                artificial);

                            break;
                        }

                    case ConstraintRelation.Equal:
                        {
                            string artificial =
                                $"a{artificialNumber++}";

                            artificialIndex[i] =
                                canonical.VariableNames.Count;

                            canonical.VariableNames.Add(artificial);
                            canonical.ObjectiveCoefficients.Add(0);

                            canonical.ArtificialVariables.Add(
                                artificial);

                            canonical.BasicVariables.Add(
                                artificial);

                            break;
                        }
                }
            }

            // -------------------------------------------------
            // STEP 4: BUILD COMPLETE CANONICAL MATRIX
            // -------------------------------------------------

            int totalColumns =
                canonical.VariableNames.Count;

            for (int i = 0; i < constraintCount; i++)
            {
                List<double> completeRow =
                    Enumerable
                        .Repeat(0.0, totalColumns)
                        .ToList();

                // Copy decision-variable coefficients.
                for (int j = 0;
                     j < baseRows[i].Count;
                     j++)
                {
                    completeRow[j] = baseRows[i][j];
                }

                // Slack variable = +1.
                if (slackIndex[i] >= 0)
                {
                    completeRow[slackIndex[i]] = 1.0;
                }

                // Surplus variable = -1.
                if (surplusIndex[i] >= 0)
                {
                    completeRow[surplusIndex[i]] = -1.0;
                }

                // Artificial variable = +1.
                if (artificialIndex[i] >= 0)
                {
                    completeRow[artificialIndex[i]] = 1.0;
                }

                canonical.ConstraintCoefficients.Add(
                    completeRow);
            }

            return canonical;
        }

        private ConstraintRelation ReverseRelation(
            ConstraintRelation relation)
        {
            return relation switch
            {
                ConstraintRelation.LessThanOrEqual =>
                    ConstraintRelation.GreaterThanOrEqual,

                ConstraintRelation.GreaterThanOrEqual =>
                    ConstraintRelation.LessThanOrEqual,

                ConstraintRelation.Equal =>
                    ConstraintRelation.Equal,

                _ => throw new InvalidOperationException(
                    "Unknown constraint relation.")
            };
        }
    }
}