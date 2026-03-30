using HR.Blockchain.Domain.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace HR.Blockchain.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BlockchainController : ControllerBase
{
    private readonly IBlockchainEngine _blockchainEngine;

    public BlockchainController(IBlockchainEngine blockchainEngine)
    {
        _blockchainEngine = blockchainEngine;
    }

    [HttpGet("verify/{uniqueId}")]
    public async Task<IActionResult> Verify(string uniqueId)
    {
        var hash = await _blockchainEngine.QueryHashAsync(uniqueId);
        if (string.IsNullOrEmpty(hash))
            return NotFound("Blockchain kaydı bulunamadı.");

        return Ok(new { UniqueId = uniqueId, Hash = hash, Verified = true });
    }
}
