using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TsLib.DB.Sqlite.Entitys
{
    [SugarTable("Table_Tighten_Info")]
    public class Table_Info
    {
        [SugarColumn(ColumnName = "ScrewID", ColumnDataType = "int", IsNullable = false)]
        public int ScrewID { get; set; }


        [SugarColumn(ColumnName = "Project", ColumnDataType = "nchar", Length = 50, IsNullable = false)]
        public string Project { get; set; } = "";


        [SugarColumn(ColumnName = "Time", ColumnDataType = "datetime", IsNullable = false)]
        public DateTime Time { get; set; }

        [SugarColumn(ColumnName = "Toruqe", ColumnDataType = "float", IsNullable = false)]
        public float Toruqe { get; set; }

        [SugarColumn(ColumnName = "Angle", ColumnDataType = "float", IsNullable = false)]
        public float Angle { get; set; }

        [SugarColumn(ColumnName = "X", ColumnDataType = "float", IsNullable = false)]
        public float X { get; set; }

        [SugarColumn(ColumnName = "Y", ColumnDataType = "float", IsNullable = false)]
        public float Y { get; set; }

        [SugarColumn(ColumnName = "Z", ColumnDataType = "float", IsNullable = false)]
        public float Z { get; set; }


        [SugarColumn(ColumnName = "Result", ColumnDataType = "nchar", Length = 10, IsNullable = false)]
        public string Result { get; set; } = "";

        [SugarColumn(ColumnName = "Role", ColumnDataType = "nchar", Length = 10, IsNullable = false)]
        public string Role { get; set; } = "";


        [SugarColumn(ColumnName = "Name", ColumnDataType = "nchar", Length = 10, IsNullable = false)]
        public string Name { get; set; } = "";

        [SugarColumn(ColumnName = "ProjectID", ColumnDataType = "nchar", Length = 250, IsNullable = true)]
        public string ProjectID { get; set; } = "";

        [SugarColumn(ColumnName = "GunID", ColumnDataType = "nchar", Length = 10, IsNullable = true)]
        public string GunID { get; set; } = "";

        [SugarColumn(ColumnName = "Type", ColumnDataType = "nchar", Length = 10, IsNullable = true)]
        public string Type { get; set; } = "";
    }
}
