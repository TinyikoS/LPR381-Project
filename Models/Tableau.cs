using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SantaLP.Models
{
    public class Tableau
    {
        public double[,] Values { get; set; }

        public List<string> ColumnNames { get; set; }

        public List<string> BasicVariables { get; set; }

        public Tableau(
            double[,] values,
            List<string> columnNames,
            List<string> basicVariables)
        {
            Values = values;
            ColumnNames = columnNames;
            BasicVariables = basicVariables;
        }

        public int RowCount => Values.GetLength(0);

        public int ColumnCount => Values.GetLength(1);
    }
}
