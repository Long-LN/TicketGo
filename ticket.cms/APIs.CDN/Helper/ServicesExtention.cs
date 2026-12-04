using System.Reflection;
using Lib.Utils.Helper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace APIs.CDN.Helper
{
    /// <summary>
    /// Class mở rộng cho <see cref="IServiceCollection" />
    /// </summary>
    public static class ServicesExtention
    {
        /// <summary>
        /// Thêm tài liệu API
        /// </summary>
        /// <param name="services">The services<see cref="IServiceCollection"/></param>
        /// <returns>The <see cref="IServiceCollection"/></returns>
        public static IServiceCollection AddDocumentAPI(this IServiceCollection services, string titleDoc, string descriptionDoc, string versionDoc = "v1.0")
        {
            return services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc(versionDoc, new OpenApiInfo
                {
                    Version = versionDoc,
                    Title = titleDoc,
                    Description = descriptionDoc,
                });

                // Apply the filters
                c.OperationFilter<RemoveVersionFromParameter>();
                c.DocumentFilter<ReplaceVersionWithExactValueInPath>();

                // Ensure the routes are added to the right Swagger doc
                c.DocInclusionPredicate((version, desc) =>
                {
                    if (!desc.TryGetMethodInfo(out MethodInfo methodInfo))
                        return false;
                    var versions = methodInfo.DeclaringType.GetCustomAttributes(true).OfType<ApiVersionAttribute>().SelectMany(attr => attr.Versions);
                    var maps = methodInfo.GetCustomAttributes(true).OfType<MapToApiVersionAttribute>().SelectMany(attr => attr.Versions).ToArray();
                    return versions.Any(v => $"v{v.ToString()}" == version)
                    && (!maps.Any() || maps.Any(v => $"v{v.ToString()}" == version));
                });
                // Set the comments path for the Swagger JSON and UI.
                var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
                Console.WriteLine($"Found XML documentation for {Assembly.GetExecutingAssembly().GetName().Name}: {xmlFile}");
                c.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, xmlFile));
                // Lấy tất cả các dự án tham chiếu của dự án hiện tại
                var referencedAssemblies = Assembly.GetExecutingAssembly().GetReferencedAssemblies();
                // Lặp qua các dự án tham chiếu và tìm tệp XML tài liệu
                foreach (var referencedAssembly in referencedAssemblies)
                {
                    // Xác định đường dẫn đến thư mục đầu ra của dự án tham chiếu
                    var assemblyPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, referencedAssembly.Name + ".dll");
                    var assemblyDirectory = Path.GetDirectoryName(assemblyPath);

                    // Kiểm tra xem có tệp XML tài liệu nào trong thư mục đầu ra
                    var xmlFileRefer = Path.Combine(assemblyDirectory, referencedAssembly.Name + ".xml");
                    if (File.Exists(xmlFileRefer))
                    {
                        Console.WriteLine($"Found XML documentation for {referencedAssembly.Name}: {xmlFileRefer}");
                        c.IncludeXmlComments(xmlFileRefer);
                    }
                }
                c.CustomSchemaIds(i => i.FullName);
                var securityScheme = new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Description = "Nhập vào dạng: Bearer {token}",
                    In = ParameterLocation.Header,
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.SecurityScheme,
                        Id = "Bearer"
                    }
                };
                c.AddSecurityDefinition("Bearer", securityScheme);
                c.AddSecurityDefinition("X-API-KEY", new OpenApiSecurityScheme()
                {
                    Type = SecuritySchemeType.ApiKey,
                    In = ParameterLocation.Header,
                    Name = "X-API-KEY",
                    Description = "Nhập API Key vào ô",
                });
                c.OperationFilter<AuthOperationFilter>();
            });
        }
    }
}
