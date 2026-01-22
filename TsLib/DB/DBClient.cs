using Microsoft.Extensions.Configuration;
using ParamLib;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.Common;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TsLib.DB.Sqlite;
using TsLib.DB.Sqlite.Entitys;
using TsLib.DB.SqlServer;

namespace TsLib.DB
{
    public abstract class DBClient
    {
        public ISqlSugarClient? client;

        private static IConfigurationRoot configuration;

        public DBClient()
        {
            client = CreateDBClient();

            // 如果第一次建库 插入初始化数据
            if (IsInitDB())
            {
                InsertInitData();
            }
        }

        public abstract bool IsInitDB();

        private void InsertInitData()
        {
            //client?.Insertable(new Table_User()
            //{
            //    Name = "admin",
            //    PassWD = "admin",
            //    Role = "管理员"
            //}).ExecuteCommand();
        }

        public abstract ISqlSugarClient CreateDBClient();

        public static DBClient GetInstance()
        {
            if (configuration == null)
            {
                var builder = new ConfigurationBuilder()
                .SetBasePath(Param.configPath)
                .AddJsonFile("appsetting.json", optional: false, reloadOnChange: true);

                configuration = builder.Build();
            }

            var provider = configuration.GetSection("DbConfig").GetSection("Provider").Value;

            if (!string.IsNullOrEmpty(provider))
            {
                if (provider.ToLower() == "sqlite")
                {
                    return new SqliteClient();
                }
                else
                {
                    return new SqlServerClient();
                }
            }
            else
            {
                return new SqliteClient();
            }
        }
    }
}
