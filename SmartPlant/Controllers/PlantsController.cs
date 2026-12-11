
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SmartPlantApi.Dtos;
using SmartPlantApi.Services;

namespace SmartPlantApi.Controllers
{
    [Route("api/plants")]
    [ApiController]
    public class PlantsController : ControllerBase
    {
        private readonly PlantService _plantService;
        private readonly PlantApiService _plantApiService;

        public PlantsController(
            PlantService plantService,
            PlantApiService plantApiService)
        {
            _plantService = plantService;
            _plantApiService = plantApiService;
        }

        // US09 - Søg efter planter
        [HttpGet("search")]
        public async Task<ActionResult<List<PlantSearchResponse>>>
            SearchAsync([FromQuery] string query)
        {
            if (string.IsNullOrWhiteSpace(query) ||
                query.Length > 100)
            {
                return BadRequest(new
                {
                    message = "Indtast et gyldigt plantenavn."
                });
            }

            try
            {
                var plants =
                    await _plantApiService.SearchPlantsAsync(query);

                return Ok(plants);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (InvalidOperationException)
            {
                return StatusCode(503, new
                {
                    message = "Plante-API'et er ikke konfigureret."
                });
            }
            catch (HttpRequestException)
            {
                return StatusCode(503, new
                {
                    message = "Det eksterne plante-API er utilgængeligt."
                });
            }
            catch (TaskCanceledException)
            {
                return StatusCode(503, new
                {
                    message = "Plante-API'et svarede ikke i tide."
                });
            }
            catch (JsonException)
            {
                return StatusCode(503, new
                {
                    message = "Plante-API'et returnerede ugyldige data."
                });
            }
        }


        // US10 – Hent alle gemte planter
        [HttpGet]
        public async Task<ActionResult<List<PlantResponse>>> GetAllAsync()
        {
            var plants = await _plantService.GetAllPlantsAsync();

            return Ok(plants);
        }

        // US10 – Hent én plante
        [HttpGet("{id:int}")]
        public async Task<ActionResult<PlantResponse>> GetByIdAsync(int id)
        {
            var plant = await _plantService.GetPlantByIdAsync(id);

            if (plant == null)
                return NotFound(new { message = "Planten blev ikke fundet." });

            return Ok(plant);
        }

        // US10 – Opret plante
        [HttpPost]
        public async Task<ActionResult<PlantResponse>> CreateAsync(
            [FromBody] CreatePlantRequest request)
        {
            try
            {
                var plant = await _plantService.AddPlantAsync(request);

                return Created($"/api/plants/{plant.Id}", plant);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (InvalidOperationException)
            {
                return StatusCode(503, new
                {
                    message = "Plante-API'et er ikke konfigureret."
                });
            }
            catch (HttpRequestException)
            {
                return StatusCode(503, new
                {
                    message = "Plante-API'et er utilgængeligt."
                });
            }
            catch (TaskCanceledException)
            {
                return StatusCode(503, new
                {
                    message = "Plante-API'et svarede ikke i tide."
                });
            }
            catch (System.Text.Json.JsonException)
            {
                return StatusCode(502, new
                {
                    message = "Plante-API'et mangler nødvendige oplysninger."
                });
            }
            catch (Microsoft.EntityFrameworkCore.DbUpdateException)
            {
                return StatusCode(503, new
                {
                    message = "Planten kunne ikke gemmes i databasen."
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



        [HttpGet("active")]
        public async Task<ActionResult<PlantResponse>> GetActiveAsync()
        {
            var plant = await _plantService.GetActivePlantAsync();

            if (plant == null)
                return NotFound(new { message = "Ingen aktiv plante." });

            return Ok(plant);
        }

        [HttpPut("{id:int}/activate")]
        public async Task<IActionResult> SetActiveAsync(int id)
        {
            try
            {
                await _plantService.SetActivePlantAsync(id);
                return NoContent();
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (Microsoft.EntityFrameworkCore.DbUpdateException)
            {
                return StatusCode(503, new
                {
                    message = "Kunne ikke opdatere den aktive plante."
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
