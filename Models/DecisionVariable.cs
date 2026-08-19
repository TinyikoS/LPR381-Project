using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SantaLP.Models
{
    public class DecisionVariable
    {
        public string Name { get; set; } = string.Empty;

        public double ObjectiveCoefficient { get; set; }

        public VariableSignRestriction SignRestriction { get; set; }
            = VariableSignRestriction.NonNegative;

        public bool IsInteger { get; set; }

        public bool IsBinary { get; set; }
    }

    public enum VariableSignRestriction
    {
        NonNegative,
        NonPositive,
        Unrestricted
    }
}
