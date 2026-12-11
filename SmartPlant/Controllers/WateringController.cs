using Microsoft.AspNetCore.Mvc;
using SmartPlantApi.Dtos;
using SmartPlantApi.Services;

namespace SmartPlantApi.Controllers
{
    [Route("api/watering")]
    [ApiController]
    public class WateringController : ControllerBase
    {
        private readonly WateringService _service;

        public WateringController(
            WateringService service)
        {
            _service = service;
        }

        [HttpPost("events")]
        public async Task<ActionResult<WateringEventResponse>>
     RegisterWateringAsync([FromBody] WateringEventRequest request)
        {
            try
            {
                var result = await _service.RegisterWateringAsync(request);

                return StatusCode(201, result);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { message = ex.Message });
            }
            catch (Microsoft.EntityFrameworkCore.DbUpdateException)
            {
                return StatusCode(503, new
                {
                    message = "Vandingen kunne ikke gemmes i databasen."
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
public async Task<ActionResult<List<WateringEventResponse>>>
    GetHistoryAsync([FromQuery] int plantId)
{
    if (plantId <= 0)
    {
        return BadRequest(new
        {
            message = "Ugyldigt plante-ID."
        });
    }

    try
    {
        var history = await _service
            .GetWateringHistoryAsync(plantId);

        return Ok(history);
    }
    catch (Microsoft.EntityFrameworkCore.DbUpdateException)
    {
        return StatusCode(503, new
        {
            message = "Kunne ikke hente vandingshistorikken."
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

        [HttpPost("manual")]
        public async Task<ActionResult<WateringCommandResponse>>
            RequestManualWateringAsync()
        {
            try
            {
                var command =
                    await _service.RequestManualWateringAsync();

                return StatusCode(202, command);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { message = ex.Message });
            }
            catch (Microsoft.EntityFrameworkCore.DbUpdateException)
            {
                return StatusCode(503, new
                {
                    message = "Kommandoen kunne ikke gemmes."
                });
            }
        }

        [HttpGet("commands/pending")]
        public async Task<ActionResult<List<WateringCommandResponse>>>
            GetPendingCommandsAsync()
        {
            var commands = await _service.GetPendingCommandsAsync();
            return Ok(commands);
        }

        [HttpPost("commands/claim")]
        public async Task<ActionResult<WateringCommandResponse>>
            ClaimNextCommandAsync()
        {
            try
            {
                var command = await _service.ClaimNextCommandAsync();

                if (command == null)
                    return NoContent();

                return Ok(command);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { message = ex.Message });
            }
        }

        [HttpPut("commands/{id:int}/complete")]
        public async Task<ActionResult<WateringCommandResponse>>
            CompleteCommandAsync(
                int id,
                [FromBody] CompleteWateringCommandRequest request)
        {
            try
            {
                var result =
                    await _service.CompleteCommandAsync(id, request);

                return Ok(result);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { message = ex.Message });
            }
            catch (Microsoft.EntityFrameworkCore.DbUpdateException)
            {
                return StatusCode(503, new
                {
                    message = "Vandingen kunne ikke registreres."
                });
            }
        }

        [HttpGet("commands/{id:int}")]
        public async Task<ActionResult<WateringCommandResponse>>
            GetCommandAsync(int id)
        {
            var command = await _service.GetCommandAsync(id);

            if (command == null)
                return NotFound(new
                {
                    message = "Kommandoen findes ikke."
                });

            return Ok(command);
        }


    }
}