using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TsLib.DB.Sqlite.Entitys
{
    [SugarTable("Table_User")]
    public class Table_User
    {
        [SugarColumn(ColumnName = "Name", ColumnDataType = "nchar", Length = 10, IsNullable = false)]
        public string Name { get; set; }


        [SugarColumn(ColumnName = "PassWD", ColumnDataType = "nchar", Length = 10, IsNullable = false)]
        public string PassWD { get; set; }


        [SugarColumn(ColumnName = "Role", ColumnDataType = "nchar", Length = 10, IsNullable = false)]
        public string Role { get; set; } = "";
    }
}
