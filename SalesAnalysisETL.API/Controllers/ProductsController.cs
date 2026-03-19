using Microsoft.AspNetCore.Mvc;
using SalesAnalysisETL.API.Data.Interface;

namespace SalesAnalysisETL.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class ProductsController : ControllerBase
{
    private readonly IProductRepository _productRepository;
    private readonly ILogger<ProductsController> _logger;

    public ProductsController(IProductRepository productRepository, ILogger<ProductsController> logger)
    {
        _productRepository = productRepository;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var products = await _productRepository.GetProductsAsync(cancellationToken);
        _logger.LogInformation("API devolvió {Count} productos.", products.Count);
        return Ok(products);
    }
}
