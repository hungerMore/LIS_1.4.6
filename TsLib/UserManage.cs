using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

using ParamLib;
using TsLib.DB;
using TsLib.DB.Sqlite;
using TsLib.DB.Sqlite.Entitys;
using TsLib.DB.SqlServer;

namespace TsLib
{
    /// <summary>
    /// 用户管理
    /// </summary>
    public class UserManage
    {
        DBCommand? db;

        DBClient? dbClient;

        public UserManage()
        {
            db = new DBCommand();

            dbClient = DBClient.GetInstance();
        }

        /// <summary>
        ///获取所有用户信息
        /// </summary>
        public DataSet GetUserList()
        {
            try
            {
                string command = "select * from Table_User";

                return dbClient?.client?.Ado.GetDataSetAll(command);


                //return db?.ExecuteDataSet(command);

            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);

                Param.OnShowMessageBoxCallBack.Invoke("数据据库连接出错！");

            }

            return null;
        }



        public bool Update(List<string> sqlList)
        {
            bool res = true;
            try
            {
                try
                {

                    dbClient?.client?.Ado.BeginTran(System.Data.IsolationLevel.ReadCommitted); //重载指定事务的级别

                    foreach(var sql in sqlList)
                    {
                        dbClient?.client?.Ado.ExecuteCommand(sql);
                    }

                    //提交事务
                    dbClient?.client?.Ado.CommitTran();
                }
                catch (Exception ex)
                {
                    dbClient?.client?.Ado.RollbackTran();

                    res = false;
                    //db.RollbackTran();//回滚
                                      //throw ex;
                }

                res = true;

                //res = db.ExecuteNonQuery(sqlList);
            }
            catch (Exception ex)
            {
                res=false;
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }

            return res;
        }

        public bool Delete(string sql)
        {
            bool res = true;
            try
            {
                res = dbClient?.client?.Ado.ExecuteCommand(sql) > 0 ? true : false;

                //res = db.ExecuteNonQuery(sql);
            }
            catch (Exception ex)
            {
                res = false;
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }

            return res;
        }
    }

   
}
