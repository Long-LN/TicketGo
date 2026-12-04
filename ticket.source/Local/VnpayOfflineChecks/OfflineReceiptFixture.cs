using Lib.Utils.Payments;
namespace VnpayOfflineChecks;

// Test double for reviewing callback policy. This is not persistent storage or ticket issuance.
internal sealed class OfflineReceiptFixture(VnpayProtocol protocol, PaymentIntent intent)
{
    private readonly object sync = new();
    private VerifiedNotification? receipt;
    private string state = "PENDING_OFFLINE";
    private int acceptedReceipts;

    public (string State, int AcceptedReceipts) Snapshot()
    {
        lock (sync)
        {
            return (state, acceptedReceipts);
        }
    }

    public NotificationResult Return(string query)
    {
        return protocol.Verify(query, intent);
    }

    public string Ipn(string query, DateTimeOffset receivedAt)
    {
        var result = protocol.Verify(query, intent);
        if (result.Error == NotificationError.WrongReference)
        {
            return "01";
        }
        if (result.Error == NotificationError.WrongAmount)
        {
            return "04";
        }
        if (result.Error != NotificationError.None || result.Notification == null)
        {
            return "97";
        }
        lock (sync)
        {
            if (receipt != null)
            {
                if (receipt.Fingerprint == result.Notification.Fingerprint)
                {
                    return "02";
                }
                state = "REVIEW_OFFLINE";
                return "99";
            }
            receipt = result.Notification;
            acceptedReceipts++;
            if (receivedAt >= intent.ExpiresAt || state == "CANCELED_OFFLINE")
            {
                state = "REVIEW_OFFLINE";
            }
            else
            {
                state = receipt.IsSuccess ? "VERIFIED_OFFLINE" : "NOT_SUCCESSFUL_OFFLINE";
            }
            return "00";
        }
    }

    public void Cancel()
    {
        lock (sync)
        {
            if (state == "PENDING_OFFLINE")
            {
                state = "CANCELED_OFFLINE";
            }
        }
    }
}
