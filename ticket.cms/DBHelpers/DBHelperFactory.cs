using Microsoft.Extensions.DependencyInjection;

namespace DBHelpers
{
    public class DBHelperFactoryBuilder
    {
        private readonly IServiceCollection _services;
        private readonly List<(string alias, string connectionString)> _pending = new();

        public DBHelperFactoryBuilder(IServiceCollection services)
        {
            _services = services;
        }

        public DBHelperFactoryBuilder AddDBHelper(string alias, string connectionString)
        {
            _pending.Add((alias, connectionString));
            return this;
        }

        public DBHelperFactoryBuilder AddDAO<IDAO, IDAOImpl>()
        {
            _services.AddSingleton(typeof(IDAO), typeof(IDAOImpl));
            return this;
        }

        public void BuildRegistry()
        {
            _services.AddSingleton(provider =>
            {
                var registry = new DBHelperRegistry();
                foreach (var (alias, connStr) in _pending)
                {
                    var helper = new DBHelper(connStr);
                    registry.Register(alias, helper);
                }
                return registry;
            });
        }
    }
    public class DBHelperRegistry
    {
        private readonly Dictionary<string, IDBHelper> _dbHelpers = new();

        public void Register(string alias, IDBHelper helper)
        {
            _dbHelpers[alias] = helper;
        }

        public IDBHelper? Get(string alias)
        {
            return _dbHelpers.TryGetValue(alias, out var helper) ? helper : null;
        }

        public IReadOnlyDictionary<string, IDBHelper> All => _dbHelpers;
    }

    public interface IDBHelperFactory
    {
        IDBHelper GetDBHelper(string alias = "");
        IDBHelper GetOrAddDBHelper(string alias, string connectionString);
    }
    public class DBHelperFactory : IDBHelperFactory
    {
        private readonly DBHelperRegistry _registry;

        public DBHelperFactory(DBHelperRegistry registry)
        {
            _registry = registry;
        }

        public IDBHelper GetDBHelper(string alias = "default")
        {
            var helper = _registry.Get(alias);
            if (helper == null)
                throw new InvalidOperationException($"No DBHelper registered with alias '{alias}'");
            return helper;
        }

        public IDBHelper GetOrAddDBHelper(string alias, string connectionString)
        {
            var helper = _registry.Get(alias);
            if (helper == null)
            {
                helper = new DBHelper(connectionString);
                _registry.Register(alias, helper);
            }
            return helper;
        }
    }

    public static class DBHelperFactoryExtensions
    {
        public static DBHelperFactoryBuilder AddDBHelperFactory(this IServiceCollection services)
        {
            services.AddSingleton<IDBHelperFactory, DBHelperFactory>();
            return new DBHelperFactoryBuilder(services);
        }
    }
}
