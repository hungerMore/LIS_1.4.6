using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TsLib;

namespace IndustrialLocationSystem.AssetsUI
{
    public class UserSql
    {
        public string? Name { get; set; }
        public string? Password { get; set; }
        public string? Role {  get; set; }

        private DataSet DataTable() 
        {
            string command = "select * from Table_User";
            DBCommand dBCommand = new DBCommand();
            DataSet dt = dBCommand.ExecuteDataSet(command);
            return dt;
        }

        public List<UserSql> UserList() 
        {
            List<UserSql> userSqls = new List<UserSql>();
            DataSet dataSet = DataTable();
            foreach (DataRow dr in dataSet.Tables[0].Rows)
            {
                userSqls.Add(UserSqlListl(dr));
            }
            return userSqls;
        }

        private UserSql UserSqlListl(DataRow dr)   
        {
            UserSql userSql = new UserSql();
            userSql.Name = dr["Name"].ToString();
            userSql.Password = dr["PassWD"].ToString();
            userSql.Role = dr["Role"].ToString();
            return userSql;
        }
    }
}
