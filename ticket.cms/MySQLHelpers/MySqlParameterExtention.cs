#nullable disable

using MySqlConnector;
using System.Data;

namespace MySQLHelpers
{
    public static class MySqlParameterExtention
    {
        public static List<MySqlParameter> CreateMySqlParameters()
        {
            return new List<MySqlParameter>();
        }

        public static MySqlParameter[] Build(this List<MySqlParameter> list)
        {
            return list.ToArray();
        }

        public static List<MySqlParameter> AddInput(this List<MySqlParameter> list, string key, object value)
        {
            list.Add(new MySqlParameter(key, value));
            return list;
        }

        public static List<MySqlParameter> AddInputOutput(this List<MySqlParameter> list, string key, object value, MySqlDbType dbType = MySqlDbType.VarChar)
        {
            list.Add(new MySqlParameter(key, value) { Direction = ParameterDirection.InputOutput, MySqlDbType = dbType });
            return list;
        }

        public static List<MySqlParameter> AddOutput(this List<MySqlParameter> list, string key, MySqlDbType mySqlDbType = MySqlDbType.VarChar)
        {
            list.Add(new MySqlParameter(key, mySqlDbType) { Direction = ParameterDirection.Output });
            return list;
        }

        public static List<MySqlParameter> AddOutput(this List<MySqlParameter> list, string key, MySqlDbType mySqlDbType = MySqlDbType.VarChar, int size = 0)
        {
            list.Add(new MySqlParameter(key, mySqlDbType, size) { Direction = ParameterDirection.Output });
            return list;
        }

        public static MySqlParameter[] ToMySqlParameters(this object model, string prefix = "@_")
        {
            if (model == null) throw new ArgumentNullException(nameof(model));

            var parameters = new List<MySqlParameter>();
            var modelType = model.GetType();

            foreach (var prop in modelType.GetProperties())
            {
                var attribute = (MySqlParameterAttribute)Attribute.GetCustomAttribute(prop, typeof(MySqlParameterAttribute));
                if (attribute != null)
                {
                    var value = prop.GetValue(model);

                    if (attribute.Direction == ParameterDirection.Input || attribute.Direction == ParameterDirection.InputOutput)
                    {
                        parameters.Add(new MySqlParameter($"{prefix}{prop.Name}", value ?? DBNull.Value));
                    }
                    else
                    {
                        var param = new MySqlParameter($"{prefix}{prop.Name}",
                            attribute.DbType ?? MySqlDbType.VarChar,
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

        public static MySqlParameter[] Add(this MySqlParameter[] mySqlParameters, object model, string prefix = "@_")
        {
            if (model == null) throw new ArgumentNullException(nameof(model));

            mySqlParameters ??= Array.Empty<MySqlParameter>();
            return mySqlParameters.Concat(model.ToMySqlParameters(prefix)).ToArray();
        }

        public static MySqlParameter[] AddInput(this MySqlParameter[] mySqlParameters, string key, object value)
        {
            mySqlParameters ??= Array.Empty<MySqlParameter>();
            return mySqlParameters.Append(new MySqlParameter(key, value)).ToArray();
        }

        public static MySqlParameter[] AddInputOutput(this MySqlParameter[] mySqlParameters, string key, object value, MySqlDbType dbType = MySqlDbType.VarChar)
        {
            mySqlParameters ??= Array.Empty<MySqlParameter>();
            return mySqlParameters.Append(new MySqlParameter(key, value) { Direction = ParameterDirection.InputOutput, MySqlDbType = dbType }).ToArray();
        }

        public static MySqlParameter[] AddOutput(this MySqlParameter[] mySqlParameters, string key, MySqlDbType mySqlDbType = MySqlDbType.VarChar)
        {
            mySqlParameters ??= Array.Empty<MySqlParameter>();
            return mySqlParameters.Append(new MySqlParameter(key, mySqlDbType) { Direction = ParameterDirection.Output }).ToArray();
        }

        public static MySqlParameter[] AddOutput(this MySqlParameter[] mySqlParameters, string key, MySqlDbType mySqlDbType = MySqlDbType.VarChar, int size = 0)
        {
            mySqlParameters ??= Array.Empty<MySqlParameter>();
            return mySqlParameters.Append(new MySqlParameter(key, mySqlDbType, size) { Direction = ParameterDirection.Output }).ToArray();
        }

        public static T ToObject<T>(this MySqlParameter[] parameters, string prefix = "@_") where T : new()
        {
            if (parameters == null)
            {
                throw new ArgumentNullException(nameof(parameters), "MySqlParameter array cannot be null.");
            }

            T model = new T();

            foreach (var property in model.GetType().GetProperties())
            {
                var attribute = (MySqlParameterAttribute)Attribute.GetCustomAttribute(property, typeof(MySqlParameterAttribute));
                if (attribute != null)
                {
                    var param = parameters.FirstOrDefault(p => p.ParameterName.Equals(prefix + property.Name, StringComparison.OrdinalIgnoreCase));
                    if (param != null && param.Value != DBNull.Value)
                    {
                        property.SetValue(model, Convert.ChangeType(param.Value, Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType));
                    }
                }
            }

            return model;
        }

        public static T GetValue<T>(this MySqlParameter[] parameters, string key)
        {
            if (parameters == null)
            {
                throw new ArgumentNullException(nameof(parameters), "MySqlParameter array cannot be null.");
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
    public class MySqlParameterAttribute : Attribute
    {
        public MySqlDbType? DbType { get; } = null;
        public ParameterDirection Direction { get; } = ParameterDirection.Input;
        public int? Size { get; } = null;

        public MySqlParameterAttribute()
        {
        }

        public MySqlParameterAttribute(MySqlDbType dbType, ParameterDirection direction)
        {
            DbType = dbType;
            Direction = direction;
        }

        public MySqlParameterAttribute(MySqlDbType dbType, ParameterDirection direction, int size)
        {
            DbType = dbType;
            Direction = direction;
            Size = size;
        }
    }
}
