using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Ts.Client.HttpClientServices;
using Ts.Client.ViewModels.DataTableVms;
using Ts.Dto;
using Ts.Dto.DataTableDtos;
using Ts.Dto.DataTableDtos.ClientUserDataTableDtos;
using Ts.ShopIn.Client.HttpClientServices.ClientInterfaces;
using Ts.ShopIn.Client.ViewModels.ClientUserVms;

namespace Ts.ShopIn.Client.HttpClientServices.ClientServices
{
    public class ClientUserClient : IClientUserClient
    {
        private const string ApiVersion = "1";
        private const string ApiUrl = $"api/v{ApiVersion}";
        private readonly IHttpClientService httpClientService;
        private readonly IMapper mapper;
        private readonly string BaseUrl;

        public ClientUserClient(IHttpClientService httpClientService, IConfiguration configuration,
            IMapper mapper, IHttpContextAccessor httpContextAccessor)
        {
            this.httpClientService = httpClientService;
            this.mapper = mapper;
            BaseUrl = configuration["ApiBaseUri"];

        }
        public async Task<ResponseMessageDto<DataTableResponseVm<ClientUserVm>>> GetAllAsync(ClientUserDataTableRequestVm model)
        {
            var postModel = mapper.Map<ClientUserDataTableRequestDto>(model);

            if (model.Order != null && model.Order.Any())
            {
                foreach (var order in model.Order)
                {
                    var sort = new SortOrderDto<ClientUserOrderDto>
                    {
                        OrderBy = new()
                    };

                    if (order.Column == 1)
                        sort.OrderBy.FirstName = true;
                    else if (order.Column == 2)
                        sort.OrderBy.LastName = true;
                    else if (order.Column == 5)
                        sort.OrderBy.CreatedOn = true;
                    else if (order.Column == 6)
                        sort.OrderBy.UpdatedOn = true;

                    if (order.Dir == "asc")
                        sort.IsAsc = true;
                    postModel.OrderList.Add(sort);
                }
            }
            var responseData = await httpClientService.PostAsync<DataTableResponseVm<ClientUserVm>>($"{BaseUrl}/{ApiUrl}/applicationuser/shopin-datatable", postModel, true);
            if (responseData.Data != null)
                responseData.Data.Draw = model.Draw;
            return responseData;
        }
    }
}
