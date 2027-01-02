using Ts.Dto.CurrencyTypeDtos;
using Ts.Dto.DeliveryPolicyDtos;
using Ts.Dto.ExchangePolicyDtos;
using Ts.Dto.OrderStatusDtos;
using Ts.Dto.ReturnPolicyDtos;
using Ts.Dto.ShopCategoryDtos;
using Ts.ShopIn.Dto.OrderDetailStatusHistoryDtos;
using Ts.ShopIn.Dto.ProductDetailDtos;

namespace Ts.ShopIn.Dto.OrderDetailDtos
{
    public class GetOrderDetailForAdminViewDto : OrderDetailDto
    {
        public OrderStatusDto OrderStatus { get; set; }
        public CurrencyTypeDto CurrencyType { get; set; }
        public OrderDetailStatusHistoryDto OrderDetailStatusHistory { get; set; }
        public DeliveryPolicyDto DeliveryPolicy { get; set; }
        public ShopCategoryDto ShopCategory { get; set; }
        public ExchangePolicyDto ExchangePolicy { get; set; }
        public ReturnPolicyDto ReturnPolicy { get; set; }
        public GetProductDetailForOrderViewDto ProductDetailForView { get; set; }
        public bool IsDownloadable { get; set; }
        public int IsDownloadableRemainingDays { get; set; }
    }
}
