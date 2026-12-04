using APIClient.LibraryAPIs.IAPIClient;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Redis;
using Lib.Utils;
using Lib.Utils.Attributes;
using Lib.Utils.Enum;
using Lib.Utils.Extentions;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Mvc.Filters;
using Model.HomePage;
using Service.HomePage.IService;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using static APIClient.LibraryAPIs.Models.ClientRequest.LibraryAPIs;

namespace Service.HomePage.Service
{
    [LogParameter]
    public class TicketService : ITicketService
    {
        private readonly ITicketDAO _ticketDAO;
        private readonly IUserDAO _userDAO;
        private readonly ISendOTPClient sendOTPClient;
        private readonly IHomePageDAO homePageDAO;
        private readonly IPartnerDAO partnerDAO;
        private readonly IServiceRedis serviceRedis;

        public TicketService(ITicketDAO ticketDAO, IUserDAO userDAO, ISendOTPClient sendOTPClient, IHomePageDAO homePageDAO, IPartnerDAO partnerDAO, IServiceRedis serviceRedis)
        {
            _ticketDAO = ticketDAO;
            _userDAO = userDAO;
            this.sendOTPClient = sendOTPClient;
            this.homePageDAO = homePageDAO;
            this.partnerDAO = partnerDAO;
            this.serviceRedis = serviceRedis;
        }

        public async Task<DataResponsive<List<TicketScheduleItemPriceData>>> GetItemsForSaleBySchedule(TicketGetItemsForSaleRequestData request)
        {
            var res = new DataResponsive<List<TicketScheduleItemPriceData>>();
            try
            {
                var dtoReq = new DataAccess.Ticket.DTO.TicketGetItemsForSaleRequest
                {
                    ScheduleId = request.ScheduleId
                };

                int responseCode = 0;
                string responseMessage = string.Empty;

                var listDto = _ticketDAO.GetItemsForSaleBySchedule(dtoReq, out responseCode, out responseMessage);

                if (responseCode > 0 && listDto != null)
                {
                    var data = new List<TicketScheduleItemPriceData>();
                    foreach (var item in listDto)
                    {
                        data.Add(new TicketScheduleItemPriceData
                        {
                            SeatType = item.SeatType,
                            BasePrice = item.BasePrice,
                            DynamicPrice = item.DynamicPrice,
                            AppliedRuleId = item.AppliedRuleId,
                            Color = item.Color
                        });
                    }
                    res.Data = data;
                }

                res.ResponseCode = responseCode;
                res.Description = responseMessage;
            }
            catch (Exception ex)
            {
                res.ResponseCode = -99;
                res.Description = ex.Message;
            }
            return res;
        }

        public async Task<DataResponsive<TicketScheduleDetailData>> GetScheduleDetailForSale(TicketGetScheduleDetailRequestData request)
        {
            var res = new DataResponsive<TicketScheduleDetailData>();
            try
            {
                var dtoReq = new DataAccess.Ticket.DTO.TicketGetScheduleDetailRequest
                {
                    ScheduleId = request.ScheduleId
                };

                int responseCode = 0;
                string responseMessage = string.Empty;

                var dto = _ticketDAO.GetScheduleDetailForSale(dtoReq, out responseCode, out responseMessage);

                if (responseCode > 0 && dto != null)
                {
                    res.Data = new TicketScheduleDetailData
                    {
                        ScheduleId = dto.ScheduleId,
                        ShowID = dto.ShowID,
                        ShowName = dto.ShowName,
                        Description = dto.Description,
                        Duration = dto.Duration,
                        PosterUrl = dto.PosterUrl,
                        AvatarUrl = dto.AvatarUrl,
                        HallId = dto.HallId,
                        HallName = dto.HallName,
                        VenueId = dto.VenueId,
                        VenueName = dto.VenueName,
                        VenueAddr = dto.VenueAddr,
                        Capacity = dto.Capacity,
                        StartTime = dto.StartTime,
                        EndTime = dto.EndTime,
                        Status = dto.Status,
                        OpenSaleTime = dto.OpenSaleTime,
                        CloseSaleTime = dto.CloseSaleTime,
                        AvailableSeats = dto.AvailableSeats,
                        SoldSeats = dto.SoldSeats
                    };
                }

                res.ResponseCode = responseCode;
                res.Description = responseMessage;
            }
            catch (Exception ex)
            {
                res.ResponseCode = -99;
                res.Description = ex.Message;
            }
            return res;
        }

