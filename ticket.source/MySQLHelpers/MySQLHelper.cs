#nullable disable

using MySqlConnector;
using System.Collections;
using System.ComponentModel;
using System.Data;
using System.Data.Common;
using System.Reflection;

namespace MySQLHelpers
{
    public interface IMySQLHelper
    {
        string cnnString { get; set; }
        MySqlConnection ConnectionToDB { get; set; }
        void Open();
        void Close();
        DataTable GetDataTable(MySqlCommand mySqlCommand);
        DataTable GetDataTable(MySqlCommand mySqlCommand, params MySqlParameter[] Parameters);
        DataTable GetDataTable(string strSQL);
        DataTable GetDataTable(string strSQL, params MySqlParameter[] Parameters);
        DataTable GetDataTable(string strSQL, int commandTimeout);
        DataTable GetDataTable(string strSQL, int commandTimeout, params MySqlParameter[] Parameters);
        object ExecuteScalar(MySqlCommand mySqlCommand);
        object ExecuteScalar(MySqlCommand mySqlCommand, params MySqlParameter[] Parameters);
        object ExecuteScalar(string strSQL);
        object ExecuteScalar(string strSQL, params MySqlParameter[] Parameters);
        int ExecuteNonQuery(MySqlCommand mySqlCommand);
        int ExecuteNonQuery(MySqlCommand mySqlCommand, params MySqlParameter[] Parameters);
        int ExecuteNonQuery(string strSQL);
        int ExecuteNonQuery(string strSQL, params MySqlParameter[] Parameters);
        int ExecuteNonQuery(string strSQL, int commandTimeout);
        int ExecuteNonQuery(string strSQL, int commandTimeout, params MySqlParameter[] Parameters);
        object ExecuteScalarSP(string SPName);
        object ExecuteScalarSP(string SPName, params MySqlParameter[] Parameters);
        int ExecuteNonQuerySP(string SPName);
        int ExecuteNonQuerySP(string SPName, params MySqlParameter[] Parameters);
        int ExecuteNonQuerySP(string SPName, int commandTimeout);
        int ExecuteNonQuerySP(string SPName, int commandTimeout, params MySqlParameter[] Parameters);
        Task<int> ExecuteNonQuerySPAsync(string SPName, int commandTimeout, CancellationToken cancellationToken, params MySqlParameter[] Parameters);
        DataTable GetDataTableSP(string SPName);
        DataTable GetDataTableSP(string SPName, int timeOut, params MySqlParameter[] Parameters);
        DataTable GetDataTableSP(string SPName, params MySqlParameter[] Parameters);
        List<T> GetList<T>(MySqlCommand mySqlCommand);
        List<T> GetList<T>(MySqlCommand mySqlCommand, params MySqlParameter[] Parameters);
        List<T> GetList<T>(string strSQL);
        List<T> GetList<T>(string strSQL, params MySqlParameter[] Parameters);
        List<T> GetListSP<T>(string SPName);
        List<T> GetListSP<T>(string SPName, params MySqlParameter[] Parameters);
        List<T> GetListSP<T>(string SPName, int commandTimeout, params MySqlParameter[] Parameters);
        Task<List<T>> GetListSPAsync<T>(string SPName, int commandTimeout, CancellationToken cancellationToken, params MySqlParameter[] Parameters);
        Task<List<IList>> GetMultipleListsSPAsync(string SPName, int commandTimeout, CancellationToken cancellationToken,
            Type[] targetTypes, params MySqlParameter[] Parameters);
        T GetInstance<T>(MySqlCommand mySqlCommand);
        T GetInstance<T>(MySqlCommand mySqlCommand, params MySqlParameter[] Parameters);
        T GetInstance<T>(string strSQL);
        T GetInstance<T>(string strSQL, params MySqlParameter[] Parameters);
        T GetInstanceSP<T>(string SPName);
        T GetInstanceSP<T>(string SPName, params MySqlParameter[] Parameters);
        List<IList> GetMultipleListsSP(string SPName, params Type[] targetTypes);
        List<IList> GetMultipleListsSP(string SPName, Type[] targetTypes, params MySqlParameter[] Parameters);
        List<IList> GetMultipleListsSP(string SPName, MySqlParameter[] Parameters, params Type[] targetTypes);
    }

