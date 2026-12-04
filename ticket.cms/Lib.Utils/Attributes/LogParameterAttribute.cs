using Metalama.Framework.Aspects;
using Metalama.Framework.Code;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;

namespace Lib.Utils.Attributes
{
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
    public class LogParameterAttribute : OverrideMethodAspect, IAspect<INamedType>
    {
        public bool WriteLogFull { get; set; } = false;
        public void BuildAspect(IAspectBuilder<INamedType> builder)
        {
            // Yêu cầu Metalama: Duyệt qua class này -> tìm các hàm Public -> nhét code log vào
            builder.Outbound
                .SelectMany(targetClass => targetClass.Methods)
                .Where(method => method.Accessibility == Accessibility.Public && !method.IsAbstract)
                .AddAspectIfEligible<IMethod, LogParameterAttribute>(m => this);
        }
        public override dynamic? OverrideMethod()
        {
            var logSerializerSettings = new JsonSerializerSettings();
            if (meta.Target.Method.Attributes.Any(typeof(LogListOnlyOnDebugAttribute))
                || meta.Target.Method.DeclaringType.Attributes.Any(typeof(LogListOnlyOnDebugAttribute)))
            {
                var isDebug = true;
                try
                {
                    if (bool.TryParse(Config.configuration?["Debug"], out var configuredDebug))
                    {
                        isDebug = configuredDebug;
                    }
                }
                catch (Exception)
                {
                }

                if (!isDebug)
                {
                    logSerializerSettings.Converters.Add(new CollectionCountJsonConverter());
                }
            }
            // Duyệt qua các tham số và in ra
            var listParamString = new List<string>();
            foreach (var p in meta.Target.Parameters)
            {
                if (p.RefKind != RefKind.Out)
                {
                    NLogLogger.LogInfo(message: $"[Input]: {p.Name}: {(global::Lib.Utils.Logging.LocalLogRedaction.SerializeParameter(p.Name, p.Value, logSerializerSettings))}");
                }
            }
            try
            {
                var result = meta.Proceed();
                try
                {
                    if (result != null)
                    {
                        string jsonString = global::Lib.Utils.Logging.LocalLogRedaction.SerializeParameter("result", result, logSerializerSettings);
                        jsonString = jsonString != null && jsonString.Length > 300 && !WriteLogFull ? jsonString.Substring(0, 300) : jsonString;
                        NLogLogger.LogInfo(message: $"[Result]: {jsonString}");
                    }
                }
                catch (Exception)
                {
                }
                return result;
            }
            catch (Exception e)
            {
                NLogLogger.LogInfo(message: $"[Exception]: {e.Message}");
                throw;
            }
        }
    }
}
