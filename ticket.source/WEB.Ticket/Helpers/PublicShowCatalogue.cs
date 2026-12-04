using APIClient.TicketAPIs.HomePage.IAPIClient;
using APIClient.TicketAPIs.HomePage.Models;
using Lib.Utils.Enum;
using Lib.Utils.Models;

namespace WEB.Ticket.Helpers
{
    internal static class PublicShowCatalogue
    {
        internal static async Task<PagingResponse<ClientResponse.CircusAPIs.HomePageShowActiveModel>?> ReadAllAsync(
            IHomePageClient client, ClientRequest.CircusAPIs.HomePageGetShowListActive request,
            CancellationToken cancellationToken)
        {
            async Task<PagingResponse<ClientResponse.CircusAPIs.HomePageShowActiveModel>?> ReadPageAsync(int page)
            {
                cancellationToken.ThrowIfCancellationRequested();
                request.PageIndex = page;
                var response = await client.GetShowListActive(request);
                var data = response?.Data;
                return response?.Status == true && response.ResponseCode == EResponseCode.SUCCESS.Id
                    && data?.Items != null && data.TotalRecords >= 0
                    && data.PageIndex == page && data.PageSize == request.PageSize ? data : null;
            }

            var firstPage = await ReadPageAsync(1);
            if (firstPage == null)
            {
                return null;
            }

            var items = firstPage.Items.ToList();
            for (var page = 2; page <= firstPage.TotalPages; page++)
            {
                var result = await ReadPageAsync(page)
                    ?? throw new InvalidOperationException("Chưa tải được đầy đủ danh sách chương trình.");
                items.AddRange(result.Items);
            }

            return new()
            {
                Items = items.Where(show => show != null && show.ShowID > 0
                    && !string.IsNullOrWhiteSpace(show.ShowName)).DistinctBy(show => show.ShowID).ToList(),
                TotalRecords = firstPage.TotalRecords,
                PageIndex = 1,
                PageSize = firstPage.PageSize
            };
        }
    }
}
