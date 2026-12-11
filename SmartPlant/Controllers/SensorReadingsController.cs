
using Microsoft.AspNetCore.Mvc;
using SmartPlantApi.Dtos;
using SmartPlantApi.Models;
using SmartPlantApi.Services;

namespace SmartPlantApi.Controllers
{
    [Route("api/sensorreadings")]
    [ApiController]
    public class SensorReadingsController : ControllerBase
    {
        private readonly SensorReadingService _service;

        public SensorReadingsController(
            SensorReadingService service)
        {
            _service = service;
        }

        [HttpPost]
        public async Task<IActionResult> CreateAsync(
            [FromBody] SensorDataRequest request)
        {
            try
            {
                await _service.SaveReadingsAsync(request);

                return StatusCode(201);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    message = ex.Message
                });

            }

            catch (Microsoft.EntityFrameworkCore.DbUpdateException)
            {
                return StatusCode(503, new
                {
                    message = "Databasen er utilgængelig."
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


        [HttpGet("latest")]
        public async Task<ActionResult<LatestSensorReadingsResponse>>
            GetLatestAsync()
        {
            try
            {
                var result = await _service.GetLatestReadingsAsync();
                return Ok(result);
            }
            catch (Microsoft.EntityFrameworkCore.DbUpdateException)
            {
                return StatusCode(503, new
                {
                    message = "Databasen er utilgængelig."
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



        [HttpGet("history")]
        public async Task<ActionResult<List<SensorHistoryResponse>>>
            GetHistoryAsync(
                [FromQuery] SensorType sensorType,
                [FromQuery] DateTimeOffset from,
                [FromQuery] DateTimeOffset to)
        {
            try
            {
                var result = await _service.GetHistoryAsync(
                    sensorType, from, to);

                return Ok(result);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    message = ex.Message
                });
            }
            catch (Microsoft.EntityFrameworkCore.DbUpdateException)
            {
                return StatusCode(503, new
                {
                    message = "Databasen er utilgængelig."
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

    }
}
