using Model.Admin;

namespace Service.Admin.Helper
{
    public static class TicketStatusConverter
    {
        private const string OrderCodeInit = "INIT";
        private const string OrderCodePaid = "PAID";
        private const string OrderCodeFailed = "FAILED";
        private const string OrderCodeCanceled = "CANCELED";

        private const string TxnCodeSuccess = "SUCCESS";
        private const string TxnCodeFailed = "FAILED";
        private const string TxnCodeSuspect = "SUSPECT";
        private const string TxnCodeRefunded = "REFUNDED";

        private static readonly StatusDefinition[] OrderStatuses =
        {
            new(OrderCodeInit, "Khởi tạo"),
            new(OrderCodePaid, "Đã thanh toán"),
            new(OrderCodeFailed, "Thất bại"),
            new(OrderCodeCanceled, "Hủy vé")
        };

        private static readonly StatusDefinition[] TransactionStatuses =
        {
            new(TxnCodeSuccess, "Thành công"),
            new(TxnCodeFailed, "Thất bại"),
            new(TxnCodeSuspect, "Nghi vấn"),
            new(TxnCodeRefunded, "Đã hoàn tiền")
        };

        public static string MapOrderStatus(string? statusCode)
        {
            return MapStatusText(OrderStatuses, statusCode);
        }

        public static string MapTransactionStatus(string? statusCode)
        {
            return MapStatusText(TransactionStatuses, statusCode);
        }

        public static List<TicketStatusOptionModel> GetOrderStatusOptions()
        {
            return BuildOptions(OrderStatuses);
        }

        public static List<TicketStatusOptionModel> GetTransactionStatusOptions()
        {
            return BuildOptions(TransactionStatuses);
        }

        private static string MapStatusText(StatusDefinition[] definitions, string? statusCode)
        {
            var normalized = NormalizeCode(statusCode);
            foreach (var definition in definitions)
            {
                if (definition.Code == normalized)
                {
                    return definition.Text;
                }
            }

            return statusCode ?? string.Empty;
        }

        private static List<TicketStatusOptionModel> BuildOptions(StatusDefinition[] definitions)
        {
            return definitions
                .Select(x => new TicketStatusOptionModel
                {
                    Value = x.Code,
                    Text = x.Text
                })
                .ToList();
        }

        private static string NormalizeCode(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim().ToUpperInvariant();
        }

        private sealed class StatusDefinition
        {
            public StatusDefinition(string code, string text)
            {
                Code = code;
                Text = text;
            }

            public string Code { get; }

            public string Text { get; }
        }
    }
}
