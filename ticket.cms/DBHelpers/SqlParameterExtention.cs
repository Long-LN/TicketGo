using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Text;
using Microsoft.Data.SqlClient;

namespace DBHelpers
{
    public static class SqlParameterExtention
    {
        public static List<SqlParameter> CreateSqlParameters()
        {
            return new List<SqlParameter>();
        }

        public static SqlParameter[] Build(this List<SqlParameter> list)
        {
            return list.ToArray();
        }

        public static List<SqlParameter> AddInput(this List<SqlParameter> list, string key, object value)
        {
            list.Add(new SqlParameter(key, value));
            return list;
        }

        public static List<SqlParameter> AddOutput(this List<SqlParameter> list, string key, SqlDbType sqlDbType = SqlDbType.NVarChar)
        {
            list.Add(new SqlParameter(key, sqlDbType) { Direction = ParameterDirection.Output });
            return list;
        }

        public static List<SqlParameter> AddOutput(this List<SqlParameter> list, string key, SqlDbType sqlDbType = SqlDbType.NVarChar, int size = 0)
        {
            list.Add(new SqlParameter(key, sqlDbType, size) { Direction = ParameterDirection.Output });
            return list;
        }
        /// <summary>
        /// Convert model object thành mảng SqlParameter với tiền tố prefix
        /// </summary>
        /// <param name="model"></param>
        /// <param name="extraParameters"></param>
        /// <returns></returns>
        /// <exception cref="ArgumentNullException"></exception>
        public static SqlParameter[] ToSqlParameters(this object model, string prefix = "@_")
        {
            if (model == null) throw new ArgumentNullException(nameof(model));

            var parameters = new List<SqlParameter>();
            var modelType = model.GetType();

            // Lấy các thuộc tính của model
            foreach (var prop in modelType.GetProperties())
            {
                // Kiểm tra nếu thuộc tính có SqlParameterAttribute
                var attribute = (SqlParameterAttribute)Attribute.GetCustomAttribute(prop, typeof(SqlParameterAttribute));
                if (attribute != null)
                {
                    var value = prop.GetValue(model);

                    // Nếu thuộc tính có chỉ định Input hoặc InputOutput
                    if (attribute.Direction == ParameterDirection.Input || attribute.Direction == ParameterDirection.InputOutput)
                    {
                        parameters.Add(new SqlParameter($"{prefix}{prop.Name}", value ?? DBNull.Value));
                    }
                    else
                    {
                        // Nếu có DbType và Size, thì sử dụng. Nếu không có, dùng giá trị mặc định
                        var param = new SqlParameter($"{prefix}{prop.Name}",
                            attribute.DbType ?? SqlDbType.VarChar,
                            attribute.Size ?? 0)
                        {
                            Direction = attribute.Direction
                        };

                        parameters.Add(param);
                    }
                }
            }

            return parameters.ToArray();
        }

        public static SqlParameter[] Add(this SqlParameter[] sqlParameters, object model, string prefix = "@_")
        {
            if (model == null) throw new ArgumentNullException(nameof(model));

            // Nếu sqlParameters là null, khởi tạo mảng rỗng
            sqlParameters = sqlParameters ?? Array.Empty<SqlParameter>();

            // Kết hợp mảng hiện tại với các tham số SQL từ model và trả về mảng mới
            return sqlParameters.Concat(model.ToSqlParameters(prefix)).ToArray();
        }

        public static SqlParameter[] AddInput(this SqlParameter[] sqlParameters, string key, object value)
        {
            // Nếu sqlParameters là null, khởi tạo mảng rỗng
            sqlParameters = sqlParameters ?? Array.Empty<SqlParameter>();
            // Kết hợp mảng hiện tại với các tham số SQL từ model và trả về mảng mới
            return sqlParameters.Append(new SqlParameter(key, value)).ToArray();
        }

        public static SqlParameter[] AddOutput(this SqlParameter[] sqlParameters, string key, SqlDbType sqlDbType = SqlDbType.NVarChar)
        {
            // Nếu sqlParameters là null, khởi tạo mảng rỗng
            sqlParameters = sqlParameters ?? Array.Empty<SqlParameter>();
            // Kết hợp mảng hiện tại với các tham số SQL từ model và trả về mảng mới
            return sqlParameters.Append(new SqlParameter(key, sqlDbType) { Direction = ParameterDirection.Output }).ToArray();
        }

        public static SqlParameter[] AddOutput(this SqlParameter[] sqlParameters, string key, SqlDbType sqlDbType = SqlDbType.NVarChar, int size = 0)
        {
            // Nếu sqlParameters là null, khởi tạo mảng rỗng
            sqlParameters = sqlParameters ?? Array.Empty<SqlParameter>();
            // Kết hợp mảng hiện tại với các tham số SQL từ model và trả về mảng mới
            return sqlParameters.Append(new SqlParameter(key, sqlDbType, size) { Direction = ParameterDirection.Output }).ToArray();
        }

        public static T ToObject<T>(this SqlParameter[] parameters, string prefix = "@_") where T : new()
        {
            if (parameters == null)
            {
                throw new ArgumentNullException(nameof(parameters), "SqlParameter array cannot be null.");
            }

            T model = new T();

            // Lặp qua tất cả các SqlParameter để ánh xạ vào model
            foreach (var property in model.GetType().GetProperties())
            {
                var attribute = (SqlParameterAttribute)Attribute.GetCustomAttribute(property, typeof(SqlParameterAttribute));
                if (attribute != null)
                {
                    var param = parameters.FirstOrDefault(p => p.ParameterName.Equals(prefix + property.Name, StringComparison.OrdinalIgnoreCase));
                    if (param != null && param.Value != DBNull.Value)
                    {
                        property.SetValue(model, Convert.ChangeType(param.Value, property.PropertyType));
                    }
                }
            }

            return model;
        }

        public static T? GetValue<T>(this SqlParameter[] parameters, string key)
        {
            if (parameters == null)
            {
                throw new ArgumentNullException(nameof(parameters), "SqlParameter array cannot be null.");
            }

            var param = parameters.FirstOrDefault(p => p.ParameterName.Equals(key, StringComparison.OrdinalIgnoreCase));
            if (param != null && param.Value != DBNull.Value)
            {
                try
                {
                    var targetType = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);
                    return (T)Convert.ChangeType(param.Value, targetType);
                }
                catch (InvalidCastException ex)
                {
                    throw new InvalidOperationException($"Cannot convert the value of parameter '{key}' to type {typeof(T)}.", ex);
                }
            }

            return default;
        }
    }

    [AttributeUsage(AttributeTargets.Property)]
    public class SqlParameterAttribute : Attribute
    {
        public SqlDbType? DbType { get; } = null; // Cho phép DbType null
        public ParameterDirection Direction { get; } = ParameterDirection.Input;
        public int? Size { get; } = null;
        public SqlParameterAttribute()
        {

        }
        public SqlParameterAttribute(SqlDbType dbType, ParameterDirection direction)
        {
            DbType = dbType;
            Direction = direction;
        }
        public SqlParameterAttribute(SqlDbType dbType, ParameterDirection direction, int size)
        {
            DbType = dbType;
            Direction = direction;
            Size = size;
        }
    }
}
