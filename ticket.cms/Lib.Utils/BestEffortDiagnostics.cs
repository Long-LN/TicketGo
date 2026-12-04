using System;
using System.Threading;

namespace Lib.Utils
{
    /// <summary>
    /// Cô lập lỗi chẩn đoán khỏi kết quả nghiệp vụ.
    /// </summary>
    public static class BestEffortDiagnostics
    {
        /// <summary>
        /// Thực hiện thao tác chẩn đoán và bỏ qua lỗi của thao tác đó.
        /// </summary>
        public static void Write(Action diagnostic)
        {
            try
            {
                diagnostic();
            }
            catch
            {
                // A diagnostic failure must not replace the business outcome.
            }
        }

        /// <summary>
        /// Tạo scope chẩn đoán và cô lập lỗi khi tạo hoặc giải phóng scope.
        /// </summary>
        public static IDisposable BeginScope(Func<IDisposable> createScope)
        {
            try
            {
                var scope = createScope();
                return scope == null ? null : new SafeScope(scope);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Bọc scope chẩn đoán để chỉ thử giải phóng một lần và cô lập lỗi khi giải phóng.
        /// </summary>
        private sealed class SafeScope : IDisposable
        {
            private IDisposable scope;

            public SafeScope(IDisposable scope)
            {
                this.scope = scope;
            }

            /// <summary>
            /// Giải phóng scope tối đa một lần và bỏ qua lỗi chẩn đoán.
            /// </summary>
            public void Dispose()
            {
                var scopeToDispose = Interlocked.Exchange(ref scope, null);
                if (scopeToDispose != null)
                {
                    Write(scopeToDispose.Dispose);
                }
            }
        }
    }
}
