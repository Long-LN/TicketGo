using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

/// <summary>
/// Summary description for DBHelper
/// 2009-08-08 11:24:05
/// </summary>
namespace DBHelpers
{
    public interface IDBHelper
    {
        string cnnString { get; set; }
        SqlConnection ConnectionToDB { get; set; }
        void Open();
        void Close();
        DataTable GetDataTable(SqlCommand sqlCommand);
        DataTable GetDataTable(SqlCommand sqlCommand, params SqlParameter[] Parameters);
        DataTable GetDataTable(string strSQL);
        DataTable GetDataTable(string strSQL, params SqlParameter[] Parameters);
        DataTable GetDataTable(string strSQL, int commandTimeout);
        DataTable GetDataTable(string strSQL, int commandTimeout, params SqlParameter[] Parameters);
        object ExecuteScalar(SqlCommand sqlCommand);
        object ExecuteScalar(SqlCommand sqlCommand, params SqlParameter[] Parameters);
        object ExecuteScalar(string strSQL);
        object ExecuteScalar(string strSQL, params SqlParameter[] Parameters);
        int ExecuteNonQuery(SqlCommand sqlCommand);
        int ExecuteNonQuery(SqlCommand sqlCommand, params SqlParameter[] Parameters);
        int ExecuteNonQuery(string strSQL);
        int ExecuteNonQuery(string strSQL, params SqlParameter[] Parameters);
        int ExecuteNonQuery(string strSQL, int commandTimeout);
        int ExecuteNonQuery(string strSQL, int commandTimeout, params SqlParameter[] Parameters);
        object ExecuteScalarSP(string SPName);
        object ExecuteScalarSP(string SPName, params SqlParameter[] Parameters);
        int ExecuteNonQuerySP(string SPName);
        int ExecuteNonQuerySP(string SPName, params SqlParameter[] Parameters);
        int ExecuteNonQuerySP(string SPName, int commandTimeout);
        int ExecuteNonQuerySP(string SPName, int commandTimeout, params SqlParameter[] Parameters);
        DataTable GetDataTableSP(string SPName);
        DataTable GetDataTableSP(string SPName, int timeOut, params SqlParameter[] Parameters);
        DataTable GetDataTableSP(string SPName, params SqlParameter[] Parameters);
        List<T> GetList<T>(SqlCommand sqlCommand);
        List<T> GetList<T>(SqlCommand sqlCommand, params SqlParameter[] Parameters);
        List<T> GetList<T>(string strSQL);
        List<T> GetList<T>(string strSQL, params SqlParameter[] Parameters);
        List<T> GetListSP<T>(string SPName);
        List<T> GetListSP<T>(string SPName, params SqlParameter[] Parameters);
        List<T> GetListSP<T>(string SPName, int commandTimeout, params SqlParameter[] Parameters);
        T GetInstance<T>(SqlCommand sqlCommand);
        T GetInstance<T>(SqlCommand sqlCommand, params SqlParameter[] Parameters);
        T GetInstance<T>(string strSQL);
        T GetInstance<T>(string strSQL, params SqlParameter[] Parameters);
        T GetInstanceSP<T>(string SPName);
        T GetInstanceSP<T>(string SPName, params SqlParameter[] Parameters);
        List<IList> GetMultipleListsSP(string SPName, params Type[] targetTypes);
        List<IList> GetMultipleListsSP(string SPName, Type[] targetTypes, params SqlParameter[] Parameters);
        List<IList> GetMultipleListsSP(string SPName, SqlParameter[] Parameters, params Type[] targetTypes);
    }

    public class DBHelper : IDBHelper
    {
        private string _cnnString = "";
        public string cnnString { get { return _cnnString; } set { _cnnString = value; } }

        /// <summary>
        /// Chuẩn hoá connection string
        /// </summary>
        public string FixCNN(string connStr, bool Pooling)
        {
            var aconnStr = connStr.Split(';');
            var sTemp = "";

            for (var i = 0; i < aconnStr.Length; i++)
            {
                if (aconnStr[i].ToLower().StartsWith("pooling=") ||
                    aconnStr[i].ToLower().StartsWith("min pool size=") ||
                    aconnStr[i].ToLower().StartsWith("max pool size=") ||
                    aconnStr[i].ToLower().StartsWith("connect timeout=")) continue;
                if (!aconnStr[i].Equals("")) sTemp += aconnStr[i] + ";";
            }
            return sTemp;
        }

