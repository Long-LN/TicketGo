namespace DataAccess.Ticket.DTO;

public class PartnerDashboardResponse : BaseActionResponse
{
    // ===== Period =====
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }

    // ===== Orders =====
    public int TotalOrders { get; set; }
    public int PrevTotalOrders { get; set; }
    public decimal TotalOrdersGrowth { get; set; }

    public int PaidOrders { get; set; }
    public int PrevPaidOrders { get; set; }
    public decimal PaidOrdersGrowth { get; set; }

    public int CancelledOrders { get; set; }
    public int PrevCancelledOrders { get; set; }

    public int SuccessSeats { get; set; }
    public int CancelSeats { get; set; }

    public decimal CancelRate { get; set; }
    public decimal PrevCancelRate { get; set; }
    public decimal CancelRateGrowth { get; set; }

    // ===== Revenue =====
    public long TotalTicketValue { get; set; }
    public long PrevTotalTicketValue { get; set; }
    public decimal TotalTicketValueGrowth { get; set; }

    // ===== Commission =====
    public long TotalDiscount { get; set; }
    public long PrevTotalDiscount { get; set; }

    public long CommissionAmount { get; set; }
    public long PrevCommissionAmount { get; set; }
    public decimal CommissionGrowth { get; set; }

    // ===== Debt Added =====
    public long TotalDebtAdded { get; set; }
    public long PrevTotalDebtAdded { get; set; }
    public decimal TotalDebtAddedGrowth { get; set; }

    // ===== Debt =====
    public long TotalDebt { get; set; }
    public long TotalPaid { get; set; }
    public long CurrentDebt { get; set; }
    public long DebtLimit { get; set; }
    public long RemainingLimit { get; set; }

    // ===== JSON Raw =====
    public string ScheduleJson { get; set; }
    public string OrderJson { get; set; }
    public string ChartJson { get; set; }
}
