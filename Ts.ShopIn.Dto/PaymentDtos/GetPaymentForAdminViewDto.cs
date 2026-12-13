using Ts.ShopIn.Dto.PaymentStatusHistoryDtos;

namespace Ts.ShopIn.Dto.PaymentDtos
{
    public class GetPaymentForAdminViewDto : GetPaymentDataTableDto
    {
        public PaymentStatusHistoryDto PaymentStatusHistory { get; set; }
    }
}
