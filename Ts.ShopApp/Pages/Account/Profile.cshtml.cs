using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Ts.ShopIn.Client.HttpClientServices.ClientInterfaces;
using Ts.ShopIn.Client.ViewModels.ClientUserVms;
namespace Ts.ShopApp.Pages.Account
{
    public class ProfileModel : PageModel
    {
        private readonly IClientUserForViewClient clientUserClient;

        public ProfileModel(IClientUserForViewClient clientUserClient)
        {
            this.clientUserClient = clientUserClient;
        }

        public ClientUserVm Model { get; set; }

        public async Task<IActionResult> OnGet()
        {
            var response = await clientUserClient.GetUserProfileAsync();

            if (response.ErrorMessage.Count != 0)
            {
                TempData["fail"] = response.ErrorMessage.ToHtmlBreakString();
                return RedirectToPage("/index");
            }

            Model = response.Data;
            return Page();
        }
    }
}
