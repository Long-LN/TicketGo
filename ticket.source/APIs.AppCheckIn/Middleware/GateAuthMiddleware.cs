using DataAccess.Ticket.DAO;
using Lib.Utils;
using Newtonsoft.Json;

namespace APIs.AppCheckIn.Middleware;

public class GateAuthMiddleware
{
    private readonly RequestDelegate _next;

    public GateAuthMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, IGateWebDAO gateWebDAO)
    {
        // 1. Kiểm tra xem Request có yêu cầu Bypass Auth không (ví dụ: Login)
        var path = context.Request.Path.Value?.ToLower();
        if (path != null && path.Contains("/v1/login"))
        {
            await _next(context);
            return;
        }

        // 2. Lấy Token từ Header (thường là Authorization: Bearer <token>)
        string authHeader = context.Request.Headers["Authorization"];
        string token = authHeader?.Replace("Bearer ", "").Trim();

        if (string.IsNullOrEmpty(token))
        {
            await ReturnError(context, -401, "Yêu cầu Access Token để truy cập.");
            return;
        }

        // 3. Gọi trực tiếp DAO để validate (tăng hiệu năng)
        var validateResult = gateWebDAO.GateWebValidateToken(new DataAccess.Ticket.DTO.GateWebValidateTokenRequest
        {
            AccessToken = token
        });

        if (validateResult.ResponseCode <= 0)
        {
            await ReturnError(context, validateResult.ResponseCode, validateResult.ResponseMessage);
            return;
        }

        // 4. Lưu thông tin User vào Items để Controller có thể lấy ra dùng (không cần truyền TicketID qua Body nữa)
        context.Items["GateUser"] = validateResult;

        await _next(context);
    }

    private static async Task ReturnError(HttpContext context, int code, string message)
    {
        context.Response.ContentType = "application/json";
        context.Response.StatusCode = StatusCodes.Status200OK; // Theo mẫu của bạn thường trả 200 kèm Code âm

        var response = new DataResponsive<object>();
        response.returnData(code, message);

        await context.Response.WriteAsync(JsonConvert.SerializeObject(response));
    }
}