        public async Task<TicketShowSeatMapResponseData> GetShowSeatMap(TicketGetShowSeatMapRequestData request)
        {
            var responseData = new TicketShowSeatMapResponseData();
            try
            {
                var dtoReq = new DataAccess.Ticket.DTO.TicketGetShowSeatMapRequest { ScheduleId = request.ScheduleId };

                int responseCode = 0;
                string responseMessage = string.Empty;

                var listDto = _ticketDAO.GetShowSeatMap(dtoReq, out responseCode, out responseMessage, out string backgroundImageUrl);
                var returnData = listDto.Select(item =>
                {
                    return new TicketShowSeatMapItemData
                    {
                        SeatID = item.SeatID,
                        ShowSeatID = item.ShowSeatID,
                        RowName = item.RowName,
                        SeatNumber = item.SeatNumber,
                        SeatType = item.SeatType,
                        Color = item.Color,
                        CurrentPrice = item.CurrentPrice,
                        SeatStatus = item.SeatStatus,
                        HtmlCssClass = item.HtmlCssClass,
                        GridRow = item.GridRow,
                        GridColumn = item.GridColumn,
                        Pos_X = item.Pos_X,
                        Pos_Y = item.Pos_Y,
                        Width = item.Width,
                        Height = item.Height
                    };
                }).ToList();
                responseData.BackgroundImageUrl = backgroundImageUrl;
                responseData.returnData(returnData, responseCode, responseMessage);
                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
                return responseData;
            }
        }
        public async Task<DataResponsive<List<TicketShowSchedulesData>>> GetShowSchedules(TicketGetShowSchedulesRequestData request)
        {
            var response = new DataResponsive<List<TicketShowSchedulesData>>();
            try
            {
                var reqDB = new DataAccess.Ticket.DTO.TicketGetShowSchedulesRequest
                {
                    ShowID = request.ShowID
                };

                var result = _ticketDAO.GetShowSchedules(reqDB);

                if (result.ResponseCode <= 0)
                {
                    return response.returnData(result.ResponseCode, result.ResponseMessage);
                }

                var listSchedule = !string.IsNullOrEmpty(result.SchedulesJson) ? result.SchedulesJson.StringToObject<List<TicketShowSchedulesData>>() : new();
                listSchedule.ForEach(x =>
                {
                    x.ShowID = result.ShowID;
                    x.ShowName = result.ShowName;
                    x.Duration ??= result.Duration;
                });

                return response.returnData(listSchedule, EResponseCode.SUCCESS, result.ResponseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return response.returnData(EResponseCode.EXCEPTION);
            }
        }
        public async Task<DataResponsive<CalculateVoucherResponseData>> CalculateVoucher(CalculateVoucherRequestData requestData)
        {
            var response = new DataResponsive<CalculateVoucherResponseData>();
            try
            {
                var reqDB = new TicketCalculateVoucherRequest
                {
                    VoucherCode = requestData.VoucherCode,
                    Subtotal = requestData.Subtotal,
                    CustomerID = requestData.CustomerID
                };

                var result = _ticketDAO.CalculateVoucher(reqDB);

                if (result.ResponseCode <= 0)
                {
                    return response.returnData(result.ResponseCode, result.ResponseMessage);
                }

                var data = new CalculateVoucherResponseData
                {
                    VoucherID = result.VoucherID,
                    DiscountAmount = result.DiscountAmount
                };

                return response.returnData(data, EResponseCode.SUCCESS, result.ResponseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return response.returnData(EResponseCode.EXCEPTION);
            }
        }
        public Task<DataResponsive<bool>> RequestRefund(RequestRefundRequestData requestData)
        {
            return Task.FromResult(new DataResponsive<bool>().returnData(EResponseCode.FAIL, "D?ng lu?ng ??t v? v? h?y v? local."));
        }

        public Task<DataResponsive> UpdateOrderPayment(OrderPaymentUpdateRequestData requestData)
        {
            return Task.FromResult(new DataResponsive().returnData(EResponseCode.FAIL, "Lu?ng x?c nh?n thanh to?n c? ?? ng?ng."));
        }
        public async Task<DataResponsive> CancelOrderPayment(CancelOrderPaymentRequestData requestData)
        {
            var response = new DataResponsive();
            try
            {
                if (string.IsNullOrWhiteSpace(requestData?.PaymentCode))
                {
                    return response.returnData(EResponseCode.EXCEPTION);
                }

                var order = _ticketDAO.GetOrderById(new TicketOrderGetByIdRequest
                {
                    PaymentCode = requestData.PaymentCode
                });
                if (order.ResponseCode <= 0)
                {
                    return response.returnData(order.ResponseCode, order.ResponseMessage);
                }

                if (order.Status is "SUCCESS" or "FAILED" or "SUSPECT" or "REFUNDED" or "PENDING_REFUND")
                {
                    return response.returnData(EResponseCode.SUCCESS);
                }

                var reqDB = new TicketOrderPaymentUpdateRequest
                {
                    PaymentCode = requestData.PaymentCode,
                    TransCodeGateway = "",
                    Amount = 0,
                    GatewayStatus = "FAILED",
                    Reason = requestData.Reason,
                    ResponsePayload = requestData.ObjectToString()
                };

                var update = _ticketDAO.UpdateOrderPayment(reqDB);
                return response.returnData(update.ResponseCode, update.ResponseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return response.returnData(EResponseCode.EXCEPTION);
            }
        }

        public Task<DataResponsive<CheckoutResponseData>> Checkout(CheckoutRequestData requestData)
        {
            return Task.FromResult(new DataResponsive<CheckoutResponseData>().returnData(EResponseCode.FAIL, "D?ng lu?ng ??t v? v? h?y v? local."));
        }

        public async Task<DataResponsive<bool>> TrackAffiliateClick(AffiliateTrackClickRequestData requestData)
        {
            var response = new DataResponsive<bool>();

            try
            {
                if (string.IsNullOrWhiteSpace(requestData.AffiliateCode))
                {
                    return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "AffiliateCode không hợp lệ");
                }

                var result = _ticketDAO.TrackAffiliateClick(new TicketAffiliateTrackClickRequest
                {
                    AffiliateCode = requestData.AffiliateCode,
                    ShowID = requestData.ShowID,
                    IPAddress = requestData.IPAddress,
                    UserAgent = requestData.UserAgent
                });

                if (result.ResponseCode <= 0)
                {
                    response.returnData(result.ResponseCode, result.ResponseMessage);
                    return response;
                }

                return response.returnData(true, EResponseCode.SUCCESS, result.ResponseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return response.returnData(EResponseCode.EXCEPTION);
            }
        }

        public async Task<DataResponsive<AffiliateResolveShortLinkResponseData>> ResolveAffiliateShortLink(AffiliateResolveShortLinkRequestData requestData)
        {
            var response = new DataResponsive<AffiliateResolveShortLinkResponseData>();

            try
            {
                if (string.IsNullOrWhiteSpace(requestData.ShortCode))
                {
                    return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "ShortCode khong hop le");
                }

                var result = _ticketDAO.ResolveAffiliateShortLink(new TicketAffiliateResolveShortLinkRequest
                {
                    ShortCode = requestData.ShortCode
                });

                if (result.ResponseCode <= 0)
                {
                    return response.returnData(result.ResponseCode, result.ResponseMessage);
                }

                return response.returnData(new AffiliateResolveShortLinkResponseData
                {
                    TargetUrl = result.TargetUrl
                }, EResponseCode.SUCCESS, result.ResponseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return response.returnData(EResponseCode.EXCEPTION);
            }
        }

        public Task<DataResponsive<bool>> PartnerDebtPaymentUpdate(PartnerDebtPaymentUpdateRequestData requestData)
        {
            return Task.FromResult(new DataResponsive<bool>().returnData(EResponseCode.FAIL, "D?ng lu?ng ??t v? v? h?y v? local."));
        }
    }
}
