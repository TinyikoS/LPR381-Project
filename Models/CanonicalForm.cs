using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SantaLP.Models
{
    public class CanonicalForm
    {
        public OptimizationType OptimizationType { get; set; }

        public List<string> VariableNames { get; set; } = new();

        public List<double> ObjectiveCoefficients { get; set; } = new();

        public List<List<double>> ConstraintCoefficients { get; set; } = new();

        public List<double> RightHandSides { get; set; } = new();

        public List<string> BasicVariables { get; set; } = new();

        public List<string> ArtificialVariables { get; set; } = new();
    }
}