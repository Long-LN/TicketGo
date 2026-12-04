using AngleSharp.Io;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Lib.Utils.Attributes;
using MySqlConnector;
using MySQLHelpers;
using System;
using System.Collections.Generic;
using System.Text;

namespace DataAccess.Ticket.DAOImpl
{
    public class OrderDAOImpl : IOrderDAO
    {
        private readonly IMySQLHelper dbHelper;

        public OrderDAOImpl(IMySQLHelperFactory dbHelperFactory)
        {
            this.dbHelper = dbHelperFactory.GetOrAddDBHelper("Ticket", ConnectionString.ResolveLocal("Ticket"));
        }

        public List<SuspectOrderResult> GetListOrderByStatus(string status = "SUSPECT")
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters();
            pars.AddInput("p_Top", 100);
            pars.AddInput("p_WaitMinutes", 5);
            pars.AddInput("p_Status", status);
            pars.AddOutput("p_TotalRows", MySqlDbType.Int32);
            var parameters = pars.Build();
            return dbHelper.GetListSP<SuspectOrderResult>("SP_OrderPayment_GetStatus", parameters);
        }

        public BaseActionResponse UpdateOrderPayment(OrderPaymentUpdateRequest request)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_PaymentCode", request.PaymentCode)
                .AddInput("p_TransCode_Gateway", string.IsNullOrEmpty(request.TransCodeGateway) ? DBNull.Value : request.TransCodeGateway)
                .AddInput("p_Amount", request.Amount)
                .AddInput("p_Reason", request.Reason)
                .AddInput("p_GatewayStatus", string.IsNullOrEmpty(request.GatewayStatus) ? DBNull.Value : request.GatewayStatus)
                .AddInput("p_ResponsePayload", string.IsNullOrEmpty(request.ResponsePayload) ? DBNull.Value : request.ResponsePayload)
                .AddInput("p_PaymentMethod", string.IsNullOrEmpty(request.PaymentMethod) ? DBNull.Value : request.PaymentMethod)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32) // ResponseCode = 3: Đơn đã hủy, tiến hành hoàn tiền
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("SP_OrderPayment_Update", pars);

            return new BaseActionResponse
            {
                ResponseCode = pars.GetValue<int>("p_ResponseCode"),
                ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? ""
            };
        }

        public BaseActionResponse StartProcessingOrderPayment(string paymentCode)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters();
            pars.AddInput("p_PaymentCode", paymentCode);
            pars.AddOutput("p_ResponseCode", MySqlDbType.Int64);
            pars.AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 500);
            var parameters = pars.Build();

            dbHelper.ExecuteNonQuerySP("SP_OrderPayment_StartProcessing", parameters);

            return new BaseActionResponse
            {
                ResponseCode = Convert.ToInt32(parameters.GetValue<long>("p_ResponseCode")),
                ResponseMessage = parameters.GetValue<string>("p_ResponseMessage") ?? ""
            };
        }

        [LogParameter(WriteLogFull = true)]
        public TicketOrderGetByIdResponse GetOrderById(TicketOrderGetByIdRequest request)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_OrderID", request.OrderID ?? (object)DBNull.Value)
                .AddInput("p_PaymentCode", string.IsNullOrEmpty(request.PaymentCode) ? DBNull.Value : request.PaymentCode)
                .AddOutput("p_ResponseCode", MySqlDbType.Int64)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            var result = dbHelper.GetInstanceSP<TicketOrderGetByIdResponse>("SP_Order_GetById", pars);

            var code = pars.GetValue<long>("p_ResponseCode");
            var msg = pars.GetValue<string>("p_ResponseMessage");

            if (result == null)
            {
                result = new TicketOrderGetByIdResponse();
            }

            result.ResponseCode = (int)code;
            result.ResponseMessage = msg ?? "";

            return result;
        }
    }
}
