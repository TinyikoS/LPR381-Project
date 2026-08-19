using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SantaLP.Models
{
    public class LinearProgram
    {
        public ObjectiveFunction ObjectiveFunction { get; set; } = new();

        public List<DecisionVariable> Variables { get; set; } = new();

        public List<Constraint> Constraints { get; set; } = new();

        public int NumberOfVariables => Variables.Count;

        public int NumberOfConstraints => Constraints.Count;
    }
}
