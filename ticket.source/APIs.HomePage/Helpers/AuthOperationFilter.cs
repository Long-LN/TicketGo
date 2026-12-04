namespace APIs.HomePage.Helpers
{
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.OpenApi.Models;
    using Swashbuckle.AspNetCore.SwaggerGen;
    using System.Linq;

    /// <summary>
    /// Defines the <see cref="AuthOperationFilter" />
    /// </summary>
    public class AuthOperationFilter : IOperationFilter
    {
        /// <summary>
        /// The Apply
        /// </summary>
        /// <param name="operation">The operation<see cref="OpenApiOperation"/></param>
        /// <param name="context">The context<see cref="OperationFilterContext"/></param>
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            var hasAuthorize = context.MethodInfo.DeclaringType.GetCustomAttributes(true).OfType<AuthorizeAttribute>().Any()
                || context.MethodInfo.GetCustomAttributes(true).OfType<AuthorizeAttribute>().Any();

            if (hasAuthorize)
            {
                operation.Security = new List<OpenApiSecurityRequirement>
                {
                    new OpenApiSecurityRequirement
                    {
                        {
                            new OpenApiSecurityScheme
                            {
                                Reference = new OpenApiReference
                                {
                                    Type = ReferenceType.SecurityScheme,
                                    Id = "Bearer"
                                }
                            },
                            new string[] { }
                        }
                    }
                };
            }
            var hasAPIKey = context.MethodInfo.DeclaringType.GetCustomAttributes(true).OfType<ApiKeyAttribute>().Any()
                || context.MethodInfo.GetCustomAttributes(true).OfType<ApiKeyAttribute>().Any();

            if (hasAPIKey)
            {
                operation.Security = new List<OpenApiSecurityRequirement>
                {
                    new OpenApiSecurityRequirement
                    {
                        {
                            new OpenApiSecurityScheme
                            {
                                Reference = new OpenApiReference
                                {
                                    Type = ReferenceType.SecurityScheme,
                                    Id = "X-API-KEY"
                                }
                            },
                            new string[] { }
                        }
                    }
                };
            }
        }
    }

}
