using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Ts.ShopIn.Client.HttpClientServices.ClientInterfaces;
using Ts.ShopIn.Client.ViewModels.OrderVms;

namespace Ts.AdminApp.Pages.Order.OrderDotIn
{
    [Authorize(Roles = $"{RoleConstant.Administrator}, {RoleConstant.EmployeeShopIn}")]
    [Authorize(Policy = OrderPolicy.CanView)]
    public class ViewModel : PageModel
    {
        private readonly IOrderClient orderClient;

        public ViewModel(IOrderClient orderClient)
        {
            this.orderClient = orderClient;
        }

        public OrderVm Model { get; set; }

        [FromRoute]
        public int Id { get; set; }

        public async Task<IActionResult> OnGet()
        {
            var response = await orderClient.GetForAdminViewAsync(Id);

            if (response.ErrorMessage.Count != 0)
            {
                TempData["fail"] = response.ErrorMessage.ToHtmlBreakString();
                return RedirectToPage("index");
            }

            Model = response.Data;
            return Page();
        }
    }
}
