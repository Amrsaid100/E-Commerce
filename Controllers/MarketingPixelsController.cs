using E_Commerce.Dtos.MarketingPixels;
using E_Commerce.Services.MarketingPixels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace E_Commerce.Controllers
{
    [ApiController]
    [Route("api/marketing-pixels")]
    public class MarketingPixelsController : ControllerBase
    {
        private readonly IMarketingPixelService _service;

        public MarketingPixelsController(IMarketingPixelService service)
        {
            _service = service;
        }

        [HttpGet("active")]
        [AllowAnonymous]
        public async Task<IActionResult> GetActivePixels()
        {
            var pixels = await _service.GetActiveAsync();
            return Ok(pixels);
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Owner")]
        public async Task<IActionResult> GetAllPixels()
        {
            var pixels = await _service.GetAllAsync();
            return Ok(pixels);
        }

        [HttpGet("{id:int}")]
        [Authorize(Roles = "Admin,Owner")]
        public async Task<IActionResult> GetPixelById(int id)
        {
            var pixel = await _service.GetByIdAsync(id);
            return pixel == null ? NotFound() : Ok(pixel);
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Owner")]
        public async Task<IActionResult> CreatePixel([FromBody] CreateMarketingPixelDto dto)
        {
            try
            {
                var pixel = await _service.CreateAsync(dto);
                return CreatedAtAction(nameof(GetPixelById), new { id = pixel.Id }, pixel);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = "Admin,Owner")]
        public async Task<IActionResult> UpdatePixel(int id, [FromBody] UpdateMarketingPixelDto dto)
        {
            try
            {
                var pixel = await _service.UpdateAsync(id, dto);
                return pixel == null ? NotFound() : Ok(pixel);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPatch("{id:int}/toggle")]
        [Authorize(Roles = "Admin,Owner")]
        public async Task<IActionResult> TogglePixelStatus(int id)
        {
            var toggled = await _service.ToggleStatusAsync(id);
            return toggled ? Ok(new { message = "Pixel status updated successfully" }) : NotFound();
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Admin,Owner")]
        public async Task<IActionResult> DeletePixel(int id)
        {
            var deleted = await _service.DeleteAsync(id);
            return deleted ? Ok(new { message = "Pixel deleted successfully" }) : NotFound();
        }
    }
}