using System;
using System.Diagnostics;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using NLog;
using NLog.Targets;

namespace Lib.Utils
{
    public static class NLogLogger
    {

        /// <summary>
        /// 
        /// </summary>
        volatile static Logger _log;

        private static Logger Logger
        {
            get
            {

                if (_log == null)
                {
                    try
                    {
                        if (LogManager.Configuration != null && LogManager.Configuration.LoggingRules.Count > 0)
                        {
                            _log = LogManager.GetCurrentClassLogger();

                            return _log;
                        }

                    }
                    catch { }

                    FileTarget target = new FileTarget();
                    target.Layout = "${longdate} ${logger} ${message}";
                    target.FileName = "${basedir}/_LOG/${date:format=yyyyMMdd}_SSO.txt";
                    target.ArchiveFileName = "${basedir}/archives/${date:format=yyyyMMdd}_SSO_log.txt";
                    target.ArchiveAboveSize = 1024 * 1024 * 100; // archive files greater than 10 KB
                                                                 //    target.ArchiveNumbering = FileTarget.ArchiveNumberingMode.Sequence;
                    target.Name = "Debug";
                    // this speeds up things when no other processes are writing to the file
                    target.ConcurrentWrites = true;

                    NLog.Config.SimpleConfigurator.ConfigureForTargetLogging(target, LogLevel.Debug);

                    FileTarget warning = new FileTarget();
                    warning.Layout = "${longdate} ${logger} ${message}";
                    warning.FileName = "${basedir}/_LOG/${date:format=yyyyMMdd}_SSO.txt";
                    warning.ArchiveFileName = "${basedir}/archives/${date:format=yyyyMMdd}_SSO_log.txt";
                    warning.ArchiveAboveSize = 1024 * 1024 * 100; // archive files greater than 10 KB
                                                                  //   warning.ArchiveNumbering = FileTarget.ArchiveNumberingMode.Sequence;
                    warning.Name = "Warning";
                    // this speeds up things when no other processes are writing to the file
                    warning.ConcurrentWrites = true;
                    NLog.Config.SimpleConfigurator.ConfigureForTargetLogging(warning, LogLevel.Warn);

                    _log = LogManager.GetLogger("eBank");
                }

                return _log;

            }
        }

        public static void LogInfo(string message)
        {
            Info(message, false);
        }

        public static void Info(string message, bool sendMail)
        {
            var mes = GetCalleeString() + message;
            Logger.Info(mes);
#if DEBUG || ASPIRE
            Console.WriteLine($"INFO - {mes}");
#endif
        }

        public static void Info(string message)
        {
            Info(message, false);
        }

        public static void TraceMessage(string message)
        {
            Logger.Trace("\t" + message);
        }
        public static void PublishException(Exception ex, bool sendmail)
        {
            DebugMessage(ex.Message + Environment.NewLine + ex.StackTrace, sendmail);
            Console.WriteLine($"PublishException - {ex.Message + Environment.NewLine + ex.StackTrace}");

        }
        public static void PublishException(Exception ex, string logid)
        {
            DebugMessage(logid + " " + ex.Message + Environment.NewLine + ex.StackTrace + " Line: " + new StackTrace(ex, true).GetFrame(0).GetFileLineNumber(), true);
            Console.WriteLine($"PublishException - {ex.Message + Environment.NewLine + ex.StackTrace}");
        }
        public static void PublishException(Exception ex)
        {
            PublishException(ex, true);

        }

        public static void DebugMessage(object o)
        {
            DebugMessage(GetValueOfObject(o));
        }

        public static void DebugMessage(string message, bool sendEmail)
        {
            var m = GetCalleeString() + Environment.NewLine + "\t" + message;
            Logger.Info(":\t" + m);
        }

        public static void DebugMessage(string message)
        {
            DebugMessage(message, false);
        }

        public static void LogDebug(string p)
        {
            DebugMessage(p);
        }

