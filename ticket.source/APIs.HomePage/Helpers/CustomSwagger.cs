using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Reflection;

namespace APIs.HomePage.Helpers
{
    public static class CustomSwagger
    {
        public static IServiceCollection AddSwaggerGenCustom(
            this IServiceCollection services)
        {
            services.AddSwaggerGen(c =>
            {
                c.EnableAnnotations();
                c.SwaggerDoc("v1.0", new OpenApiInfo
                {
                    Version = "v1.0",
                    Title = $"APIs Ticket",
                    Description = "List of APIs Ticket",
                });

                c.OperationFilter<RemoveVersionFromParameter>();
                c.DocumentFilter<ReplaceVersionWithExactValueInPath>();

                c.DocInclusionPredicate((version, desc) =>
                {
                    if (!desc.TryGetMethodInfo(out MethodInfo methodInfo))
                        return false;
                    var versions = methodInfo.DeclaringType.GetCustomAttributes(true).OfType<ApiVersionAttribute>().SelectMany(attr => attr.Versions);
                    var maps = methodInfo.GetCustomAttributes(true).OfType<MapToApiVersionAttribute>().SelectMany(attr => attr.Versions).ToArray();
                    return versions.Any(v => $"v{v.ToString()}" == version)
                    && (!maps.Any() || maps.Any(v => $"v{v.ToString()}" == version));
                });

                var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
                Console.WriteLine($"Found XML documentation for {Assembly.GetExecutingAssembly().GetName().Name}: {xmlFile}");
                c.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, xmlFile));
                var referencedAssemblies = Assembly.GetExecutingAssembly().GetReferencedAssemblies();
                foreach (var referencedAssembly in referencedAssemblies)
                {
                    var assemblyPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, referencedAssembly.Name + ".dll");
                    var assemblyDirectory = Path.GetDirectoryName(assemblyPath);
                    var xmlFileRefer = Path.Combine(assemblyDirectory, referencedAssembly.Name + ".xml");
                    if (File.Exists(xmlFileRefer))
                    {
                        Console.WriteLine($"Found XML documentation for {referencedAssembly.Name}: {xmlFileRefer}");
                        c.IncludeXmlComments(xmlFileRefer);
                    }
                }
                c.CustomSchemaIds(i => i.FullName);

                c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http,
                    Scheme = "Bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "Nhập Token của bạn."
                });
                c.OperationFilter<AuthOperationFilter>();
            });

            return services;
        }
    }
}
