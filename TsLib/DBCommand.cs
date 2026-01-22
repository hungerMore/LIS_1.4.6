using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;

using ParamLib;

namespace TsLib
{
    public class DBCommand
    {
        public SqlConnection? sqlConnection = null;
        public SqlDataReader? sdr = null;
        public bool IsOpen = false;

        public bool sqlConnectCheck(string conn)
        {
            bool connectFlag = false;

            Stopwatch sw = new Stopwatch();
            Thread t = new Thread(delegate ()
            {
                try
                {
                    using (SqlConnection connection = new SqlConnection(conn))
                    {

                        sw.Start();
                        connection.Open();

                        connectFlag = true;
                    }
                }
                catch (Exception)
                {
                }
            });
            t.IsBackground = true;
            t.Start();

            var timeout = TimeSpan.FromSeconds(3);
            while (!connectFlag && sw.Elapsed < timeout)
                t.Join(TimeSpan.FromMilliseconds(200));

            sw.Stop();

            return connectFlag;
        }

        public bool Open(string user, string password)
        {
            try
            {
                string connString = String.IsNullOrEmpty(Param.connString) ? "server=.;database=Test;uid=" + user + ";pwd=" + password + ";connect timeout=5" : Param.connString;

                bool isConnect = sqlConnectCheck(connString);
                if (isConnect)
                {
                    sqlConnection = new SqlConnection(connString);
                    sqlConnection.Open();
                    if (sqlConnection.State == ConnectionState.Open)
                    {
                        IsOpen = true;
                        return true;
                    }
                }
                else
                {
                    LogHelper.Event_LogShow("数据库连接失败!", LogLevel.Error);
                }
            }
            catch (Exception)
            {

            }

            return false;
        }

        public bool Open()
        {
            try
            {
                string connString = String.IsNullOrEmpty(Param.connString) ? "server=.;database=Test;uid=sa;pwd=tyzw081;connection timeout=5" : Param.connString;

                bool isConnect = sqlConnectCheck(connString);
                if (isConnect)
                {
                    sqlConnection = new SqlConnection(connString);
                    sqlConnection.Open();
                    if (sqlConnection.State == ConnectionState.Open)
                    {
                        IsOpen = true;
                        return true;
                    }
                }
                else
                {
                    LogHelper.Event_LogShow("数据库连接失败!", IsShowInUi:true , LogLevel.Error);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
                throw ex;
            }

            return false;
        }

        public bool Close()
        {
            try
            {
                if (sqlConnection?.State == ConnectionState.Open)
                {
                    sqlConnection.Close();
                    IsOpen = false;
                }
            }
            catch (Exception)
            {
                return false;
            }

            return true;
        }

        public bool Execute(string command)
        {
            try
            {
                SqlCommand? cmd = new()
                {
                    Connection = sqlConnection,
                    CommandText = command
                };
                sdr = cmd.ExecuteReader();
            }
            catch (Exception)
            {
                return false;
            }

            return true;
        }

        public bool ExecuteNonQuery(string sql)
        {

            bool res = true;

            if (!Open())
            {
                return false;
            }

            SqlCommand myCommand = new SqlCommand();
            myCommand.Connection = sqlConnection;

            try
            {

                myCommand.CommandText = sql;
                myCommand.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                res = false;
                throw ex;
            }
            finally
            {
                Close();
            }
            return res;
        }

        public bool ExecuteNonQuery(List<string> sqlList)
        {

            bool res = true;

            if (!Open())
            {
                return false;
            }

            SqlCommand myCommand = new SqlCommand();
            SqlTransaction myTrans;
            myTrans = sqlConnection.BeginTransaction();
            myCommand.Connection = sqlConnection;
            myCommand.Transaction = myTrans;

            try
            {
                foreach (var sql in sqlList)
                {
                    myCommand.CommandText = sql;
                    myCommand.ExecuteNonQuery();
                }
                myTrans.Commit();
            }
            catch (Exception ex)
            {
                res = false;
                myTrans.Rollback();
                throw ex;
            }
            finally
            {
                Close();
            }
            return res;
        }



        public DataSet ExecuteDataSet(string cmdText)
        {
            DataSet Ds = new DataSet();

            try
            {
                if (!Open())
                {
                    return null;
                }
                SqlCommand cmd = new() { Connection = sqlConnection, CommandType = CommandType.Text, CommandText = cmdText };
                SqlDataAdapter Da = new SqlDataAdapter(cmd);

                Da.Fill(Ds, "result");
            }
            catch (Exception Ex)
            {
                throw Ex;
            }
            finally
            {
                Close();
            }
            return Ds;
        }
    }
}
