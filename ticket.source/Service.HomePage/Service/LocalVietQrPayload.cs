using System.Globalization;
using System.Text.RegularExpressions;

namespace Service.HomePage.Service;

public static partial class LocalVietQrPayload
{
    public static string CreateMbTransfer(string payee, long amountVnd, string transferCode)
    {
        if (!IsMbPayee(payee) || amountVnd <= 0 || !TransferCodePattern().IsMatch(transferCode))
            throw new ArgumentException("Invalid VietQR order payment information.");

        // EMV merchant-presented payload, NAPAS FastFund transfer to an MB account.
        var beneficiary = Field("00", "970422") + Field("01", payee);
        var napasAccount = Field("00", "A000000727") + Field("01", beneficiary) + Field("02", "QRIBFTTA");
        var payload = "000201010212" + Field("38", napasAccount) + "5303704"
            + Field("54", amountVnd.ToString(CultureInfo.InvariantCulture)) + "5802VN"
            + Field("62", Field("08", transferCode)) + "6304";
        ushort check = 0xffff;
        foreach (var character in payload)
        {
            check ^= (ushort)(character << 8);
            for (var bit = 0; bit < 8; bit++)
                check = (ushort)((check << 1) ^ ((check & 0x8000) != 0 ? 0x1021 : 0));
        }
        return payload + check.ToString("X4", CultureInfo.InvariantCulture);
    }

    public static bool IsMbPayee(string payee) => PayeePattern().IsMatch(payee);

    private static string Field(string id, string value) => id + value.Length.ToString("00", CultureInfo.InvariantCulture) + value;

    [GeneratedRegex(@"\A[A-Z0-9]{6,25}\z", RegexOptions.CultureInvariant)]
    private static partial Regex PayeePattern();

    [GeneratedRegex(@"\ASM[A-F0-9]{16}\z", RegexOptions.CultureInvariant)]
    private static partial Regex TransferCodePattern();
}
