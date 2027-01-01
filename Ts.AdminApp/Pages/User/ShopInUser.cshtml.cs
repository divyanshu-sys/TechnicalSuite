using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Ts.Client.ViewModels.DataTableVms;
using Ts.ShopIn.Client.HttpClientServices.ClientInterfaces;
namespace Ts.AdminApp.Pages.User
{
    [Authorize(Roles = RoleConstant.Administrator)]
    [Authorize(Policy = UserPolicy.CanView)]
    [IgnoreAntiforgeryToken]
    public class ShopInModel : PageModel
    {
        private readonly IClientUserClient clientUserClient;

        public ShopInModel(IClientUserClient clientUserClient)
        {
            this.clientUserClient = clientUserClient;
        }

        [BindProperty]
        public ClientUserDataTableRequestVm Model { get; set; }

        public async Task<IActionResult> OnPost()
        {
            if (!ModelState.IsValid) return BadRequest(ModelState.ToErrorMessageHtmlString());
            var response = await clientUserClient.GetAllAsync(Model);
            if (response.ErrorMessage.Count != 0)
                return BadRequest(response.ErrorMessage.ToHtmlBreakString());
            return new JsonResult(response.Data);
        }
    }
}
