using Microsoft.Extensions.DependencyInjection;

namespace MySQLHelpers
{
    public class MySQLHelperFactoryBuilder
    {
        private readonly IServiceCollection _services;
        private readonly List<(string alias, string connectionString)> _pending = new();

        public MySQLHelperFactoryBuilder(IServiceCollection services)
        {
            _services = services;
        }

        public MySQLHelperFactoryBuilder AddMySQLHelper(string alias, string connectionString)
        {
            _pending.Add((alias, connectionString));
            return this;
        }

        public MySQLHelperFactoryBuilder AddDAO<IDAO, IDAOImpl>()
        {
            _services.AddScoped(typeof(IDAO), typeof(IDAOImpl));
            return this;
        }

        public void BuildRegistry()
        {
            _services.AddSingleton(provider =>
            {
                var registry = new MySQLHelperRegistry();
                foreach (var (alias, connStr) in _pending)
                {
                    var helper = new MySQLHelper(connStr);
                    registry.Register(alias, helper);
                }
                return registry;
            });
        }
    }

    public class MySQLHelperRegistry
    {
        private readonly Dictionary<string, IMySQLHelper> _dbHelpers = new();

        public void Register(string alias, IMySQLHelper helper)
        {
            _dbHelpers[alias] = helper;
        }

        public IMySQLHelper? Get(string alias)
        {
            return _dbHelpers.TryGetValue(alias, out var helper) ? helper : null;
        }

        public IReadOnlyDictionary<string, IMySQLHelper> All => _dbHelpers;
    }

    public interface IMySQLHelperFactory
    {
        IMySQLHelper GetDBHelper(string alias = "");
        IMySQLHelper GetOrAddDBHelper(string alias, string connectionString);
    }

    public class MySQLHelperFactory : IMySQLHelperFactory
    {
        private readonly MySQLHelperRegistry _registry;

        public MySQLHelperFactory(MySQLHelperRegistry registry)
        {
            _registry = registry;
        }

        public IMySQLHelper GetDBHelper(string alias = "default")
        {
            var helper = _registry.Get(alias);
            if (helper == null)
                throw new InvalidOperationException($"No MySQLHelper registered with alias '{alias}'");
            return helper;
        }

        public IMySQLHelper GetOrAddDBHelper(string alias, string connectionString)
        {
            var helper = _registry.Get(alias);
            if (helper == null)
            {
                helper = new MySQLHelper(connectionString);
                _registry.Register(alias, helper);
            }
            return helper;
        }
    }

    public static class MySQLHelperFactoryExtensions
    {
        public static MySQLHelperFactoryBuilder AddMySQLHelperFactory(this IServiceCollection services)
        {
            services.AddSingleton<IMySQLHelperFactory, MySQLHelperFactory>();
            return new MySQLHelperFactoryBuilder(services);
        }
    }
}
