using System.ComponentModel.DataAnnotations;
using Ts.Client.ViewModels;
using Ts.Client.ViewModels.PaymentModeVms;
using Ts.Common.HelperExtensions;
using Ts.ShopIn.Client.ViewModels.ClientUserVms;
using Ts.ShopIn.Client.ViewModels.OrderDetailVms;
using Ts.ShopIn.Client.ViewModels.PaymentVms;

namespace Ts.ShopIn.Client.ViewModels.OrderVms
{
    public class OrderVm
    {
        public int Id { get; set; }

        [Display(Name = "Order Number")]
        public string OrderNumber { get; set; }

        [Display(Name = "Client Name")]
        public string ClientName { get; set; }

        [Display(Name = "Payment Mode")]
        public int PaymentModeId { get; set; }

        [Display(Name = "Total Qty")]
        public int TotalItemCount { get; set; }

        public int CurrencyTypeId { get; set; }

        [Display(Name = "Total Amt")]
        public decimal TotalAmount { get; set; }

        public string UserId { get; set; }

        public DateTime OrderedOn { get; set; }

        [Display(Name = "Ordered On")]
        public string OrderedOnIst => OrderedOn.ToDateTimeIstString();

        [Display(Name = "Refunded Amt")]
        public decimal RefundedAmount { get; set; }

        public CurrencyTypeVm CurrencyType { get; set; }
        public List<OrderDetailVm> OrderDetailsForView { get; set; }
        public PaymentVm Payment { get; set; }
        public PaymentModeVm PaymentMode { get; set; }
        public ClientUserVm OrderedBy { get; set; }
    }
}
