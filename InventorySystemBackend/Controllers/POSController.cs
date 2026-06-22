using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.POSDTOs;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.Models.Entities;
using InventorySystemBackend.Services;
<<<<<<< HEAD
using Microsoft.AspNetCore.Authorization;
=======
using InventorySystemBackend.Services.DisplayAndFilteringServices;
>>>>>>> 270b77617a1134fc06011c5a2339eb2feece5b54
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static System.Net.WebRequestMethods;

namespace InventorySystemBackend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class POSController : ControllerBase
    {
        private readonly POSService posService;
        private readonly DatabaseContext dbContext;
        private readonly POSProductListDisplayService POSProductListDisplayService;

        public POSController(POSService posService, DatabaseContext dbContext, POSProductListDisplayService POSProductListDisplayService)
        {
            this.posService = posService;
            this.dbContext = dbContext;
            this.POSProductListDisplayService = POSProductListDisplayService;
        }

        [HttpPost("checkout")]
        public async Task<IActionResult> Checkout(POSDTO posdto)
        {
            var claims = new ClaimsGetter(User);

            var result = await posService.CheckoutAsync(posdto, claims);

            if (!result.Success)
                return BadRequest(result.Message);

            return Ok(result.Data);
        }

        [HttpGet("displayProductsPOS")]
        public async Task<IActionResult> DisplayProductsPOS([FromQuery] ProductFilterDTO filter)
        {
            var claims = new ClaimsGetter(User);
            var result = await POSProductListDisplayService.DisplayProductsPOS(filter, claims);
            return Ok(result.Data);
        }
    }
}