    public class MySQLHelper : IMySQLHelper
    {
        private string _localConnectionString = "";
        private string _cnnString
        {
            get
            {
                LocalMySqlGuard.Validate(_localConnectionString);
                return _localConnectionString;
            }
            set
            {
                LocalMySqlGuard.Validate(value);
                _localConnectionString = value;
            }
        }
        public string cnnString { get { return _cnnString; } set { _cnnString = value; } }

        public string FixCNN(string connStr, bool Pooling)
        {
            var aconnStr = connStr.Split(';');
            var sTemp = "";

            for (var i = 0; i < aconnStr.Length; i++)
            {
                var item = aconnStr[i].ToLower();
                if (item.StartsWith("pooling=") ||
                    item.StartsWith("minimum pool size=") ||
                    item.StartsWith("maximum pool size=") ||
                    item.StartsWith("min pool size=") ||
                    item.StartsWith("max pool size=") ||
                    item.StartsWith("connection timeout=") ||
                    item.StartsWith("connect timeout=")) continue;
                if (!aconnStr[i].Equals("")) sTemp += aconnStr[i] + ";";
            }

            return Pooling ? sTemp : sTemp + "Pooling=false;";
        }

        public MySQLHelper()
        {
        }

        public MySQLHelper(string connStr)
        {
            _cnnString = connStr;
#if !BLUEGREEN
            Console.WriteLine("Dang chay moi truong: " + Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"));
#endif
        }

        public MySQLHelper(string connStr, int timeout)
        {
            _cnnString = connStr;
#if !BLUEGREEN
            Console.WriteLine("Dang chay moi truong: " + Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"));
#endif
        }

        private MySqlConnection _localConnectionToDb;
        private MySqlConnection _ConnectionToDB
        {
            get
            {
                if (_localConnectionToDb != null)
                {
                    LocalMySqlGuard.Validate(_localConnectionToDb.ConnectionString);
                }
                return _localConnectionToDb;
            }
            set
            {
                if (value != null)
                {
                    LocalMySqlGuard.Validate(value.ConnectionString);
                }
                _localConnectionToDb = value;
            }
        }
        public MySqlConnection ConnectionToDB
        {
            get { return _ConnectionToDB; }
            set { _ConnectionToDB = value; }
        }

        public void Open()
        {
            if (_cnnString == "")
            {
                throw new Exception("Connection String can not null");
            }
            _ConnectionToDB = OpenConnection();
        }

        public void Close()
        {
            CloseConnection(_ConnectionToDB);
        }

        public MySqlConnection OpenConnection(string connectionString)
        {
            try
            {
                _cnnString = connectionString;
                return OpenConnection();
            }
            catch (MySqlException myException)
            {
                throw new Exception(myException.Message);
            }
        }

        public MySqlConnection OpenConnection()
        {
            if (_cnnString == "")
            {
                throw new Exception("Connection String can not null");
            }

            MySqlConnection mySqlConnection;

            try
            {
                mySqlConnection = new MySqlConnection(FixCNN(_cnnString, true));
                mySqlConnection.Open();
                return mySqlConnection;
            }
            catch (Exception)
            {
                mySqlConnection = new MySqlConnection(FixCNN(_cnnString, false));
                mySqlConnection.Open();
                return mySqlConnection;
            }
        }

        public void CloseConnection(MySqlConnection mySqlConnection)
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
            catch (MySqlException myException)
            {
                throw new Exception(myException.Message);
            }
        }

        public DataTable GetDataTable(MySqlCommand mySqlCommand)
        {
            MySqlConnection conn = null;
            try
            {
                if (_ConnectionToDB == null)
                {
                    conn = OpenConnection();
                    mySqlCommand.Connection = conn;
                }
                else
                {
                    mySqlCommand.Connection = _ConnectionToDB;
                }
                var myDataAdapter = new MySqlDataAdapter(mySqlCommand);
                var dt = new DataTable();
                myDataAdapter.Fill(dt);
                myDataAdapter.Dispose();
                return dt;
            }
            catch (MySqlException myException)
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

        public DataTable GetDataTable(MySqlCommand mySqlCommand, params MySqlParameter[] Parameters)
        {
            mySqlCommand.Parameters.AddRange(Parameters);
            return GetDataTable(mySqlCommand);
        }

        public DataTable GetDataTable(string strSQL)
        {
            var mySqlCommand = new MySqlCommand(strSQL);
            return GetDataTable(mySqlCommand);
        }

        public DataTable GetDataTable(string strSQL, params MySqlParameter[] Parameters)
        {
            var mySqlCommand = new MySqlCommand(strSQL);
            return GetDataTable(mySqlCommand, Parameters);
        }

        public DataTable GetDataTable(string strSQL, int commandTimeout)
        {
            var mySqlCommand = new MySqlCommand(strSQL);
            mySqlCommand.CommandTimeout = commandTimeout;
            return GetDataTable(mySqlCommand);
        }

        public DataTable GetDataTable(string strSQL, int commandTimeout, params MySqlParameter[] Parameters)
        {
            var mySqlCommand = new MySqlCommand(strSQL);
            mySqlCommand.CommandTimeout = commandTimeout;
            return GetDataTable(mySqlCommand, Parameters);
        }

        public object ExecuteScalar(MySqlCommand mySqlCommand)
        {
            MySqlConnection conn = null;
            try
            {
                if (_ConnectionToDB == null)
                {
                    conn = OpenConnection();
                    mySqlCommand.Connection = conn;
                }
                else
                {
                    mySqlCommand.Connection = _ConnectionToDB;
                }
                return mySqlCommand.ExecuteScalar();
            }
            catch (MySqlException myException)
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

        public object ExecuteScalar(MySqlCommand mySqlCommand, params MySqlParameter[] Parameters)
        {
            mySqlCommand.Parameters.AddRange(Parameters);
            return ExecuteScalar(mySqlCommand);
        }

        public object ExecuteScalar(string strSQL)
        {
            var mySqlCommand = new MySqlCommand(strSQL);
            return ExecuteScalar(mySqlCommand);
        }

        public object ExecuteScalar(string strSQL, params MySqlParameter[] Parameters)
        {
            var mySqlCommand = new MySqlCommand(strSQL);
            return ExecuteScalar(mySqlCommand, Parameters);
        }

        public int ExecuteNonQuery(MySqlCommand mySqlCommand)
        {
            MySqlConnection conn = null;
            try
            {
                if (_ConnectionToDB == null)
                {
                    conn = OpenConnection();
                    mySqlCommand.Connection = conn;
                }
                else
                {
                    mySqlCommand.Connection = _ConnectionToDB;
                }
                return mySqlCommand.ExecuteNonQuery();
            }
            catch (MySqlException myException)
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

        public int ExecuteNonQuery(MySqlCommand mySqlCommand, params MySqlParameter[] Parameters)
        {
            mySqlCommand.Parameters.AddRange(Parameters);
            return ExecuteNonQuery(mySqlCommand);
        }

        public int ExecuteNonQuery(string strSQL)
        {
            var mySqlCommand = new MySqlCommand(strSQL);
            return ExecuteNonQuery(mySqlCommand);
        }

        public int ExecuteNonQuery(string strSQL, params MySqlParameter[] Parameters)
        {
            var mySqlCommand = new MySqlCommand(strSQL);
            return ExecuteNonQuery(mySqlCommand, Parameters);
        }

        public int ExecuteNonQuery(string strSQL, int commandTimeout)
        {
            var mySqlCommand = new MySqlCommand(strSQL);
            mySqlCommand.CommandTimeout = commandTimeout;
            return ExecuteNonQuery(mySqlCommand);
        }

        public int ExecuteNonQuery(string strSQL, int commandTimeout, params MySqlParameter[] Parameters)
        {
            var mySqlCommand = new MySqlCommand(strSQL);
            mySqlCommand.CommandTimeout = commandTimeout;
            return ExecuteNonQuery(mySqlCommand, Parameters);
        }

        public object ExecuteScalarSP(string SPName)
        {
            var mySqlCommand = new MySqlCommand(SPName) { CommandType = CommandType.StoredProcedure };
            return ExecuteScalar(mySqlCommand);
        }

        public object ExecuteScalarSP(string SPName, params MySqlParameter[] Parameters)
        {
            var mySqlCommand = new MySqlCommand(SPName) { CommandType = CommandType.StoredProcedure };
            return ExecuteScalar(mySqlCommand, Parameters);
        }

        public int ExecuteNonQuerySP(string SPName)
        {
            var mySqlCommand = new MySqlCommand(SPName) { CommandType = CommandType.StoredProcedure };
            return ExecuteNonQuery(mySqlCommand);
        }

        public int ExecuteNonQuerySP(string SPName, params MySqlParameter[] Parameters)
        {
            var mySqlCommand = new MySqlCommand(SPName) { CommandType = CommandType.StoredProcedure };
            return ExecuteNonQuery(mySqlCommand, Parameters);
        }

        public int ExecuteNonQuerySP(string SPName, int commandTimeout)
        {
            var mySqlCommand = new MySqlCommand(SPName) { CommandType = CommandType.StoredProcedure, CommandTimeout = commandTimeout };
            return ExecuteNonQuery(mySqlCommand);
        }

        public int ExecuteNonQuerySP(string SPName, int commandTimeout, params MySqlParameter[] Parameters)
        {
            var mySqlCommand = new MySqlCommand(SPName) { CommandType = CommandType.StoredProcedure, CommandTimeout = commandTimeout };
            return ExecuteNonQuery(mySqlCommand, Parameters);
        }

        public async Task<int> ExecuteNonQuerySPAsync(string SPName, int commandTimeout, CancellationToken cancellationToken, params MySqlParameter[] Parameters)
        {
            await using var connection = new MySqlConnection(cnnString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new MySqlCommand(SPName, connection)
            {
                CommandType = CommandType.StoredProcedure,
                CommandTimeout = commandTimeout
            };
            command.Parameters.AddRange(Parameters);
            return await command.ExecuteNonQueryAsync(cancellationToken);
        }

        public DataTable GetDataTableSP(string SPName)
        {
            var mySqlCommand = new MySqlCommand(SPName) { CommandType = CommandType.StoredProcedure };
            return GetDataTable(mySqlCommand);
        }

        public DataTable GetDataTableSP(string SPName, int timeOut, params MySqlParameter[] Parameters)
        {
            var mySqlCommand = new MySqlCommand(SPName) { CommandType = CommandType.StoredProcedure, CommandTimeout = timeOut };
            return GetDataTable(mySqlCommand, Parameters);
        }

        public DataTable GetDataTableSP(string SPName, params MySqlParameter[] Parameters)
        {
            var mySqlCommand = new MySqlCommand(SPName) { CommandType = CommandType.StoredProcedure };
            return GetDataTable(mySqlCommand, Parameters);
        }

        public List<T> GetList<T>(MySqlCommand mySqlCommand)
        {
            try
            {
                mySqlCommand.Connection = _ConnectionToDB ?? OpenConnection();
                var dr = mySqlCommand.ExecuteReader();
                if (dr == null || dr.FieldCount == 0) return null;
                var fCount = dr.FieldCount;
                var mType = typeof(T);
                var properties = mType.GetProperties();
                var mList = new List<T>();

                while (dr.Read())
                {
                    var obj = Activator.CreateInstance(mType);
                    for (var i = 0; i < fCount; i++)
                    {
                        var pName = dr.GetName(i);
                        var prop = properties.FirstOrDefault(a => a.Name == pName);
                        if (prop == null) continue;

                        try
                        {
                            SetPropertyValue(prop, obj, dr[i]);
                        }
                        catch (Exception ex)
                        {
                            throw new Exception($"(PropertyName: {pName}): {ex.Message}");
                        }
                    }
                    mList.Add((T)obj);
                }
                dr.Close();
                return mList;
            }
            catch (MySqlException myException)
            {
                throw new Exception(myException.Message);
            }
            finally
            {
                CloseConnection(mySqlCommand.Connection);
            }
        }

        public List<T> GetList<T>(MySqlCommand mySqlCommand, params MySqlParameter[] Parameters)
        {
            mySqlCommand.Parameters.AddRange(Parameters);
            return GetList<T>(mySqlCommand);
        }

        public List<T> GetList<T>(string strSQL)
        {
            var mySqlCommand = new MySqlCommand(strSQL);
            return GetList<T>(mySqlCommand);
        }

        public List<T> GetList<T>(string strSQL, params MySqlParameter[] Parameters)
        {
            var mySqlCommand = new MySqlCommand(strSQL);
            mySqlCommand.Parameters.AddRange(Parameters);
            return GetList<T>(mySqlCommand);
        }

        public List<List<T>> GetMultipleLists<T>(MySqlCommand mySqlCommand, params MySqlParameter[] Parameters)
        {
            mySqlCommand.Parameters.AddRange(Parameters);
            return GetMultipleLists<T>(mySqlCommand);
        }

        public List<IList> GetMultipleLists(MySqlCommand mySqlCommand, MySqlParameter[] Parameters, params Type[] targetTypes)
        {
            mySqlCommand.Parameters.AddRange(Parameters);
            return GetMultipleLists(mySqlCommand, targetTypes);
        }

        public List<List<T>> GetMultipleLists<T>(MySqlCommand mySqlCommand)
        {
            var results = GetMultipleLists(mySqlCommand, typeof(T));
            return results.Select(x => x.Cast<T>().ToList()).ToList();
        }

        public List<IList> GetMultipleLists(MySqlCommand mySqlCommand, params Type[] targetTypes)
        {
            var masterList = new List<IList>();

            try
            {
                mySqlCommand.Connection = _ConnectionToDB ?? OpenConnection();
                if (mySqlCommand.Connection.State == ConnectionState.Closed) mySqlCommand.Connection.Open();

                using (var dr = mySqlCommand.ExecuteReader())
                {
                    if (dr == null) return null;

                    int resultSetIndex = 0;

                    do
                    {
                        Type currentType = (resultSetIndex < targetTypes.Length) ? targetTypes[resultSetIndex] : typeof(object);

                        var listType = typeof(List<>).MakeGenericType(currentType);
                        var currentList = (IList)Activator.CreateInstance(listType);

                        var properties = currentType.GetProperties();
                        var fCount = dr.FieldCount;

                        if (fCount > 0)
                        {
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
                                        SetPropertyValue(prop, obj, dr.GetValue(i));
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
            catch (MySqlException myException)
            {
                throw new Exception("MySQL Error: " + myException.Message);
            }
            catch (Exception ex)
            {
                throw new Exception("General Error: " + ex.Message);
            }
            finally
            {
                CloseConnection(mySqlCommand.Connection);
            }
        }

        public List<T> GetListSP<T>(string SPName)
        {
            var mySqlCommand = new MySqlCommand(SPName) { CommandType = CommandType.StoredProcedure };
            return GetList<T>(mySqlCommand);
        }

        public List<T> GetListSP<T>(string SPName, params MySqlParameter[] Parameters)
        {
            var mySqlCommand = new MySqlCommand(SPName) { CommandType = CommandType.StoredProcedure };
            return GetList<T>(mySqlCommand, Parameters);
        }

        public List<T> GetListSP<T>(string SPName, int commandTimeout, params MySqlParameter[] Parameters)
        {
            var mySqlCommand = new MySqlCommand(SPName) { CommandType = CommandType.StoredProcedure, CommandTimeout = commandTimeout };
            return GetList<T>(mySqlCommand, Parameters);
        }

        public async Task<List<T>> GetListSPAsync<T>(string SPName, int commandTimeout, CancellationToken cancellationToken, params MySqlParameter[] Parameters)
        {
            var results = await GetMultipleListsSPAsync(SPName, commandTimeout, cancellationToken, new[] { typeof(T) }, Parameters);
            return (List<T>)results[0];
        }

        public async Task<List<IList>> GetMultipleListsSPAsync(string SPName, int commandTimeout, CancellationToken cancellationToken,
            Type[] targetTypes, params MySqlParameter[] Parameters)
        {
            if (commandTimeout <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(commandTimeout));
            }
            if (targetTypes == null || targetTypes.Length == 0)
            {
                throw new ArgumentException("At least one result type is required.", nameof(targetTypes));
            }
            cancellationToken.ThrowIfCancellationRequested();
            // Each async operation owns its connection; the shared helper's ConnectionToDB is never used.
            // Allow one second for cancellation, then close a stalled connection on command timeout.
            var connectionSettings = new MySqlConnectionStringBuilder(_cnnString)
            {
                ConnectionTimeout = (uint)commandTimeout,
                CancellationTimeout = 1
            };
            await using var connection = new MySqlConnection(connectionSettings.ConnectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new MySqlCommand(SPName, connection)
            {
                CommandType = CommandType.StoredProcedure,
                CommandTimeout = commandTimeout
            };
            command.Parameters.AddRange(Parameters);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            var results = await ReadResultSetsAsync(reader, targetTypes, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            return results;
        }

        private static async Task<List<IList>> ReadResultSetsAsync(DbDataReader reader, Type[] targetTypes,
            CancellationToken cancellationToken)
        {
            var results = targetTypes
                .Select(type => (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(type)))
                .ToList();
            var resultIndex = 0;
            do
            {
                var targetType = resultIndex < targetTypes.Length ? targetTypes[resultIndex] : null;
                var properties = targetType?.GetProperties() ?? Array.Empty<PropertyInfo>();
                var columnMap = new PropertyInfo[reader.FieldCount];
                for (var index = 0; index < reader.FieldCount; index++)
                {
                    columnMap[index] = properties.FirstOrDefault(property => property.Name == reader.GetName(index));
                }

                while (await reader.ReadAsync(cancellationToken))
                {
                    if (targetType == null)
                    {
                        continue;
                    }
                    var item = Activator.CreateInstance(targetType);
                    for (var index = 0; index < reader.FieldCount; index++)
                    {
                        if (columnMap[index] != null)
                        {
                            SetPropertyValue(columnMap[index], item, reader.GetValue(index));
                        }
                    }
                    results[resultIndex].Add(item);
                }
                resultIndex++;
            }
            while (await reader.NextResultAsync(cancellationToken));
            return results;
        }

        public List<IList> GetMultipleListsSP(string SPName, params Type[] targetTypes)
        {
            var mySqlCommand = new MySqlCommand(SPName) { CommandType = CommandType.StoredProcedure };
            return GetMultipleLists(mySqlCommand, targetTypes);
        }

        public List<IList> GetMultipleListsSP(string SPName, Type[] targetTypes, params MySqlParameter[] Parameters)
        {
            var mySqlCommand = new MySqlCommand(SPName) { CommandType = CommandType.StoredProcedure };
            return GetMultipleLists(mySqlCommand, Parameters, targetTypes);
        }

        public List<IList> GetMultipleListsSP(string SPName, MySqlParameter[] Parameters, params Type[] targetTypes)
        {
            var mySqlCommand = new MySqlCommand(SPName) { CommandType = CommandType.StoredProcedure };
            return GetMultipleLists(mySqlCommand, Parameters, targetTypes);
        }

        public T GetInstance<T>(MySqlCommand mySqlCommand)
        {
            try
            {
                T temp = default;

                mySqlCommand.Connection = _ConnectionToDB ?? OpenConnection();
                var dr = mySqlCommand.ExecuteReader();
                if (dr.Read())
                {
                    var fCount = dr.FieldCount;
                    var mType = typeof(T);
                    var properties = mType.GetProperties();
                    var obj = Activator.CreateInstance(mType);

                    for (var i = 0; i < fCount; i++)
                    {
                        var pName = dr.GetName(i);
                        var prop = properties.FirstOrDefault(a => a.Name == pName);
                        if (prop == null) continue;
                        try
                        {
                            SetPropertyValue(prop, obj, dr[i]);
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
            catch (MySqlException myException)
            {
                throw new Exception(myException.Message);
            }
            finally
            {
                CloseConnection(mySqlCommand.Connection);
            }
        }

        public T GetInstance<T>(MySqlCommand mySqlCommand, params MySqlParameter[] Parameters)
        {
            mySqlCommand.Parameters.AddRange(Parameters);
            return GetInstance<T>(mySqlCommand);
        }

        public T GetInstance<T>(string strSQL)
        {
            var mySqlCommand = new MySqlCommand(strSQL);
            return GetInstance<T>(mySqlCommand);
        }

        public T GetInstance<T>(string strSQL, params MySqlParameter[] Parameters)
        {
            var mySqlCommand = new MySqlCommand(strSQL);
            mySqlCommand.Parameters.AddRange(Parameters);
            return GetInstance<T>(mySqlCommand);
        }

        public T GetInstanceSP<T>(string SPName)
        {
            var mySqlCommand = new MySqlCommand(SPName) { CommandType = CommandType.StoredProcedure };
            return GetInstance<T>(mySqlCommand);
        }

        public T GetInstanceSP<T>(string SPName, params MySqlParameter[] Parameters)
        {
            var mySqlCommand = new MySqlCommand(SPName) { CommandType = CommandType.StoredProcedure };
            return GetInstance<T>(mySqlCommand, Parameters);
        }

        private static void SetPropertyValue(PropertyInfo prop, object obj, object value)
        {
            if (value == DBNull.Value)
            {
                prop.SetValue(obj, null, null);
                return;
            }

            var targetType = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;
            if (targetType.IsEnum)
            {
                prop.SetValue(obj, Enum.ToObject(targetType, value), null);
                return;
            }

            if (targetType == typeof(Guid))
            {
                prop.SetValue(obj, value is Guid guid ? guid : Guid.Parse(Convert.ToString(value)!), null);
                return;
            }

            prop.SetValue(obj, Convert.ChangeType(value, targetType), null);
        }
    }

    public class BulkInsert<T> where T : class
    {
        private readonly string _connectionString;
        private readonly string _tableName;
        private readonly IEnumerable<string> _excludedPropertyNames;
        private readonly int _batchSize;
        private readonly IEnumerable<T> _data;
        private readonly DataTable _dataTable;

        public BulkInsert(
            string connectionString,
            string tableName,
            IEnumerable<T> data,
            IEnumerable<string> excludedPropertyNames,
            int batchSize = 1000)
        {
            if (string.IsNullOrEmpty(connectionString)) throw new ArgumentNullException(nameof(connectionString));
            if (string.IsNullOrEmpty(tableName)) throw new ArgumentNullException(nameof(tableName));
            if (data == null) throw new ArgumentNullException(nameof(data));
            if (batchSize <= 0) throw new ArgumentOutOfRangeException(nameof(batchSize));

            LocalMySqlGuard.Validate(connectionString);
            _connectionString = connectionString;
            _tableName = tableName;
            _batchSize = batchSize;
            _data = data;
            _excludedPropertyNames = excludedPropertyNames ?? new List<string>();
            _dataTable = CreateCustomDataTable();
        }

        public async Task<string> InsertAsync()
        {
            var returnData = "OK";
            LocalMySqlGuard.Validate(_connectionString);
            await using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();
            await using var transaction = await connection.BeginTransactionAsync();

            try
            {
                foreach (var batch in BuildInsertCommands())
                {
                    await using var command = new MySqlCommand(batch.sql, connection, transaction);
                    command.Parameters.AddRange(batch.parameters.ToArray());
                    await command.ExecuteNonQueryAsync();
                }

                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                returnData = ex.ToString();
                await transaction.RollbackAsync();
            }

            return returnData;
        }

        private IEnumerable<(string sql, List<MySqlParameter> parameters)> BuildInsertCommands()
        {
            if (_dataTable.Rows.Count == 0 || _dataTable.Columns.Count == 0)
            {
                yield break;
            }

            var columns = _dataTable.Columns.Cast<DataColumn>().ToList();
            var columnSql = string.Join(", ", columns.Select(c => QuoteIdentifier(c.ColumnName)));

            for (var offset = 0; offset < _dataTable.Rows.Count; offset += _batchSize)
            {
                var rows = _dataTable.Rows.Cast<DataRow>().Skip(offset).Take(_batchSize).ToList();
                var parameters = new List<MySqlParameter>();
                var valuesSql = new List<string>();

                for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
                {
                    var valueNames = new List<string>();
                    for (var columnIndex = 0; columnIndex < columns.Count; columnIndex++)
                    {
                        var parameterName = $"@p_{offset}_{rowIndex}_{columnIndex}";
                        valueNames.Add(parameterName);
                        parameters.Add(new MySqlParameter(parameterName, rows[rowIndex][columns[columnIndex]]));
                    }
                    valuesSql.Add("(" + string.Join(", ", valueNames) + ")");
                }

                var sql = $"INSERT INTO {QuoteTableName(_tableName)} ({columnSql}) VALUES {string.Join(", ", valuesSql)};";
                yield return (sql, parameters);
            }
        }

        private DataTable CreateCustomDataTable()
        {
            var properties = TypeDescriptor.GetProperties(typeof(T));
            var table = new DataTable();
            foreach (PropertyDescriptor prop in properties)
            {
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
                    if (_excludedPropertyNames != null && _excludedPropertyNames.All(epn => epn != prop.Name))
                    {
                        row[prop.Name] = prop.GetValue(item) ?? DBNull.Value;
                    }
                }
                table.Rows.Add(row);
            }
            return table;
        }

        private static string QuoteTableName(string tableName)
        {
            return string.Join(".", tableName.Split('.', StringSplitOptions.RemoveEmptyEntries).Select(QuoteIdentifier));
        }

        private static string QuoteIdentifier(string identifier)
        {
            var escaped = identifier.Replace("`", "``");
            return $"`{escaped}`";
        }
    }
}
