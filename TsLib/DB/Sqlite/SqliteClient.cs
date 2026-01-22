using ParamLib;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TsLib.DB.Sqlite.Entitys;

namespace TsLib.DB.Sqlite
{
    public class SqliteClient : DBClient
    {
        private static string dbName = "Test.db";

        public override bool IsInitDB()
        {
            if (!File.Exists(dbName))
            {
                client?.Ado.ExecuteCommand("VACUUM");
                client?.CodeFirst.InitTables(typeof(Table_User));
                client?.CodeFirst.InitTables(typeof(Table_Info));
                return true;
            }

            return false;
        }

        /// <summary>
        /// 创建Sqlite数据库连接
        /// </summary>
        /// <returns></returns>
        public override ISqlSugarClient CreateDBClient()
        {
            var connectionString = "Data Source=" + Param.configPath + "\\" + dbName;
            SqlSugarClient db = new SqlSugarClient(new ConnectionConfig()
            {
                ConnectionString = connectionString,//连接符字串
                DbType = DbType.Sqlite,
                IsAutoCloseConnection = true
            });
            return db;
        }
    }
}
