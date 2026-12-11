using Microsoft.AspNetCore.Mvc;
using SmartPlantApi.Dtos;
using SmartPlantApi.Services;

namespace SmartPlantApi.Controllers
{
    [Route("api/status")]
    [ApiController]
    public class SystemStatusController : ControllerBase
    {
        private readonly SystemStatusService _service;

        public SystemStatusController(
            SystemStatusService service)
        {
            _service = service;
        }

        // US20 – Hent systemets advarsler
        [HttpGet]
        public async Task<ActionResult<SystemStatusResponse>>
            GetStatusAsync()
        {
            try
            {
                var status =
                    await _service.GetSystemStatusAsync();

                return Ok(status);
            }
            catch (Microsoft.EntityFrameworkCore.DbUpdateException)
            {
                return StatusCode(503, new
                {
                    message =
                        "Systemstatus kunne ikke hentes."
                });
            }
            catch (Microsoft.Data.SqlClient.SqlException)
            {
                return StatusCode(503, new
                {
                    message =
                        "Databasen er utilgængelig."
                });
            }
        }
    }
}
