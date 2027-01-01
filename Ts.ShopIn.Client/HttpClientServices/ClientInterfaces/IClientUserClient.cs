using Ts.Client.ViewModels.DataTableVms;
using Ts.Dto;
using Ts.ShopIn.Client.ViewModels.ClientUserVms;

namespace Ts.ShopIn.Client.HttpClientServices.ClientInterfaces
{
    public interface IClientUserClient
    {
        Task<ResponseMessageDto<DataTableResponseVm<ClientUserVm>>> GetAllAsync(ClientUserDataTableRequestVm model);
    }
}
