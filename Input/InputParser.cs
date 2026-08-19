using System.Globalization;
using SantaLP.Models;

namespace SantaLP.Input
{
    public class InputParser
    {
        public LinearProgram ParseFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("The input file path cannot be empty.");
            }

            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException(
                    "The input file could not be found.",
                    filePath);
            }

            string[] rawLines = File.ReadAllLines(filePath);

            List<string> lines = rawLines
                .Select(line => line.Trim())
                .Where(line => !string.IsNullOrWhiteSpace(line))
                .ToList();

            if (lines.Count < 3)
            {
                throw new FormatException(
                    "The input file must contain an objective function, " +
                    "at least one constraint, and sign restrictions.");
            }

            // --------------------------------------------
            // READ OBJECTIVE FUNCTION
            // --------------------------------------------

            List<string> objectiveTokens = SplitLine(lines[0]);

            if (objectiveTokens.Count < 2)
            {
                throw new FormatException(
                    "The first line must contain max/min and objective coefficients.");
            }

            string optimizationWord = objectiveTokens[0].ToLower();

            OptimizationType optimizationType;

            if (optimizationWord == "max")
            {
                optimizationType = OptimizationType.Maximize;
            }
            else if (optimizationWord == "min")
            {
                optimizationType = OptimizationType.Minimize;
            }
            else
            {
                throw new FormatException(
                    "The first word of the input file must be max or min.");
            }

            List<double> objectiveCoefficients = new();

            int objectiveIndex = 1;

            while (objectiveIndex < objectiveTokens.Count)
            {
                double coefficient = ReadSignedNumber(
                    objectiveTokens,
                    ref objectiveIndex,
                    "objective function");

                objectiveCoefficients.Add(coefficient);
            }

            if (objectiveCoefficients.Count == 0)
            {
                throw new FormatException(
                    "No objective function coefficients were found.");
            }

            int numberOfVariables = objectiveCoefficients.Count;

            // --------------------------------------------
            // READ SIGN RESTRICTIONS
            // --------------------------------------------

            List<string> restrictionTokens = SplitLine(lines[^1]);

            if (restrictionTokens.Count != numberOfVariables)
            {
                throw new FormatException(
                    $"The model contains {numberOfVariables} decision variables, " +
                    $"but {restrictionTokens.Count} sign restrictions were supplied.");
            }

            List<DecisionVariable> variables = new();

            for (int i = 0; i < numberOfVariables; i++)
            {
                string restriction =
                    restrictionTokens[i].ToLowerInvariant();

                DecisionVariable variable = new()
                {
                    Name = $"x{i + 1}",
                    ObjectiveCoefficient = objectiveCoefficients[i]
                };

                switch (restriction)
                {
                    case "+":
                        variable.SignRestriction =
                            VariableSignRestriction.NonNegative;
                        break;

                    case "-":
                        variable.SignRestriction =
                            VariableSignRestriction.NonPositive;
                        break;

                    case "urs":
                        variable.SignRestriction =
                            VariableSignRestriction.Unrestricted;
                        break;

                    case "int":
                        variable.SignRestriction =
                            VariableSignRestriction.NonNegative;
                        variable.IsInteger = true;
                        break;

                    case "bin":
                        variable.SignRestriction =
                            VariableSignRestriction.NonNegative;
                        variable.IsInteger = true;
                        variable.IsBinary = true;
                        break;

                    default:
                        throw new FormatException(
                            $"Invalid sign restriction '{restriction}'. " +
                            "Allowed values are +, -, urs, int and bin.");
                }

                variables.Add(variable);
            }

            // --------------------------------------------
            // READ CONSTRAINTS
            // --------------------------------------------

            List<Constraint> constraints = new();

            // First line = objective
            // Last line = restrictions
            // Everything between them = constraints

            for (int lineIndex = 1;
                 lineIndex < lines.Count - 1;
                 lineIndex++)
            {
                Constraint constraint = ParseConstraint(
                    lines[lineIndex],
                    numberOfVariables,
                    lineIndex + 1);

                constraints.Add(constraint);
            }

            if (constraints.Count == 0)
            {
                throw new FormatException(
                    "The programming model must contain at least one constraint.");
            }

            // --------------------------------------------
            // CREATE COMPLETE LP MODEL
            // --------------------------------------------

            LinearProgram program = new()
            {
                ObjectiveFunction = new ObjectiveFunction
                {
                    Type = optimizationType,
                    Coefficients = objectiveCoefficients
                },

                Variables = variables,

                Constraints = constraints
            };

            return program;
        }

        private Constraint ParseConstraint(
            string line,
            int numberOfVariables,
            int lineNumber)
        {
            List<string> tokens = SplitLine(line);

            List<double> coefficients = new();

            int index = 0;

            // Read coefficient for every decision variable
            for (int i = 0; i < numberOfVariables; i++)
            {
                if (index >= tokens.Count)
                {
                    throw new FormatException(
                        $"Constraint on line {lineNumber} does not contain " +
                        $"enough coefficients.");
                }

                double coefficient = ReadSignedNumber(
                    tokens,
                    ref index,
                    $"constraint on line {lineNumber}");

                coefficients.Add(coefficient);
            }

            if (index >= tokens.Count)
            {
                throw new FormatException(
                    $"Constraint on line {lineNumber} is missing a relation and RHS.");
            }

            string relationToken;
            string rhsToken;

            string currentToken = tokens[index];

            // Example:
            // <=40
            // >=20
            // =15
            if (currentToken.StartsWith("<=") ||
                currentToken.StartsWith(">="))
            {
                relationToken = currentToken[..2];

                rhsToken = currentToken.Length > 2
                    ? currentToken[2..]
                    : string.Empty;

                index++;

                // Supports format:
                // <= 40
                if (string.IsNullOrWhiteSpace(rhsToken))
                {
                    if (index >= tokens.Count)
                    {
                        throw new FormatException(
                            $"Constraint on line {lineNumber} is missing its RHS.");
                    }

                    rhsToken = tokens[index];
                    index++;
                }
            }
            else if (currentToken.StartsWith("="))
            {
                relationToken = "=";

                rhsToken = currentToken.Length > 1
                    ? currentToken[1..]
                    : string.Empty;

                index++;

                if (string.IsNullOrWhiteSpace(rhsToken))
                {
                    if (index >= tokens.Count)
                    {
                        throw new FormatException(
                            $"Constraint on line {lineNumber} is missing its RHS.");
                    }

                    rhsToken = tokens[index];
                    index++;
                }
            }
            else
            {
                throw new FormatException(
                    $"Constraint on line {lineNumber} must contain <=, >= or =.");
            }

            if (index < tokens.Count)
            {
                throw new FormatException(
                    $"Unexpected information was found at the end of line {lineNumber}.");
            }

            if (!double.TryParse(
                    rhsToken,
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out double rhs))
            {
                throw new FormatException(
                    $"'{rhsToken}' is not a valid RHS value on line {lineNumber}.");
            }

            ConstraintRelation relation;

            switch (relationToken)
            {
                case "<=":
                    relation = ConstraintRelation.LessThanOrEqual;
                    break;

                case ">=":
                    relation = ConstraintRelation.GreaterThanOrEqual;
                    break;

                case "=":
                    relation = ConstraintRelation.Equal;
                    break;

                default:
                    throw new FormatException(
                        $"Invalid relation '{relationToken}'.");
            }

            return new Constraint
            {
                Coefficients = coefficients,
                Relation = relation,
                RightHandSide = rhs
            };
        }

        private double ReadSignedNumber(
            List<string> tokens,
            ref int index,
            string description)
        {
            if (index >= tokens.Count)
            {
                throw new FormatException(
                    $"Missing number in the {description}.");
            }

            string token = tokens[index];

            // Supports:
            // + 2
            // - 2
            if (token == "+" || token == "-")
            {
                string sign = token;

                index++;

                if (index >= tokens.Count)
                {
                    throw new FormatException(
                        $"A number must appear after '{sign}' in the {description}.");
                }

                string numberToken = tokens[index];

                if (!double.TryParse(
                        numberToken,
                        NumberStyles.Float,
                        CultureInfo.InvariantCulture,
                        out double magnitude))
                {
                    throw new FormatException(
                        $"'{numberToken}' is not a valid number in the {description}.");
                }

                index++;

                magnitude = Math.Abs(magnitude);

                return sign == "-"
                    ? -magnitude
                    : magnitude;
            }

            // Supports lecturer format:
            // +2
            // -3
            // +4.5
            if (!double.TryParse(
                    token,
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out double value))
            {
                throw new FormatException(
                    $"'{token}' is not a valid coefficient in the {description}.");
            }

            index++;

            return value;
        }

        private List<string> SplitLine(string line)
        {
            return line
                .Split(
                    new[] { ' ', '\t' },
                    StringSplitOptions.RemoveEmptyEntries)
                .ToList();
        }
    }
}
