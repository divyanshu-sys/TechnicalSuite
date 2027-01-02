using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Ts.Common.AppInterfaces;
using Ts.Common.Constant.AppConstants;
using Ts.Common.Constant.SiteConstants;
using Ts.Dto;
using Ts.Dto.CurrencyTypeDtos;
using Ts.Dto.OrderStatusDtos;
using Ts.Dto.PaymentStatusDtos;
using Ts.Service.DataInterfaces;
using Ts.ShopIn.Domain.DataTableModels.OrderDataTables;
using Ts.ShopIn.Domain.HelperModels;
using Ts.ShopIn.Domain.Interfaces;
using Ts.ShopIn.Domain.Models;
using Ts.ShopIn.Dto.DataTableDtos.OrderDataTableDtos;
using Ts.ShopIn.Dto.HomeDtos;
using Ts.ShopIn.Dto.OrderDetailDtos;
using Ts.ShopIn.Dto.OrderDtos;
using Ts.ShopIn.Dto.PaymentDtos;
using Ts.ShopIn.Dto.ProductDetailDocumentDtos;
using Ts.ShopIn.Service.DataInterfaces;
using Ts.ShopIn.Service.ExternalInterfaces;
using Ts.ShopIn.Service.HelperModel;

namespace Ts.ShopIn.Service.DataServices
{
    public class OrderService : IOrderService
    {
        private readonly IRazorpayService razorpayService;
        private readonly IUnitOfWork unitOfWork;
        private readonly IShopCategoryService shopCategoryService;
        private readonly IConfiguration configuration;
        private readonly IRandomService randomService;
        private readonly IDropDownService dropDownService;
        private readonly ILogger<OrderService> logger;
        private readonly IEmailShopInMessageService emailShopInMessageService;
        private readonly IMapper mapper;
        private readonly IFileClient fileClient;
        private readonly string apiKey;
        private readonly string keySecret;
        private readonly string webhookSecret;

        public OrderService(IRazorpayService razorpayService, IUnitOfWork unitOfWork,
            IShopCategoryService shopCategoryService, IConfiguration configuration,
            IRandomService randomService, IDropDownService dropDownService, ILogger<OrderService> logger,
            IEmailShopInMessageService emailShopInMessageService, IMapper mapper,
            IFileClient fileClient)
        {
            this.razorpayService = razorpayService;
            this.unitOfWork = unitOfWork;
            this.shopCategoryService = shopCategoryService;
            this.configuration = configuration;
            this.randomService = randomService;
            this.dropDownService = dropDownService;
            this.logger = logger;
            this.emailShopInMessageService = emailShopInMessageService;
            this.mapper = mapper;
            this.fileClient = fileClient;
            apiKey = configuration.GetValue<string>("Razorpay:ApiKey");
            keySecret = configuration.GetValue<string>("Razorpay:KeySecret");
            webhookSecret = configuration.GetValue<string>("Razorpay:WebhookSecret");
        }

