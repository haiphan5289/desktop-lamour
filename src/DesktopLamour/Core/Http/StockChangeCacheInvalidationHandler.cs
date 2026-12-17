// Copyright © 2026 DesktopLamour. All rights reserved.
using System.Net.Http;
using DesktopLamour.Features.HomePage.ProductList.Data.Cache;

namespace DesktopLamour.Core.Http;

// Danh sách sản phẩm (kèm SL tồn hiện ở popup chọn hàng) được cache trong app. Chứng từ bán hàng,
// hàng bán trả lại và phiếu nhập kho làm BE đổi tồn kho, nên sau mỗi lần ghi thành công phải bỏ cache
// để lần nạp sản phẩm kế tiếp lấy SL tồn mới.
public sealed class StockChangeCacheInvalidationHandler : DelegatingHandler
{
    private static readonly string[] StockChangingPaths =
    {
        "/api/v1/sales-orders",
        "/api/v1/sales-returns",
        "/api/v1/warehouse-receipts",
    };

    private readonly IProductCacheStore _productCache;

    public StockChangeCacheInvalidationHandler(IProductCacheStore productCache)
        => _productCache = productCache;

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var mayChangeStock = request.Method != HttpMethod.Get
            && request.RequestUri is { } uri
            && StockChangingPaths.Any(p => uri.AbsolutePath.StartsWith(p, StringComparison.OrdinalIgnoreCase));

        try
        {
            return await base.SendAsync(request, cancellationToken);
        }
        finally
        {
            // Kể cả khi lỗi/timeout: BE có thể đã ghi xong, nạp lại thừa một lần không sao.
            if (mayChangeStock) _productCache.Clear();
        }
    }
}
