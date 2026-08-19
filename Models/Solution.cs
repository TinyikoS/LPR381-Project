using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SantaLP.Models
{
    public class Solution
    {
        public bool IsOptimal { get; set; }

        public bool IsInfeasible { get; set; }

        public bool IsUnbounded { get; set; }

        public double ObjectiveValue { get; set; }

        public Dictionary<string, double> VariableValues { get; set; }
            = new();

        public string Message { get; set; } = string.Empty;

        public CanonicalForm? CanonicalForm { get; set; }

        public List<Tableau> Iterations { get; set; } = new();

        public List<string> IterationLabels { get; set; } = new();
    }
}