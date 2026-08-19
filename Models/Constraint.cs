using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SantaLP.Models
{
    public class Constraint
    {
        public List<double> Coefficients { get; set; } = new();

        public ConstraintRelation Relation { get; set; }

        public double RightHandSide { get; set; }
    }

    public enum ConstraintRelation
    {
        LessThanOrEqual,
        GreaterThanOrEqual,
        Equal
    }
}