        public DBHelper()
        {
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="connStr"></param>
        public DBHelper(string connStr)
        {
            _cnnString = connStr;
#if !BLUEGREEN
            Console.WriteLine("🧭 Đang chạy môi trường: " + Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"));
            Console.WriteLine("🔗 Connection string đang dùng: " + _cnnString);
#endif
        }
        public DBHelper(string connStr, int timeout)
        {
            _cnnString = connStr;
#if !BLUEGREEN
            Console.WriteLine("🧭 Đang chạy môi trường: " + Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"));
            Console.WriteLine("🔗 Connection string đang dùng: " + _cnnString);
#endif
        }


        /// <summary>
        /// 
        /// </summary>
        private SqlConnection _ConnectionToDB;
        public SqlConnection ConnectionToDB
        {
            get { return _ConnectionToDB; }
            set { _ConnectionToDB = value; }
        }


        /// <summary>
        /// 
        /// </summary>
        public void Open()
        {
            if (_cnnString == "")
            {
                throw new Exception("Connection String can not null");
            }
            _ConnectionToDB = OpenConnection();
        }


        /// <summary>
        /// 
        /// </summary>
        public void Close()
        {
            CloseConnection(_ConnectionToDB);
        }




        /// <summary>
        /// return an Open SqlConnection
        /// </summary>

        public SqlConnection OpenConnection(string connectionString)
        {
            try
            {
                _cnnString = connectionString;
                return OpenConnection();
            }
            catch (SqlException myException)
            {
                throw new Exception(myException.Message);
            }
        }





        /// <summary>
        /// return an Open SqlConnection
        /// </summary>
        public SqlConnection OpenConnection()
        {
            if (_cnnString == "")
            {
                throw new Exception("Connection String can not null");
            }

            SqlConnection mySqlConnection;

            try
            {
                mySqlConnection = new SqlConnection(FixCNN(_cnnString, true));
                mySqlConnection.Open();
                return mySqlConnection;
            }
            catch (Exception)
            {
                // De phong truong hop bi max pool thi se fix lai connection string pooling=false
                mySqlConnection = new SqlConnection(FixCNN(_cnnString, false));
                mySqlConnection.Open();
                return mySqlConnection;
                // throw (new Exception(myException.Message));
            }
        }





        /// <summary>
        /// close an SqlConnection
        /// </summary>
        public void CloseConnection(SqlConnection mySqlConnection)
        {
            try
            {
                if (mySqlConnection != null)
                {
                    if (mySqlConnection.State == ConnectionState.Open)
                    {
                        mySqlConnection.Close();
                    }
                }
            }
            catch (SqlException myException)
            {
                throw new Exception(myException.Message);
            }
        }





        # region GetDataTable
        public DataTable GetDataTable(SqlCommand sqlCommand)
        {
            SqlConnection conn = null;
            try
            {
                if (_ConnectionToDB == null)
                {
                    conn = OpenConnection();
                    sqlCommand.Connection = conn;
                }
                else
                {
                    sqlCommand.Connection = _ConnectionToDB;
                }
                var myDataAdapter = new SqlDataAdapter(sqlCommand);
                var dt = new DataTable();
                myDataAdapter.Fill(dt);
                myDataAdapter.Dispose();
                return dt;
            }
            catch (SqlException myException)
            {
                throw new Exception(myException.Message);
            }
            finally
            {
                if (conn != null)
                {
                    CloseConnection(conn);
                }
            }
        }

        public DataTable GetDataTable(SqlCommand sqlCommand, params SqlParameter[] Parameters)
        {
            sqlCommand.Parameters.AddRange(Parameters);
            return GetDataTable(sqlCommand);
        }

        public DataTable GetDataTable(string strSQL)
        {
            var sqlCommand = new SqlCommand(strSQL);
            return GetDataTable(sqlCommand);
        }

        public DataTable GetDataTable(string strSQL, params SqlParameter[] Parameters)
        {
            var sqlCommand = new SqlCommand(strSQL);
            return GetDataTable(sqlCommand, Parameters);
        }

        public DataTable GetDataTable(string strSQL, int commandTimeout)
        {
            var sqlCommand = new SqlCommand(strSQL);
            sqlCommand.CommandTimeout = commandTimeout;
            return GetDataTable(sqlCommand);
        }

        public DataTable GetDataTable(string strSQL, int commandTimeout, params SqlParameter[] Parameters)
        {
            var sqlCommand = new SqlCommand(strSQL);
            sqlCommand.CommandTimeout = commandTimeout;
            return GetDataTable(sqlCommand, Parameters);
        }
        #endregion

        # region ExecuteScalar
        public object ExecuteScalar(SqlCommand sqlCommand)
        {
            SqlConnection conn = null;
            try
            {
                if (_ConnectionToDB == null)
                {
                    conn = OpenConnection();
                    sqlCommand.Connection = conn;
                }
                else
                {
                    sqlCommand.Connection = _ConnectionToDB;
                }
                return sqlCommand.ExecuteScalar();
            }
            catch (SqlException myException)
            {
                throw new Exception(myException.Message);
            }
            finally
            {
                if (conn != null)
                {
                    CloseConnection(conn);
                }
            }
        }

        public object ExecuteScalar(SqlCommand sqlCommand, params SqlParameter[] Parameters)
        {
            sqlCommand.Parameters.AddRange(Parameters);
            return ExecuteScalar(sqlCommand);
        }

        public object ExecuteScalar(string strSQL)
        {
            var sqlCommand = new SqlCommand(strSQL);
            return ExecuteScalar(sqlCommand);
        }

        public object ExecuteScalar(string strSQL, params SqlParameter[] Parameters)
        {
            var sqlCommand = new SqlCommand(strSQL);
            return ExecuteScalar(sqlCommand, Parameters);
        }
        #endregion

        # region ExecuteNonQuery
        public int ExecuteNonQuery(SqlCommand sqlCommand)
        {
            SqlConnection conn = null;
            try
            {
                if (_ConnectionToDB == null)
                {
                    conn = OpenConnection();
                    sqlCommand.Connection = conn;
                }
                else
                {
                    sqlCommand.Connection = _ConnectionToDB;
                }
                return sqlCommand.ExecuteNonQuery();
            }
            catch (SqlException myException)
            {
                throw new Exception(myException.Message);
            }
            finally
            {
                if (conn != null)
                {
                    CloseConnection(conn);
                }
            }
        }

        public int ExecuteNonQuery(SqlCommand sqlCommand, params SqlParameter[] Parameters)
        {
            sqlCommand.Parameters.AddRange(Parameters);
            return ExecuteNonQuery(sqlCommand);
        }

        public int ExecuteNonQuery(string strSQL)
        {
            var sqlCommand = new SqlCommand(strSQL);
            return ExecuteNonQuery(sqlCommand);
        }

        public int ExecuteNonQuery(string strSQL, params SqlParameter[] Parameters)
        {
            var sqlCommand = new SqlCommand(strSQL);
            return ExecuteNonQuery(sqlCommand, Parameters);
        }


        public int ExecuteNonQuery(string strSQL, int commandTimeout)
        {
            var sqlCommand = new SqlCommand(strSQL);
            sqlCommand.CommandTimeout = commandTimeout;
            return ExecuteNonQuery(sqlCommand);
        }

        public int ExecuteNonQuery(string strSQL, int commandTimeout, params SqlParameter[] Parameters)
        {
            var sqlCommand = new SqlCommand(strSQL);
            sqlCommand.CommandTimeout = commandTimeout;
            return ExecuteNonQuery(sqlCommand, Parameters);
        }


        #endregion

        #region ExecuteScalarSP
        public object ExecuteScalarSP(string SPName)
        {
            var sqlCommand = new SqlCommand(SPName) { CommandType = CommandType.StoredProcedure };
            return ExecuteScalar(sqlCommand);
        }

        public object ExecuteScalarSP(string SPName, params SqlParameter[] Parameters)
        {
            var sqlCommand = new SqlCommand(SPName) { CommandType = CommandType.StoredProcedure };
            return ExecuteScalar(sqlCommand, Parameters);
        }
        #endregion

        #region ExecuteNonQuerySP
        public int ExecuteNonQuerySP(string SPName)
        {
            var sqlCommand = new SqlCommand(SPName) { CommandType = CommandType.StoredProcedure };
            return ExecuteNonQuery(sqlCommand);
        }

        public int ExecuteNonQuerySP(string SPName, params SqlParameter[] Parameters)
        {
            var sqlCommand = new SqlCommand(SPName) { CommandType = CommandType.StoredProcedure };
            return ExecuteNonQuery(sqlCommand, Parameters);
        }

        public int ExecuteNonQuerySP(string SPName, int commandTimeout)
        {
            var sqlCommand = new SqlCommand(SPName) { CommandType = CommandType.StoredProcedure, CommandTimeout = commandTimeout };
            return ExecuteNonQuery(sqlCommand);
        }

        public int ExecuteNonQuerySP(string SPName, int commandTimeout, params SqlParameter[] Parameters)
        {
            var sqlCommand = new SqlCommand(SPName) { CommandType = CommandType.StoredProcedure, CommandTimeout = commandTimeout };
            return ExecuteNonQuery(sqlCommand, Parameters);
        }
        #endregion

        #region GetDataTableSP
        public DataTable GetDataTableSP(string SPName)
        {
            var sqlCommand = new SqlCommand(SPName) { CommandType = CommandType.StoredProcedure };
            return GetDataTable(sqlCommand);
        }

        public DataTable GetDataTableSP(string SPName, int timeOut, params SqlParameter[] Parameters)
        {
            var sqlCommand = new SqlCommand(SPName) { CommandType = CommandType.StoredProcedure, CommandTimeout = timeOut };
            return GetDataTable(sqlCommand, Parameters);
        }

        public DataTable GetDataTableSP(string SPName, params SqlParameter[] Parameters)
        {
            var sqlCommand = new SqlCommand(SPName) { CommandType = CommandType.StoredProcedure };
            return GetDataTable(sqlCommand, Parameters);
        }
        #endregion

        #region[ListGenerate]
        public List<T> GetList<T>(SqlCommand sqlCommand)
        {
            try
            {
                //sqlCommand.CommandTimeout = 50;
                sqlCommand.Connection = _ConnectionToDB ?? OpenConnection();
                var dr = sqlCommand.ExecuteReader();
                if (dr == null || dr.FieldCount == 0) return null;
                var fCount = dr.FieldCount;
                var m_Type = typeof(T);
                var l_Property = m_Type.GetProperties();
                object obj;
                var m_List = new List<T>();
                string pName;
                while (dr.Read())
                {
                    obj = Activator.CreateInstance(m_Type);
                    for (var i = 0; i < fCount; i++)
                    {
                        pName = dr.GetName(i);
                        try
                        {
                            if (l_Property.Where(a => a.Name == pName).Select(a => a.Name).Count() <= 0) continue;
                            if (dr[i] != DBNull.Value)
                            {
                                m_Type.GetProperty(pName).SetValue(obj, dr[i], null);
                            }
                            else
                            {
                                m_Type.GetProperty(pName).SetValue(obj, null, null);
                            }
                        }
                        catch (Exception ex)
                        {
                            throw new Exception($"(PropertyName: {pName}): {ex.Message}");
                        }
                    }
                    m_List.Add((T)obj);
                }
                dr.Close();
                return m_List;
            }
            catch (SqlException myException)
            {
                throw new Exception(myException.Message);
            }
            finally
            {

                CloseConnection(sqlCommand.Connection);

            }
        }

        public List<T> GetList<T>(SqlCommand sqlCommand, params SqlParameter[] Parameters)
        {
            sqlCommand.Parameters.AddRange(Parameters);
            return GetList<T>(sqlCommand);
        }

        public List<T> GetList<T>(string strSQL)
        {
            var sqlCommand = new SqlCommand(strSQL);
            return GetList<T>(sqlCommand);
        }

        public List<T> GetList<T>(string strSQL, params SqlParameter[] Parameters)
        {
            var sqlCommand = new SqlCommand(strSQL);
            sqlCommand.Parameters.AddRange(Parameters);
            return GetList<T>(sqlCommand);
        }
        public List<List<T>> GetMultipleLists<T>(SqlCommand sqlCommand, params SqlParameter[] Parameters)
        {
            sqlCommand.Parameters.AddRange(Parameters);
            return GetMultipleLists<T>(sqlCommand);
        }

        public List<IList> GetMultipleLists(SqlCommand sqlCommand, SqlParameter[] Parameters, params Type[] targetTypes)
        {
            sqlCommand.Parameters.AddRange(Parameters);
            return GetMultipleLists(sqlCommand, targetTypes);
        }
        /// <summary>
        /// Trường hợp các Result Set có cùng kiểu dữ liệu T
        /// </summary>
        public List<List<T>> GetMultipleLists<T>(SqlCommand sqlCommand)
        {
            var results = GetMultipleLists(sqlCommand, typeof(T));
            return results.Select(x => x.Cast<T>().ToList()).ToList();
        }

        /// <summary>
        /// Trường hợp mỗi Result Set trả về một kiểu dữ liệu khác nhau.
        /// Trả về List các IList (Ví dụ: kết quả có thể chứa List<User>, List<Order>,...)
        /// </summary>
        /// <param name="sqlCommand">Lệnh SQL thực thi</param>
        /// <param name="targetTypes">Danh sách các kiểu dữ liệu tương ứng với từng Result Set (theo thứ tự)</param>
        public List<IList> GetMultipleLists(SqlCommand sqlCommand, params Type[] targetTypes)
        {
            var masterList = new List<IList>();

            try
            {
                sqlCommand.Connection = _ConnectionToDB ?? OpenConnection();
                if (sqlCommand.Connection.State == ConnectionState.Closed) sqlCommand.Connection.Open();

                using (var dr = sqlCommand.ExecuteReader())
                {
                    if (dr == null) return null;

                    int resultSetIndex = 0;

                    do
                    {
                        // Lấy kiểu dữ liệu đích cho Result Set hiện tại
                        // Nếu số lượng targetTypes ít hơn số Result Set thực tế, mặc định dùng kiểu cuối cùng hoặc object
                        Type currentType = (resultSetIndex < targetTypes.Length) ? targetTypes[resultSetIndex] : typeof(object);

                        var listType = typeof(List<>).MakeGenericType(currentType);
                        var currentList = (IList)Activator.CreateInstance(listType);

                        var properties = currentType.GetProperties();
                        var fCount = dr.FieldCount;

                        if (fCount > 0)
                        {
                            // Mapping cache cho Result Set hiện tại
                            var columnMap = new PropertyInfo[fCount];
                            for (int i = 0; i < fCount; i++)
                            {
                                var colName = dr.GetName(i);
                                columnMap[i] = properties.FirstOrDefault(p => p.Name.Equals(colName, StringComparison.OrdinalIgnoreCase));
                            }

                            while (dr.Read())
                            {
                                var obj = Activator.CreateInstance(currentType);

                                for (int i = 0; i < fCount; i++)
                                {
                                    var prop = columnMap[i];
                                    if (prop == null) continue;

                                    try
                                    {
                                        object val = dr.GetValue(i);
                                        if (val != DBNull.Value)
                                        {
                                            prop.SetValue(obj, val, null);
                                        }
                                        else
                                        {
                                            prop.SetValue(obj, null, null);
                                        }
                                    }
                                    catch (Exception ex)
                                    {
                                        throw new Exception($"(Type: {currentType.Name}, Property: {prop.Name}): {ex.Message}");
                                    }
                                }
                                currentList.Add(obj);
                            }
                        }

                        masterList.Add(currentList);
                        resultSetIndex++;

                    } while (dr.NextResult());
                }

                return masterList;
            }
            catch (SqlException myException)
            {
                throw new Exception("SQL Error: " + myException.Message);
            }
            catch (Exception ex)
            {
                throw new Exception("General Error: " + ex.Message);
            }
            finally
            {
                CloseConnection(sqlCommand.Connection);
            }
        }
        #endregion

        #region[ListGenerateSP]
        public List<T> GetListSP<T>(string SPName)
        {
            var sqlCommand = new SqlCommand(SPName) { CommandType = CommandType.StoredProcedure };
            return GetList<T>(sqlCommand);
        }

        public List<T> GetListSP<T>(string SPName, params SqlParameter[] Parameters)
        {
            var sqlCommand = new SqlCommand(SPName) { CommandType = CommandType.StoredProcedure };
            return GetList<T>(sqlCommand, Parameters);
        }


        public List<T> GetListSP<T>(string SPName, int commandTimeout, params SqlParameter[] Parameters)
        {
            var sqlCommand = new SqlCommand(SPName) { CommandType = CommandType.StoredProcedure, CommandTimeout = commandTimeout };
            return GetList<T>(sqlCommand, Parameters);
        }

        public List<IList> GetMultipleListsSP(string SPName, params Type[] targetTypes)
        {
            var sqlCommand = new SqlCommand(SPName) { CommandType = CommandType.StoredProcedure };
            return GetMultipleLists(sqlCommand, targetTypes);
        }
        public List<IList> GetMultipleListsSP(string SPName, Type[] targetTypes, params SqlParameter[] Parameters)
        {
            var sqlCommand = new SqlCommand(SPName) { CommandType = CommandType.StoredProcedure };
            return GetMultipleLists(sqlCommand, Parameters, targetTypes);
        }

        public List<IList> GetMultipleListsSP(string SPName, SqlParameter[] Parameters, params Type[] targetTypes)
        {
            var sqlCommand = new SqlCommand(SPName) { CommandType = CommandType.StoredProcedure };
            return GetMultipleLists(sqlCommand, Parameters, targetTypes);
        }
        #endregion

        #region[GetInstance]
        public T GetInstance<T>(SqlCommand sqlCommand)
        {
            try
            {
                T temp = default;

                sqlCommand.Connection = _ConnectionToDB ?? OpenConnection();
                var dr = sqlCommand.ExecuteReader();
                if (dr.Read())
                {
                    var fCount = dr.FieldCount;
                    var m_Type = typeof(T);
                    var l_Property = m_Type.GetProperties();
                    object obj;
                    var m_List = new List<T>();
                    string pName;

                    obj = Activator.CreateInstance(m_Type);
                    for (var i = 0; i < fCount; i++)
                    {
                        pName = dr.GetName(i);
                        if (l_Property.Where(a => a.Name == pName).Select(a => a.Name).Count() <= 0) continue;
                        try
                        {
                            if (dr[i] != DBNull.Value)
                            {
                                m_Type.GetProperty(pName).SetValue(obj, dr[i], null);
                            }
                            else
                            {
                                m_Type.GetProperty(pName).SetValue(obj, null, null);
                            }
                        }
                        catch (Exception ex)
                        {
                            throw new Exception($"(PropertyName: {pName}): {ex.Message}");
                        }

                    }
                    dr.Close();
                    return (T)obj;
                }
                else
                {
                    return temp;
                }
            }
            catch (SqlException myException)
            {
                throw new Exception(myException.Message);
            }
            finally
            {
                CloseConnection(sqlCommand.Connection);
            }
        }

        public T GetInstance<T>(SqlCommand sqlCommand, params SqlParameter[] Parameters)
        {
            sqlCommand.Parameters.AddRange(Parameters);
            return GetInstance<T>(sqlCommand);
        }

        public T GetInstance<T>(string strSQL)
        {
            var sqlCommand = new SqlCommand(strSQL);
            return GetInstance<T>(sqlCommand);
        }

        public T GetInstance<T>(string strSQL, params SqlParameter[] Parameters)
        {
            var sqlCommand = new SqlCommand(strSQL);
            sqlCommand.Parameters.AddRange(Parameters);
            return GetInstance<T>(sqlCommand);
        }
        #endregion

        #region[GetInstanceSP]
        public T GetInstanceSP<T>(string SPName)
        {
            var sqlCommand = new SqlCommand(SPName) { CommandType = CommandType.StoredProcedure };
            return GetInstance<T>(sqlCommand);
        }

        public T GetInstanceSP<T>(string SPName, params SqlParameter[] Parameters)
        {
            var sqlCommand = new SqlCommand(SPName) { CommandType = CommandType.StoredProcedure };
            return GetInstance<T>(sqlCommand, Parameters);
        }
        #endregion

    }

    public class BulkInsert<T> where T : class
    {
        private readonly string _connectionString;
        private readonly string _tableName;
        private readonly IEnumerable<string>? _excludedPropertyNames;
        private readonly int _batchSize;
        private readonly IEnumerable<T> _data;
        private readonly DataTable _dataTable;

        /// <summary>
        /// Initializes a new instance of the <see cref="BulkInsert{T}"/> class.
        /// </summary>
        /// <param name="connectionString">The connection string.</param>
        /// <param name="tableName">Name of the table.</param>
        /// <param name="data">The data.</param>
        /// <param name="excludedPropertyNames">The excluded property names.</param>
        /// <param name="batchSize">Size of the batch.</param>
        public BulkInsert(
            string connectionString,
            string tableName,
            IEnumerable<T> data,
            IEnumerable<string>? excludedPropertyNames,
            int batchSize = 1000)
        {
            if (string.IsNullOrEmpty(connectionString)) throw new ArgumentNullException(nameof(connectionString));
            if (string.IsNullOrEmpty(tableName)) throw new ArgumentNullException(nameof(tableName));
            if (data == null) throw new ArgumentNullException(nameof(data));
            if (batchSize <= 0) throw new ArgumentOutOfRangeException(nameof(batchSize));

            _connectionString = connectionString;
            _tableName = tableName;
            _batchSize = batchSize;
            _data = data;
            _excludedPropertyNames = excludedPropertyNames ?? new List<string>();
            _dataTable = CreateCustomDataTable();
        }

        /// <summary>
        /// Inserts the data with a bulk copy inside a transaction.
        /// </summary>
        public async Task<string> InsertAsync()
        {
            var returnData = "OK";
            await using var connection = new SqlConnection(_connectionString);
            connection.Open();
            var transaction = connection.BeginTransaction();

            using (var bulkCopy = new SqlBulkCopy(connection, SqlBulkCopyOptions.Default | SqlBulkCopyOptions.KeepIdentity, transaction))
            {
                bulkCopy.BatchSize = _batchSize;
                bulkCopy.DestinationTableName = _tableName;

                // Let's fix tons of mapping issues by
                // Setting the column mapping in SqlBulkCopy instance:
                foreach (DataColumn dataColumn in _dataTable.Columns)
                {
                    bulkCopy.ColumnMappings.Add(dataColumn.ColumnName, dataColumn.ColumnName);
                }

                try
                {
                    await bulkCopy.WriteToServerAsync(_dataTable);
                }
                catch (Exception ex)
                {
                    returnData = ex.ToString();
                    await transaction.RollbackAsync();
                    await connection.CloseAsync();
                }
            }

            transaction.Commit();
            return returnData;
        }

        /// <summary>
        /// Creates the custom data table.
        /// </summary>
        private DataTable CreateCustomDataTable()
        {
            var properties = TypeDescriptor.GetProperties(typeof(T));
            var table = new DataTable();
            foreach (PropertyDescriptor prop in properties)
            {
                // Just include the not excluded columns
                if (_excludedPropertyNames != null && _excludedPropertyNames.All(epn => epn != prop.Name))
                {
                    table.Columns.Add(prop.Name, Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType);
                }
            }
            foreach (T item in _data)
            {
                var row = table.NewRow();
                foreach (PropertyDescriptor prop in properties)
                {
                    // Just include the values in not excluded properties
                    if (_excludedPropertyNames != null && _excludedPropertyNames.All(epn => epn != prop.Name))
                    {
                        row[prop.Name] = prop.GetValue(item) ?? DBNull.Value;
                    }
                }
                table.Rows.Add(row);
            }
            return table;
        }

    }
}
