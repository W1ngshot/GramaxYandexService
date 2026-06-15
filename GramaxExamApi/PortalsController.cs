using System.Text.RegularExpressions;
using GramaxExamApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace GramaxExamApi;

[ApiController]
[Route("[controller]")]
public class PortalsController(ICloudProvider cloudProvider) : ControllerBase
{
    private bool IsValidCipher(string cipher) =>
        !string.IsNullOrEmpty(cipher) && Regex.IsMatch(cipher, "^[a-z]{8}$");

    [HttpPost("{cipher}")]
    public async Task<IActionResult> CreatePortal(string cipher)
    {
        if (!IsValidCipher(cipher))
            return BadRequest("Invalid cipher format.");

        var ip = await cloudProvider.CreatePortalAsync(cipher);
        return Ok(new { IpAddress = ip });
    }

    [HttpGet("{cipher}")]
    public async Task<IActionResult> GetPortalIp(string cipher)
    {
        if (!IsValidCipher(cipher))
            return BadRequest("Invalid cipher format.");

        var ip = await cloudProvider.GetPortalIpAsync(cipher);
        if (ip == null)
            return NotFound("Portal not found for this cipher.");

        return Ok(new { IpAddress = ip });
    }

    [HttpDelete("{cipher}")]
    public async Task<IActionResult> DeletePortal(string cipher)
    {
        if (!IsValidCipher(cipher))
            return BadRequest("Invalid cipher format.");

        await cloudProvider.DeletePortalAsync(cipher);
        return Ok("Portal deleted successfully.");
    }
}