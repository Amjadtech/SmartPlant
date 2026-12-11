using Microsoft.AspNetCore.Mvc;
using SmartPlantApi.Dtos;
using SmartPlantApi.Services;

namespace SmartPlantApi.Controllers
{
    [Route("api/plantsettings")]
    [ApiController]
    public class PlantSettingsController : ControllerBase
    {
        private readonly PlantSettingsService _service;

        public PlantSettingsController(
            PlantSettingsService service)
        {
            _service = service;
        }

        [HttpGet("active")]
        public async Task<ActionResult<PlantSettingsResponse>>
          GetActiveSettingsAsync()
        {
            try
            {
                var settings = await _service.GetActiveSettingsAsync();

                if (settings == null)
                    return NotFound(new
                    {
                        message = "Ingen aktiv plante er valgt."
                    });

                return Ok(settings);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Microsoft.EntityFrameworkCore.DbUpdateException)
            {
                return StatusCode(503, new
                {
                    message = "Planteindstillinger kunne ikke gemmes."
                });
            }
            catch (Microsoft.Data.SqlClient.SqlException)
            {
                return StatusCode(503, new
                {
                    message = "Databasen er utilgængelig."
                });
            }
        }



        [HttpPut("moisture")]
        public async Task<ActionResult<PlantSettingsResponse>>
            UpdateMoistureThresholdAsync(
                [FromBody] UpdateMoistureThresholdRequest? request)
        {
            // US17 – Hent værdien
            double? threshold = request?.MinSoilMoisturePercent;

            // Kontroller, at værdien er mellem 0 og 100
            if (!threshold.HasValue ||
                !double.IsFinite(threshold.Value) ||
                threshold.Value < 0 ||
                threshold.Value > 100)
            {
                return BadRequest(new
                {
                    message = "Grænseværdien skal være mellem 0 og 100 %."
                });
            }

            try
            {
                // US17 – Gem den nye grænseværdi
                var settings = await _service
                    .UpdateMoistureThresholdAsync(threshold.Value);

                return Ok(settings);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new
                {
                    message = ex.Message
                });
            }
        }


    }
}