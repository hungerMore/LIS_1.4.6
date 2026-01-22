using ParamLib;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TsLib.DB.Sqlite.Entitys;

namespace TsLib.DB.SqlServer
{
    public class SqlServerClient : DBClient
    {
        public override bool IsInitDB()
        {
            try
            {
                //建库 如果不存在创建数据库，存在不会重复创建
                bool? isInit = client?.DbMaintenance.CreateDatabase();

                //建表
                client?.CodeFirst.SetStringDefaultLength(10).//设置默认字符串类型的字段长度
                    BackupTable().InitTables(new Type[] //支持多表创建
                {
                 typeof(Table_User),
                 typeof(Table_Info),
                });

                return isInit.HasValue ? isInit.Value : false;
            }
            catch
            {
                return false;
            }         
        }

        /// <summary>
        /// 创建SqlServer数据库连接
        /// </summary>
        /// <returns></returns>
        public override ISqlSugarClient CreateDBClient()
        {
            var connectionString = Param.connString;
            SqlSugarClient db = new SqlSugarClient(new ConnectionConfig()
            {
                ConnectionString = connectionString,//连接符字串
                DbType = DbType.SqlServer,
                IsAutoCloseConnection = true,
                MoreSettings = new ConnMoreSettings()
                {
                    SqlServerCodeFirstNvarchar = true,//建表字符串默认Nvarchar
                }
            });
            return db;
        }
    }
}