        public async Task<ResponseMessageDto<GetRazorpayOrderDto>> CreateRazorpayOrderAsync(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
                throw new ArgumentException(ExceptionMessageConstant.ValueNotSpecified, nameof(userId));

            var responseResult = new ResponseMessageDto<GetRazorpayOrderDto>();

            var user = await unitOfWork.ClientUserRepo.GetForCartOrderAsync(userId);
            if (user == null)
            {
                responseResult.ErrorMessage.Add("User not found.");
                return responseResult;
            }

            var userCartData = await CartCommonService.GetCartByUserIdAsync(unitOfWork, shopCategoryService, configuration, userId);
            if (userCartData.TotalAvailableItemCount == 0)
            {
                responseResult.ErrorMessage.Add("Please add available item to you cart.");
                return responseResult;
            }

            var paymentModes = await dropDownService.GetPaymentModesAsync();
            var paymentMode = paymentModes.FirstOrDefault(x => x.Name == PaymentModeConstant.Online);

            var orderStatuses = await dropDownService.GetOrderStatusesAsync();

            var currencyTypes = await dropDownService.GetCurrencyTypesAsync();
            var currencyType = currencyTypes.FirstOrDefault(x => x.Letter == userCartData.CurrencyLetter);

            var paymentGatewayTypes = await dropDownService.GetPaymentGatewayTypesAsync();
            var paymentGatewayType = paymentGatewayTypes.FirstOrDefault(x => x.Name == PaymentGatewayTypeConstant.Razorpay);

            OrderStatusDto orderStatusDto;
            var orderStatusHelperModels = new List<OrderDetailStatusHelperModel>();

            var currentUtcNow = DateTime.UtcNow;

            if (userCartData.TotalAvailableItemAmount > 0)
            {
                orderStatusDto = orderStatuses.FirstOrDefault(x => x.Name == OrderStatusConstant.OrderInitiated);
                orderStatusHelperModels.Add(new()
                {
                    Status = orderStatusDto.Name,
                    AddedOn = currentUtcNow
                });
            }
            else
            {
                orderStatusDto = orderStatuses.FirstOrDefault(x => x.Name == OrderStatusConstant.OrderCompleted);
                orderStatusHelperModels.Add(new()
                {
                    Status = orderStatusDto.Name,
                    AddedOn = currentUtcNow
                });
            }

            var clientName = $"{user.FirstName} {user.LastName}".Trim();

            var strategy = unitOfWork.CreateExecutionStrategy();
            try
            {
                Order order = null;

                await strategy.ExecuteAsync(async () =>
                {
                    order = null;

                    await unitOfWork.BeginTransactionAsync();
                    try
                    {
                        var siteSetting = await unitOfWork.NextOrderSettingRepo.GetWithLockFirstOrDefaultAsync();
                        if (siteSetting == null)
                        {
                            responseResult.ErrorMessage.Add("Site setting not found. Please contact admin.");
                        }
                        else
                        {
                            var orderNumber = randomService.GenerateOrderNumber(user.FirstName, 3, siteSetting.NextOrderNumber.ToString());

                            order = new Order
                            {
                                OrderNumber = orderNumber,
                                ClientName = clientName,
                                PaymentModeId = paymentMode.Id,
                                TotalItemCount = userCartData.TotalAvailableItemCount,
                                CurrencyTypeId = currencyType.Id,
                                TotalAmount = userCartData.TotalAvailableItemAmount,
                                UserId = userId,
                                OrderedOn = currentUtcNow,
                                OrderDetails = userCartData.ProductDetails.Where(x => x.ProductDetail.IsAvailable).Select(x => new OrderDetail
                                {
                                    OrderStatusId = orderStatusDto.Id,
                                    ProductDetailId = x.ProductDetailId,
                                    Title = x.ProductDetail.Title,
                                    ItemCount = x.ItemCount,
                                    CurrencyTypeId = currencyType.Id,
                                    ItemPrice = x.ProductDetail.Price,
                                    TotalPrice = x.TotalPrice,
                                    ShopCategoryId = x.ProductDetail.ShopCategoryId,
                                    ExchangePolicyId = x.ProductDetail.ExchangePolicyId,
                                    DeliveryPolicyId = x.ProductDetail.DeliveryPolicyId,
                                    ReturnPolicyId = x.ProductDetail.ReturnPolicyId,
                                    CreatedOn = currentUtcNow,
                                    UpdatedOn = orderStatusDto.Name == OrderStatusConstant.OrderCompleted ? currentUtcNow : null,
                                    OrderDetailStatusHistory = new()
                                    {
                                        OrderStatuses = JsonConvert.SerializeObject(orderStatusHelperModels)
                                    }
                                }).ToList()
                            };

                            siteSetting.NextOrderNumber += 1;

                            unitOfWork.OrderRepo.Create(order);
                            await unitOfWork.SaveChangesAsync();
                            if (userCartData.TotalAvailableItemAmount == 0)
                            {
                                await unitOfWork.CartRepo.DeleteByUserIdAsync(userId);
                            }
                        }
                        await unitOfWork.CommitAsync();
                    }
                    catch
                    {
                        await unitOfWork.RollbackAsync();
                        throw;
                    }
                });

                if (order == null)
                    return responseResult;

                if (userCartData.TotalAvailableItemAmount > 0)
                {
                    var razorpayOrder = await razorpayService.CreateOrderAsync(userCartData.TotalAvailableItemAmount, userCartData.CurrencyLetter, order.OrderNumber, apiKey, keySecret);

                    if (razorpayOrder == null)
                    {
                        responseResult.ErrorMessage.Add("Razorpay order creation failed. Please try again.");
                    }
                    else
                    {
                        order.Payment = new()
                        {
                            Pay_Order_Id = razorpayOrder.Id,
                            PaymentGatewayTypeId = paymentGatewayType.Id,
                            CreatedOn = currentUtcNow
                        };

                        await unitOfWork.SaveChangesAsync();

                        var productDescription = $"OrderNumber: {order.OrderNumber}";

                        responseResult.Data = new()
                        {
                            RazorpayApiKey = apiKey,
                            IsPaymentRequired = true,
                            Order_Id = razorpayOrder.Id,
                            ClientName = clientName,
                            ClientEmail = user.Email,
                            ClientFullPhoneCodeNumber = user.PhoneNumberConfirmed ? $"{user.PhoneCode}{user.PhoneNumber}" : null,
                            OrderNumber = order.OrderNumber,
                            Description = productDescription
                        };
                    }
                }
                else
                {
                    responseResult.Data = new();
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error creating order.");
                responseResult.ErrorMessage.Add("Database operation failed. please try again.");
            }

            return responseResult;
        }

        public async Task<ResponseMessageDto<bool>> VerifyRazorpayOrderPaymentAsync(VerifyRazorpayPaymentDto modelDto, string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
                throw new ArgumentException(ExceptionMessageConstant.ValueNotSpecified, nameof(userId));

            var responseResult = new ResponseMessageDto<bool>();

            var razorpayPayment = await razorpayService.VerifyOrderPaymentAsync(modelDto.Razorpay_Payment_Id, modelDto.Razorpay_Order_Id, modelDto.Razorpay_Signature, apiKey, keySecret);
            if (razorpayPayment == null)
            {
                responseResult.ErrorMessage.Add("Payment verification failed. Please check your order page after sometime.");
                return responseResult;
            }

            var paymentGatewayTypes = await dropDownService.GetPaymentGatewayTypesAsync();
            var paymentStatuses = await dropDownService.GetPaymentStatusesAsync();
            var orderStatuses = await dropDownService.GetOrderStatusesAsync();
            var currencyTypes = await dropDownService.GetCurrencyTypesAsync();

            var strategy = unitOfWork.CreateExecutionStrategy();
            try
            {
                var sendEmail = false;
                PaymentStatusDto newPaymentStatus = null;
                Payment entity = null;

                await strategy.ExecuteAsync(async () =>
                {
                    sendEmail = false;
                    newPaymentStatus = null;
                    entity = null;

                    await unitOfWork.BeginTransactionAsync();
                    try
                    {
                        entity = await unitOfWork.PaymentRepo.GetRazorpayPaymentWithLockByAsync(null, razorpayPayment.OrderId, userId);
                        if (entity == null)
                        {
                            responseResult.ErrorMessage.Add("Payment not found.");
                        }
                        else
                        {
                            var paymentGatewayType = paymentGatewayTypes.FirstOrDefault(x => x.Id == entity.PaymentGatewayTypeId);

                            var razorpayPaymentStatus = paymentStatuses.Where(x => x.PaymentGatewayTypeId == paymentGatewayType.Id);
                            var oldPaymentStatus = razorpayPaymentStatus.FirstOrDefault(x => x.Id == entity.PaymentStatusId);
                            newPaymentStatus = razorpayPaymentStatus.FirstOrDefault(x => x.Name.Equals(razorpayPayment.Status, StringComparison.OrdinalIgnoreCase));

                            var orderStatus = orderStatuses.FirstOrDefault(x => x.Name == RazorpayPaymentStatusConstant.GetOrderStatusConstantBy(newPaymentStatus.Name));

                            var isValidTransition = RazorpayPaymentStatusConstant.IsValidTransition(oldPaymentStatus?.Name, newPaymentStatus.Name);

                            if (newPaymentStatus.Name != RazorpayPaymentStatusConstant.Failed)
                            {
                                await unitOfWork.CartRepo.DeleteByUserIdAsync(userId);
                            }

                            if (IsPaymentTransitionCorrect(razorpayPayment, entity, isValidTransition))
                            {
                                SetPaymentCommon(razorpayPayment, orderStatus, entity, newPaymentStatus, currencyTypes);
                                await unitOfWork.SaveChangesAsync();
                                sendEmail = true;
                            }
                        }
                        await unitOfWork.CommitAsync();
                        responseResult.Data = true;
                    }
                    catch
                    {
                        await unitOfWork.RollbackAsync();
                        throw;
                    }
                });

                if (sendEmail && newPaymentStatus?.Name != RazorpayPaymentStatusConstant.Authorized)
                    _ = emailShopInMessageService.NotifyOrderStatusAsync(RazorpayPaymentStatusConstant.GetPaymentStatusConstantStatusMessageBy(newPaymentStatus.Name), entity.Order.OrderNumber, entity.Order.OrderedBy.Email, entity.Order.ClientName, logger);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error verifying payment.");
                responseResult.ErrorMessage.Add("Payment is successfull, database operation failed. Please check your order after sometime.");
            }

            return responseResult;
        }

        public async Task<ResponseMessageDto<GetPaymentStatusDto>> GetRazorpayPaymentStatusAsync(string razorpayPaymentId, string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
                throw new ArgumentException(ExceptionMessageConstant.ValueNotSpecified, nameof(userId));

            var responseResult = new ResponseMessageDto<GetPaymentStatusDto>();

            var razorpayPayment = await razorpayService.GetPaymentByPaymentIdAsync(razorpayPaymentId, apiKey, keySecret);
            if (razorpayPayment == null)
            {
                responseResult.ErrorMessage.Add("Payment verification failed. Please contact admin.");
                return responseResult;
            }

            var paymentGatewayTypes = await dropDownService.GetPaymentGatewayTypesAsync();
            var paymentStatuses = await dropDownService.GetPaymentStatusesAsync();
            var orderStatuses = await dropDownService.GetOrderStatusesAsync();
            var currencyTypes = await dropDownService.GetCurrencyTypesAsync();

            var strategy = unitOfWork.CreateExecutionStrategy();
            try
            {
                var sendEmail = false;
                PaymentStatusDto newPaymentStatus = null;
                string paymentStatusMessage = null;
                Payment entity = null;

                await strategy.ExecuteAsync(async () =>
                {
                    sendEmail = false;
                    newPaymentStatus = null;
                    paymentStatusMessage = null;
                    entity = null;

                    await unitOfWork.BeginTransactionAsync();
                    try
                    {
                        entity = await unitOfWork.PaymentRepo.GetRazorpayPaymentWithLockByAsync(razorpayPaymentId, razorpayPayment.OrderId, userId);
                        if (entity == null)
                        {
                            responseResult.ErrorMessage.Add("Payment not found.");
                        }
                        else
                        {
                            var paymentGatewayType = paymentGatewayTypes.FirstOrDefault(x => x.Id == entity.PaymentGatewayTypeId);

                            if (paymentGatewayType.Name == PaymentGatewayTypeConstant.Razorpay)
                            {
                                var razorpayPaymentStatus = paymentStatuses.Where(x => x.PaymentGatewayTypeId == paymentGatewayType.Id);

                                var oldPaymentStatus = razorpayPaymentStatus.FirstOrDefault(x => x.Id == entity.PaymentStatusId);
                                newPaymentStatus = razorpayPaymentStatus.FirstOrDefault(x => x.Name == razorpayPayment.Status);

                                var orderStatus = orderStatuses.FirstOrDefault(x => x.Name == RazorpayPaymentStatusConstant.GetOrderStatusConstantBy(newPaymentStatus.Name));

                                paymentStatusMessage = RazorpayPaymentStatusConstant.GetPaymentStatusConstantStatusMessageBy(newPaymentStatus.Name);

                                var isValidTransition = RazorpayPaymentStatusConstant.IsValidTransition(oldPaymentStatus?.Name, newPaymentStatus.Name);

                                if (IsPaymentTransitionCorrect(razorpayPayment, entity, isValidTransition))
                                {
                                    SetPaymentCommon(razorpayPayment, orderStatus, entity, newPaymentStatus, currencyTypes);

                                    await unitOfWork.SaveChangesAsync();
                                    sendEmail = true;
                                }
                            }
                            else
                            {
                                responseResult.ErrorMessage.Add("No Payment Gateway Type found for the payment.");
                            }
                        }

                        await unitOfWork.CommitAsync();

                        responseResult.Data = new()
                        {
                            PaymentStatus = paymentStatusMessage,
                            OrderNumber = entity.Order.OrderNumber
                        };
                    }
                    catch
                    {
                        await unitOfWork.RollbackAsync();
                        throw;
                    }
                });

                if (sendEmail && newPaymentStatus.Name != RazorpayPaymentStatusConstant.Authorized)
                    _ = emailShopInMessageService.NotifyOrderStatusAsync(paymentStatusMessage, entity.Order.OrderNumber, entity.Order.OrderedBy.Email, entity.Order.ClientName, logger);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error fetching payment status.");
                responseResult.ErrorMessage.Add("Database operation failed. Please check your order after sometime.");
            }

            return responseResult;
        }

        public async Task<IEnumerable<GetOrderForViewDto>> GetForListViewAsync(OrderDataTableForViewRequestDto modelDto, string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
                throw new ArgumentException(ExceptionMessageConstant.ValueNotSpecified, nameof(userId));

            var result = new List<GetOrderForViewDto>();

            var currencyTypes = await dropDownService.GetCurrencyTypesAsync();
            var orderstatuses = await dropDownService.GetOrderStatusesAsync();
            var deliveryPolicies = await dropDownService.GetDeliveryPoliciesAsync();
            var shopCategories = await shopCategoryService.GetAllAsync();

            var model = mapper.Map<OrderDataTableForViewRequest>(modelDto);
            var entities = await unitOfWork.OrderRepo.GetForListViewAsync(model, userId, orderstatuses.FirstOrDefault(x => x.Name == OrderStatusConstant.OrderInitiated).Id);

            foreach (var order in entities)
            {
                var orderForViewDto = mapper.Map<GetOrderForViewDto>(order);

                var currencyType = currencyTypes.FirstOrDefault(x => x.Id == order.CurrencyTypeId);
                orderForViewDto.CurrencyType = currencyType;

                orderForViewDto.TotalAmount = CommonProductDetailService.RoundingToDecimal(order.TotalAmount, currencyType.Letter);

                orderForViewDto.OrderDetailsForView = [];
                foreach (var orderDetail in order.OrderDetails)
                {
                    var orderDetailForViewDto = mapper.Map<GetOrderDetailForViewDto>(orderDetail);

                    var orderStatus = orderstatuses.FirstOrDefault(x => x.Id == orderDetail.OrderStatusId);
                    orderDetailForViewDto.OrderStatus = orderStatus;

                    var currencyTypeOrderDetail = currencyTypes.FirstOrDefault(x => x.Id == orderDetail.CurrencyTypeId);
                    orderDetailForViewDto.CurrencyType = currencyTypeOrderDetail;

                    orderDetailForViewDto.ItemPrice = CommonProductDetailService.RoundingToDecimal(orderDetail.ItemPrice, currencyTypeOrderDetail.Letter);
                    orderDetailForViewDto.TotalPrice = CommonProductDetailService.RoundingToDecimal(orderDetail.TotalPrice, currencyTypeOrderDetail.Letter);

                    var deliveryPolicy = deliveryPolicies.FirstOrDefault(x => x.Id == orderDetail.DeliveryPolicyId);
                    orderDetailForViewDto.DeliveryPolicy = deliveryPolicy;

                    var downloadableIds = CommonProductDetailService.GetDownloadableIdsForDeliveryPolicy(deliveryPolicies);
                    if ((orderStatus.Name == OrderStatusConstant.OrderCompleted || orderStatus.Name == OrderStatusConstant.OrderPaymentRefundFailed) && downloadableIds.Contains(orderDetail.DeliveryPolicyId))
                    {
                        orderDetailForViewDto.IsDownloadable = true;
                        var days = (DateTime.UtcNow - orderDetail.UpdatedOn).Value.Days;
                        if (days < deliveryPolicy.DeliveryInDays)
                        {
                            orderDetailForViewDto.IsDownloadableRemainingDays = deliveryPolicy.DeliveryInDays - days;
                        }
                    }

                    if (orderStatus.Name == OrderStatusConstant.OrderPaymentRefunded)
                    {
                        orderForViewDto.RefundedAmount += orderDetail.TotalPrice;
                    }

                    if (orderDetail.ProductDetail != null)
                        orderDetailForViewDto.ProductDetailForView = CommonProductDetailService.SetProductDetailForListViewDto(configuration, orderDetail.ProductDetail, shopCategories);
                    orderForViewDto.OrderDetailsForView.Add(orderDetailForViewDto);
                }

                if (orderForViewDto.RefundedAmount > 0)
                {
                    orderForViewDto.RefundedAmount = CommonProductDetailService.RoundingToDecimal(orderForViewDto.RefundedAmount, currencyType.Letter);
                }

                result.Add(orderForViewDto);
            }

            return result;
        }

        public async Task<ResponseMessageDto<DownloadDocumentDto>> GetProductDocumentDetailAsync(int orderDetailId, string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
                throw new ArgumentException(ExceptionMessageConstant.ValueNotSpecified, nameof(userId));

            var responseResult = new ResponseMessageDto<DownloadDocumentDto>();

            var orderStatuses = await dropDownService.GetOrderStatusesAsync();
            var orderStatusCompleted = orderStatuses.FirstOrDefault(x => x.Name == OrderStatusConstant.OrderCompleted);
            var orderStatusRefundFailed = orderStatuses.FirstOrDefault(x => x.Name == OrderStatusConstant.OrderPaymentRefundFailed);

            var entity = await unitOfWork.OrderDetailRepo.GetByAsync(orderDetailId, userId, orderStatusCompleted.Id, orderStatusRefundFailed.Id);
            if (entity == null)
            {
                responseResult.ErrorMessage.Add("OrderDetail was not found.");
                return responseResult;
            }

            if (entity.ProductDetail == null)
            {
                responseResult.ErrorMessage.Add("ProductDetail was not found.");
                return responseResult;
            }

            if (entity.ProductDetail.ProductDetailDocument == null)
            {
                responseResult.ErrorMessage.Add("Document was not found.");
                return responseResult;
            }

            var deliveryPolicies = await dropDownService.GetDeliveryPoliciesAsync();
            var deliveryPolicy = deliveryPolicies.FirstOrDefault(x => x.Id == entity.DeliveryPolicyId);

            var days = (DateTime.UtcNow - entity.UpdatedOn).Value.Days;
            if (days >= deliveryPolicy.DeliveryInDays)
            {
                responseResult.ErrorMessage.Add($"0 Days left out of {deliveryPolicy.DeliveryInDays}");
                return responseResult;
            }

            var dateUtc = DateTime.UtcNow;
            var downloadDocumentDto = new DownloadDocumentDto
            {
                Token = fileClient.GetEncryptedFileToken(dateUtc, RoleConstant.ShopInUser),
                FileUrl = fileClient.DownloadDocumentUrl,
                EncryptedFileName = fileClient.GetEncryptedFileName(entity.ProductDetail.ProductDetailDocument.Document, dateUtc),
                AuthType = "Basic"
            };
            responseResult.Data = downloadDocumentDto;

            return responseResult;
        }

        public async Task<ResponseMessageDto<bool>> ProcessRazorpayWebhookAsync(string requestBody, string receivedSignature)
        {
            var responseResult = new ResponseMessageDto<bool>();

            var razorpayPayment = await razorpayService.VerifyWebhookAsync(requestBody, receivedSignature, webhookSecret);
            if (razorpayPayment == null)
            {
                responseResult.ErrorMessage.Add("Webhook payment verification failed.");
                return responseResult;
            }

            var paymentGatewayTypes = await dropDownService.GetPaymentGatewayTypesAsync();
            var paymentStatuses = await dropDownService.GetPaymentStatusesAsync();
            var orderStatuses = await dropDownService.GetOrderStatusesAsync();
            var currencyTypes = await dropDownService.GetCurrencyTypesAsync();

            var strategy = unitOfWork.CreateExecutionStrategy();
            try
            {
                var sendEmail = false;
                PaymentStatusDto newPaymentStatus = null;
                Payment entity = null;

                await strategy.ExecuteAsync(async () =>
                {
                    sendEmail = false;
                    newPaymentStatus = null;
                    entity = null;

                    await unitOfWork.BeginTransactionAsync();
                    try
                    {
                        entity = await unitOfWork.PaymentRepo.GetRazorpayPaymentWithLockByAsync(null, razorpayPayment.OrderId, null);
                        if (entity == null)
                        {
                            responseResult.ErrorMessage.Add("Payment not found.");
                        }
                        else
                        {
                            var paymentGatewayType = paymentGatewayTypes.FirstOrDefault(x => x.Id == entity.PaymentGatewayTypeId);

                            var razorpayPaymentStatus = paymentStatuses.Where(x => x.PaymentGatewayTypeId == paymentGatewayType.Id);
                            var oldPaymentStatus = razorpayPaymentStatus.FirstOrDefault(x => x.Id == entity.PaymentStatusId);
                            newPaymentStatus = razorpayPaymentStatus.FirstOrDefault(x => x.Name.Equals(razorpayPayment.Status, StringComparison.OrdinalIgnoreCase));

                            var orderStatus = orderStatuses.FirstOrDefault(x => x.Name == RazorpayPaymentStatusConstant.GetOrderStatusConstantBy(newPaymentStatus.Name));

                            var isValidTransition = RazorpayPaymentStatusConstant.IsValidTransition(oldPaymentStatus?.Name, newPaymentStatus.Name);

                            if (IsPaymentTransitionCorrect(razorpayPayment, entity, isValidTransition))
                            {
                                SetPaymentCommon(razorpayPayment, orderStatus, entity, newPaymentStatus, currencyTypes);

                                await unitOfWork.SaveChangesAsync();
                                sendEmail = true;
                            }
                        }
                        await unitOfWork.CommitAsync();
                        responseResult.Data = true;
                    }
                    catch
                    {
                        await unitOfWork.RollbackAsync();
                        throw;
                    }
                });

                if (sendEmail && newPaymentStatus.Name != RazorpayPaymentStatusConstant.Authorized)
                    _ = emailShopInMessageService.NotifyOrderStatusAsync(RazorpayPaymentStatusConstant.GetPaymentStatusConstantStatusMessageBy(newPaymentStatus.Name), entity.Order.OrderNumber, entity.Order.OrderedBy.Email, entity.Order.ClientName, logger);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error processing razorpay webhook.");
                responseResult.ErrorMessage.Add("Payment verification is successfull, database operation failed.");
            }

            return responseResult;
        }

        private static bool IsPaymentTransitionCorrect(RazorpayPaymentHelperModel razorpayPayment, Payment entity, bool isValidTransition)
        {
            return entity.Pay_Created_At == null || entity.Pay_Payment_Id != razorpayPayment.Id || isValidTransition;
        }

        private static void SetPaymentCommon(RazorpayPaymentHelperModel razorpayPayment, OrderStatusDto orderStatus, Payment entity, PaymentStatusDto newPaymentStatus, IEnumerable<CurrencyTypeDto> currencyTypes)
        {
            var currentUtcNow = DateTime.UtcNow;

            entity.Pay_Amount = CommonProductDetailService.ConvertToDecimal(razorpayPayment.Amount, razorpayPayment.Currency);
            var currencyType = currencyTypes.FirstOrDefault(x => x.Letter == razorpayPayment.Currency);
            entity.Pay_CurrencyTypeId = currencyType.Id;
            entity.Pay_Method = razorpayPayment.Method;
            entity.Pay_Payment_Id = razorpayPayment.Id;
            entity.Pay_Amount_Refunded = CommonProductDetailService.ConvertToDecimal(razorpayPayment.AmountRefunded, razorpayPayment.Currency);
            entity.Pay_Refund_Status = razorpayPayment.RefundStatus;
            entity.Pay_Created_At = razorpayPayment.CreatedAt;
            entity.PaymentStatusId = newPaymentStatus.Id;
            entity.UpdatedOn = currentUtcNow;

            var paymentStatusHelperModel = JsonConvert.DeserializeObject<List<PaymentStatusHelperModel>>(entity.PaymentStatusHistory?.PaymentStatuses ?? "[]");
            paymentStatusHelperModel.Add(new()
            {
                Status = newPaymentStatus.Name,
                AddedOn = currentUtcNow
            });

            if (entity.PaymentStatusHistory == null)
            {
                entity.PaymentStatusHistory = new()
                {
                    PaymentStatuses = JsonConvert.SerializeObject(paymentStatusHelperModel)
                };
            }
            else
            {
                entity.PaymentStatusHistory.PaymentStatuses = JsonConvert.SerializeObject(paymentStatusHelperModel);
            }

            entity.Order.OrderDetails.ForEach(x =>
            {
                if (x.OrderStatusId != orderStatus.Id)
                {
                    x.OrderStatusId = orderStatus.Id;
                    x.UpdatedOn = currentUtcNow;

                    var orderStatusHelperModel = JsonConvert.DeserializeObject<List<OrderDetailStatusHelperModel>>(x.OrderDetailStatusHistory?.OrderStatuses ?? "[]");
                    orderStatusHelperModel.Add(new()
                    {
                        Status = orderStatus.Name,
                        AddedOn = currentUtcNow
                    });

                    if (x.OrderDetailStatusHistory == null)
                    {
                        x.OrderDetailStatusHistory = new()
                        {
                            OrderStatuses = JsonConvert.SerializeObject(orderStatusHelperModel)
                        };
                    }
                    else
                    {
                        x.OrderDetailStatusHistory.OrderStatuses = JsonConvert.SerializeObject(orderStatusHelperModel);
                    }
                }
            });
        }

        public async Task<decimal> GetTotalRevenue(DateTimeOffset? startDate = null, DateTimeOffset? endDate = null)
        {
            var orderStatuses = await dropDownService.GetOrderStatusesAsync();
            var orderCompleted = orderStatuses.FirstOrDefault(x => x.Name == OrderStatusConstant.OrderCompleted);
            var orderRefundFailed = orderStatuses.FirstOrDefault(x => x.Name == OrderStatusConstant.OrderPaymentRefundFailed);

            return await unitOfWork.OrderDetailRepo.GetTotalPriceAsync(startDate, endDate, orderCompleted.Id, orderRefundFailed.Id);
        }

        public async Task<ChartResponseDto> GetTotalSalesDataAsync(DateTimeOffset? startDate = null, DateTimeOffset? endDate = null)
        {
            var orderStatuses = await dropDownService.GetOrderStatusesAsync();
            var orderCompleted = orderStatuses.FirstOrDefault(x => x.Name == OrderStatusConstant.OrderCompleted);
            var orderRefundFailed = orderStatuses.FirstOrDefault(x => x.Name == OrderStatusConstant.OrderPaymentRefundFailed);

            var data = await unitOfWork.OrderDetailRepo.GetTotalPriceByMonthsAsync(startDate, endDate, orderCompleted.Id, orderRefundFailed.Id);

            //Order by FY start year, then Apr (1) -> Mar (12)
            var ordered = data
                .OrderBy(x => x.Month >= 4 ? x.Year : x.Year - 1)
                .ThenBy(x => x.Month >= 4 ? x.Month - 3 : x.Month + 9)
                .ToList();

            return new ChartResponseDto
            {
                Labels = ordered
                    .Select(x => $"{TimeZoneInfoConstant.MonthNames[x.Month - 1]} {x.Year}")
                    .ToList(),
                Datasets = ordered
                    .Select(x => x.TotalPrice)
                    .ToList()
            };
        }

        public async Task<DataTableResponseDto<GetOrderDataTableDto>> GetAllAsync(OrderDataTableRequestDto modelDto)
        {
            var model = mapper.Map<OrderDataTableRequest>(modelDto);

            var responseResult = new DataTableResponseDto<GetOrderDataTableDto>
            {
                AaData = mapper.Map<List<GetOrderDataTableDto>>(await unitOfWork.OrderRepo.GetAllAsync(model)),
                RecordsTotal = await unitOfWork.OrderRepo.GetTotalCountAsync()
            };

            if (responseResult.AaData.Count > 0)
            {
                var currencyTypes = await dropDownService.GetCurrencyTypesAsync();
                var paymentGatewayTypes = await dropDownService.GetPaymentGatewayTypesAsync();
                var paymentStatuses = await dropDownService.GetPaymentStatusesAsync();

                foreach (var item in responseResult.AaData)
                {
                    var orderCurrencyType = currencyTypes.FirstOrDefault(x => x.Id == item.CurrencyTypeId);
                    item.CurrencyType = orderCurrencyType;

                    if (item.Payment != null)
                    {
                        var paymentGatewayType = paymentGatewayTypes.FirstOrDefault(x => x.Id == item.Payment.PaymentGatewayTypeId);
                        item.Payment.PaymentGatewayType = paymentGatewayType;

                        var gatewayPaymentStatus = paymentStatuses.Where(x => x.PaymentGatewayTypeId == paymentGatewayType.Id);
                        item.Payment.PaymentStatus = gatewayPaymentStatus.FirstOrDefault(x => x.Id == item.Payment.PaymentStatusId);

                        if (item.Payment.Pay_CurrencyTypeId.HasValue)
                        {
                            var paymentCurrencyType = currencyTypes.FirstOrDefault(x => x.Id == item.Payment.Pay_CurrencyTypeId);
                            item.Payment.CurrencyType = paymentCurrencyType;
                        }
                    }
                }
            }

            if (!string.IsNullOrWhiteSpace(modelDto.Search?.Value))
                responseResult.RecordsFiltered = await unitOfWork.OrderRepo.GetRecordsFilteredAsync(model);
            else
                responseResult.RecordsFiltered = responseResult.RecordsTotal;
            return responseResult;
        }

        public async Task<ResponseMessageDto<GetOrderForAdminViewDto>> GetForAdminViewAsync(int id)
        {
            var responseResult = new ResponseMessageDto<GetOrderForAdminViewDto>();

            var currencyTypes = await dropDownService.GetCurrencyTypesAsync();
            var orderstatuses = await dropDownService.GetOrderStatusesAsync();
            var deliveryPolicies = await dropDownService.GetDeliveryPoliciesAsync();
            var shopCategories = await shopCategoryService.GetAllAsync();
            var paymentModes = await dropDownService.GetPaymentModesAsync();
            var exchangePolicies = await dropDownService.GetExchangePoliciesAsync();
            var returnPolicies = await dropDownService.GetReturnPoliciesAsync();

            var entity = await unitOfWork.OrderRepo.GetForAdminViewAsync(id);

            var orderForAdminViewDto = mapper.Map<GetOrderForAdminViewDto>(entity);

            var currencyType = currencyTypes.FirstOrDefault(x => x.Id == entity.CurrencyTypeId);
            orderForAdminViewDto.CurrencyType = currencyType;

            var paymentMode = paymentModes.FirstOrDefault(x => x.Id == entity.PaymentModeId);
            orderForAdminViewDto.PaymentMode = paymentMode;

            orderForAdminViewDto.TotalAmount = CommonProductDetailService.RoundingToDecimal(entity.TotalAmount, currencyType.Letter);

            if (orderForAdminViewDto.Payment != null)
            {
                if (orderForAdminViewDto.Payment.Pay_CurrencyTypeId.HasValue)
                {
                    var payCurrencyType = currencyTypes.FirstOrDefault(x => x.Id == orderForAdminViewDto.Payment.Pay_CurrencyTypeId);
                    orderForAdminViewDto.Payment.CurrencyType = payCurrencyType;
                    if (orderForAdminViewDto.Payment.Pay_Amount.HasValue)
                    {
                        orderForAdminViewDto.Payment.Pay_Amount = CommonProductDetailService.RoundingToDecimal(orderForAdminViewDto.Payment.Pay_Amount.Value, payCurrencyType.Letter);
                    }

                    if (orderForAdminViewDto.Payment.Pay_Amount_Refunded.HasValue)
                    {
                        orderForAdminViewDto.Payment.Pay_Amount_Refunded = CommonProductDetailService.RoundingToDecimal(orderForAdminViewDto.Payment.Pay_Amount_Refunded.Value, payCurrencyType.Letter);
                    }
                }

                var paymentGatewayTypes = await dropDownService.GetPaymentGatewayTypesAsync();
                var paymentStatuses = await dropDownService.GetPaymentStatusesAsync();

                var paymentGatewayType = paymentGatewayTypes.FirstOrDefault(x => x.Id == entity.Payment.PaymentGatewayTypeId);
                orderForAdminViewDto.Payment.PaymentGatewayType = paymentGatewayType;

                var paymentStatus = paymentStatuses.FirstOrDefault(x => x.Id == entity.Payment.PaymentStatusId);
                orderForAdminViewDto.Payment.PaymentStatus = paymentStatus;
            }

            orderForAdminViewDto.OrderDetailsForView = [];
            foreach (var orderDetail in entity.OrderDetails)
            {
                var orderDetailForAdminViewDto = mapper.Map<GetOrderDetailForAdminViewDto>(orderDetail);

                var orderStatus = orderstatuses.FirstOrDefault(x => x.Id == orderDetail.OrderStatusId);
                orderDetailForAdminViewDto.OrderStatus = orderStatus;

                var currencyTypeOrderDetail = currencyTypes.FirstOrDefault(x => x.Id == orderDetail.CurrencyTypeId);
                orderDetailForAdminViewDto.CurrencyType = currencyTypeOrderDetail;

                orderDetailForAdminViewDto.ItemPrice = CommonProductDetailService.RoundingToDecimal(orderDetail.ItemPrice, currencyTypeOrderDetail.Letter);
                orderDetailForAdminViewDto.TotalPrice = CommonProductDetailService.RoundingToDecimal(orderDetail.TotalPrice, currencyTypeOrderDetail.Letter);

                var deliveryPolicy = deliveryPolicies.FirstOrDefault(x => x.Id == orderDetail.DeliveryPolicyId);
                orderDetailForAdminViewDto.DeliveryPolicy = deliveryPolicy;

                var shopCategory = shopCategories.FirstOrDefault(x => x.Id == orderDetail.ShopCategoryId);
                orderDetailForAdminViewDto.ShopCategory = shopCategory;

                var exchangePolicy = exchangePolicies.FirstOrDefault(x => x.Id == orderDetail.ExchangePolicyId);
                orderDetailForAdminViewDto.ExchangePolicy = exchangePolicy;

                var returnPolicy = returnPolicies.FirstOrDefault(x => x.Id == orderDetail.ReturnPolicyId);
                orderDetailForAdminViewDto.ReturnPolicy = returnPolicy;

                var downloadableIds = CommonProductDetailService.GetDownloadableIdsForDeliveryPolicy(deliveryPolicies);
                if ((orderStatus.Name == OrderStatusConstant.OrderCompleted || orderStatus.Name == OrderStatusConstant.OrderPaymentRefundFailed) && downloadableIds.Contains(orderDetail.DeliveryPolicyId))
                {
                    orderDetailForAdminViewDto.IsDownloadable = true;
                    var days = (DateTime.UtcNow - orderDetail.UpdatedOn).Value.Days;
                    if (days < deliveryPolicy.DeliveryInDays)
                    {
                        orderDetailForAdminViewDto.IsDownloadableRemainingDays = deliveryPolicy.DeliveryInDays - days;
                    }
                }

                if (orderStatus.Name == OrderStatusConstant.OrderPaymentRefunded)
                {
                    orderForAdminViewDto.RefundedAmount += orderDetail.TotalPrice;
                }

                if (orderDetail.ProductDetail != null)
                    orderDetailForAdminViewDto.ProductDetailForView = CommonProductDetailService.SetProductDetailForOrderViewDto(configuration, orderDetail.ProductDetail, shopCategories);
                orderForAdminViewDto.OrderDetailsForView.Add(orderDetailForAdminViewDto);
            }

            if (orderForAdminViewDto.RefundedAmount > 0)
            {
                orderForAdminViewDto.RefundedAmount = CommonProductDetailService.RoundingToDecimal(orderForAdminViewDto.RefundedAmount, currencyType.Letter);
            }

            responseResult.Data = orderForAdminViewDto;

            return responseResult;
        }
    }
}
