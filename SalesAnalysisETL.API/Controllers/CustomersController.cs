using Microsoft.AspNetCore.Mvc;
using SalesAnalysisETL.API.Data.Interface;

namespace SalesAnalysisETL.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class CustomersController : ControllerBase
{
    private readonly ICustomerRepository _customerRepository;
    private readonly ILogger<CustomersController> _logger;

    public CustomersController(ICustomerRepository customerRepository, ILogger<CustomersController> logger)
    {
        _customerRepository = customerRepository;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var customers = await _customerRepository.GetCustomersAsync(cancellationToken);
        _logger.LogInformation("API devolvió {Count} clientes.", customers.Count);
        return Ok(customers);
    }
}
