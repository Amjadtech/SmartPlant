using Microsoft.AspNetCore.Mvc;
using SmartPlantApi.Dtos;
using SmartPlantApi.Services;

namespace SmartPlantApi.Controllers
{
    [Route("api/devicestatus")]
    [ApiController]
    public class DeviceStatusController : ControllerBase
    {
        private readonly DeviceStatusService _deviceStatusService;
        private readonly LightControlService _lightControlService;

        public DeviceStatusController(
            DeviceStatusService deviceStatusService,
            LightControlService lightControlService)
        {
            _deviceStatusService = deviceStatusService;
            _lightControlService = lightControlService;
        }

        // US18 – Python sender enhedens status
        [HttpPost]
        public async Task<ActionResult<DeviceStatusResponse>>
            UpdateStatusAsync(
                [FromBody] DeviceStatusRequest request)
        {
            var result = await _deviceStatusService
                .UpdateStatusAsync(request);

            return Ok(result);
        }

        // US18 – Vue henter den seneste status
        [HttpGet("latest")]
        public async Task<ActionResult<DeviceStatusResponse>>
            GetLatestAsync()
        {
            var result = await _deviceStatusService
                .GetLatestStatusAsync();

            if (result == null)
            {
                return NotFound(new
                {
                    message = "Ingen enhedsstatus modtaget endnu."
                });
            }

            return Ok(result);
        }

        // US08 + US19 – Detaljeret lysstatus
        // Bevares til den efterfølgende integration.
        [HttpGet("light")]
        public async Task<ActionResult<LightStatusResponse>>
            GetLightStatusAsync()
        {
            var result = await _lightControlService
                .GetLightStatusAsync();

            if (result == null)
                return NotFound();

            return Ok(result);
        }
    }
}
