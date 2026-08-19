using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SantaLP.Models
{
    public class ObjectiveFunction
    {
        public OptimizationType Type { get; set; }

        public List<double> Coefficients { get; set; } = new();
    }

    public enum OptimizationType
    {
        Maximize,
        Minimize
    }
}