        public static void LogWarning(object o)
        {
            LogWarning(GetValueOfObject(o));
        }

        public static void LogWarning(string message, bool sendMail)
        {
            var error = GetCalleeString() + Environment.NewLine + "\t" + message;

            Logger.Warn(":\t" + error);
        }

        public static void LogWarning(string message)
        {
            LogWarning(message, true);
        }

        public static void Fatal(string message)
        {
            Logger.Fatal(":\t" + GetCalleeString() + Environment.NewLine + "\t" + message);
        }

        private static string GetCalleeString()
        {
            foreach (var sf in new StackTrace().GetFrames())
            {
                if (sf.GetMethod().ReflectedType.Namespace != "Lib.Utils")
                {
                    if (sf.GetMethod().Name == "MoveNext")
                    {
                        // Lấy class State Machine tự sinh
                        var stateMachineClass = sf.GetMethod().DeclaringType;

                        // Tên class gốc (class chứa cái state machine đó)
                        var realClassName = stateMachineClass.DeclaringType?.Name ?? stateMachineClass.Name;

                        // C# thường đặt tên class tự sinh theo tên hàm gốc, ví dụ: <MyMethod>d__1
                        // Đoạn code này để bóc tách lấy đúng chữ "MyMethod"
                        var realMethodName = stateMachineClass.Name;
                        if (realMethodName.StartsWith("<") && realMethodName.Contains(">"))
                        {
                            realMethodName = realMethodName.Substring(1, realMethodName.IndexOf('>') - 1);
                        }

                        return string.Format("<{0}.{1}> <{2}> ", realClassName, realMethodName, Activity.Current?.TraceId.ToString());
                    }
                    return string.Format("[{0}.{1}] <{2}> ", sf.GetMethod().ReflectedType.Name, sf.GetMethod().Name, Activity.Current?.TraceId.ToString());
                }
            }

            return string.Empty;
        }


        public static string GetValueOfObject(object ob)
        {
            var sb = new StringBuilder();
            try
            {
                foreach (System.Reflection.PropertyInfo piOrig in ob.GetType().GetProperties())
                {
                    object editedVal = ob.GetType().GetProperty(piOrig.Name).GetValue(ob, null);
                    sb.AppendFormat("{0}:{1}\t ", piOrig.Name, editedVal);

                }
            }
            catch { }
            return sb.ToString();
        }

        /// <summary>
        /// Lấy response chung case timeout
        /// </summary>
        /// <param name="timeout">TimeoutException</param>
        /// <param name="logId">Log vết</param>
        /// <returns></returns>
        public static TimeoutResponse GetTimeoutException(TimeoutException timeout, string logId)
        {
            var responseData = new TimeoutResponse();
            if (timeout == null)
            {
                return responseData;
            }

            responseData.ResponseCode = -8999;
            responseData.Description = "Hệ thống timeout. Vui lòng quay lại sau";
            responseData.Message = timeout.Message;
            LogInfo(logId + " |responseData: " + JsonConvert.SerializeObject(responseData));
            return responseData;
        }

        /// <summary>
        /// lấy response chung case exception
        /// </summary>
        /// <param name="exception">Exception</param>
        /// <param name="logId">Log vết</param>
        /// <returns></returns>
        public static TimeoutResponse GetException(Exception exception, string logId)
        {
            var responseData = new TimeoutResponse();
            if (exception == null)
            {
                return responseData;
            }

            responseData.ResponseCode = -969;
            responseData.Description = "Hệ thống timeout. Vui lòng quay lại sau";
            responseData.Message = exception.Message;
            LogInfo(logId + " |responseData: " + JsonConvert.SerializeObject(responseData));
            return responseData;
        }
    }

    public class TimeoutResponse
    {
        public int ResponseCode { get; set; }
        public string Description { get; set; }
        public string Message { get; set; }
    }


    //public class SendMail
    //{
    //    public int MailId { get; set; }

}
