using SmartPlantApi.Dtos;
using SmartPlantApi.Interfaces;
using SmartPlantApi.Models;

namespace SmartPlantApi.Services
{
    public class WateringService
    {
        private readonly IWateringRepository _wateringRepository;
        private readonly IWateringCommandRepository _commandRepository;
        private readonly IPlantRepository _plantRepository;
        private readonly IPlantSettingsRepository _settingsRepository;
        private readonly IDeviceStatusRepository _deviceStatusRepository;

        public WateringService(
            IWateringRepository wateringRepository,
            IWateringCommandRepository commandRepository,
            IPlantRepository plantRepository,
            IPlantSettingsRepository settingsRepository,
            IDeviceStatusRepository deviceStatusRepository)
        {
            _wateringRepository = wateringRepository;
            _commandRepository = commandRepository;
            _plantRepository = plantRepository;
            _settingsRepository = settingsRepository;
            _deviceStatusRepository = deviceStatusRepository;
        }

        public async Task<WateringEventResponse> RegisterWateringAsync(
            WateringEventRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);

            var wateringEvent = new WateringEvent
            {
                PlantId = request.PlantId,
                WateredAt = request.WateredAt,
                DurationSeconds = request.DurationSeconds,
                WateringType = request.WateringType
            };

            wateringEvent.Validate();

            var activePlant = await _plantRepository.GetActivePlantAsync();

            if (activePlant == null)
                throw new InvalidOperationException(
                    "Ingen aktiv plante er valgt.");

            if (activePlant.Id != request.PlantId)
                throw new ArgumentException(
                    "Vandingen tilhører ikke den aktive plante.");

            var saved = await _wateringRepository.AddAsync(wateringEvent);

            return new WateringEventResponse
            {
                Id = saved.Id,
                PlantId = saved.PlantId,
                WateredAt = saved.WateredAt,
                DurationSeconds = saved.DurationSeconds,
                WateringType = saved.WateringType
            };
        }

        public async Task<List<WateringEventResponse>>
                GetWateringHistoryAsync(int plantId)
        {
            if (plantId <= 0)
                throw new ArgumentException("Ugyldigt plante-ID.");

            var events = await _wateringRepository
                .GetHistoryAsync(plantId);

            return events.Select(w => new WateringEventResponse
            {
                Id = w.Id,
                PlantId = w.PlantId,
                WateredAt = w.WateredAt,
                DurationSeconds = w.DurationSeconds,
                WateringType = w.WateringType
            }).ToList();
        }

        public Task<WateringEventResponse?> GetLatestWateringAsync(
            int plantId)
        {
            throw new NotImplementedException();
        }


        // US16 – Opret manuel vandingskommando
        public async Task<WateringCommandResponse>
            RequestManualWateringAsync()
        {
            var plant = await _plantRepository.GetActivePlantAsync();

            if (plant == null)
                throw new InvalidOperationException(
                    "Vælg først en aktiv plante.");

            var deviceStatus =
                await _deviceStatusRepository.GetLatestAsync();

            if (deviceStatus?.IsWaterTankEmpty == true)
                throw new InvalidOperationException(
                    "Vandbeholderen er tom.");

            if (deviceStatus?.IsPumpRunning == true)
                throw new InvalidOperationException(
                    "Pumpen er allerede i gang.");

            var pending = await _commandRepository.GetPendingAsync();

            if (pending.Any(c => c.PlantId == plant.Id))
                throw new InvalidOperationException(
                    "Der er allerede en afventende vanding.");

            var settings =
                await _settingsRepository.GetByPlantIdAsync(plant.Id);

            int duration = settings?.WateringDurationSeconds ?? 2;

            if (duration < 1 || duration > 10)
                throw new InvalidOperationException(
                    "Ugyldig vandingsvarighed.");

            var command = new WateringCommand
            {
                PlantId = plant.Id,
                RequestedAt = DateTimeOffset.UtcNow,
                DurationSeconds = duration,
                Status = CommandStatus.Pending
            };

            var saved = await _commandRepository.AddAsync(command);

            return ToCommandResponse(saved);
        }

        // US16 – Raspberry Pi reserverer næste kommando
        public async Task<WateringCommandResponse?>
            ClaimNextCommandAsync()
        {
            var command = await _commandRepository.ClaimNextAsync();

            return command == null
                ? null
                : ToCommandResponse(command);
        }

        // US16 – Raspberry Pi rapporterer udført/fejlet vanding
        public async Task<WateringCommandResponse>
            CompleteCommandAsync(
                int commandId,
                CompleteWateringCommandRequest request)
        {
            if (request == null ||
                request.CompletedAt == default ||
                request.DurationSeconds < 0 ||
                request.DurationSeconds > 10 ||
                (request.Success && request.DurationSeconds == 0))
            {
                throw new ArgumentException(
                    "Ugyldig afslutning af vanding.");
            }

            var command = await _commandRepository
                .GetByIdAsync(commandId);

            if (command == null)
                throw new KeyNotFoundException(
                    "Vandingskommandoen findes ikke.");

            // Gentagne afslutninger må ikke registrere
            // en ny vanding.
            if (command.Status == CommandStatus.Completed ||
                command.Status == CommandStatus.Failed)
            {
                return ToCommandResponse(command);
            }

            if (command.Status != CommandStatus.Processing)
                throw new InvalidOperationException(
                    "Kommandoen er ikke reserveret.");

            if (request.Success)
            {
                var existingEvent =
                    await _wateringRepository.GetByCommandIdAsync(
                        commandId);

                if (existingEvent == null)
                {
                    await _wateringRepository.AddAsync(
                        new WateringEvent
                        {
                            PlantId = command.PlantId,
                            CommandId = command.Id,
                            WateredAt = request.CompletedAt,
                            DurationSeconds = request.DurationSeconds,
                            WateringType = WateringType.Manual
                        });
                }

                command.Status = CommandStatus.Completed;
            }
            else
            {
                command.Status = CommandStatus.Failed;
            }

            command.CompletedAt = request.CompletedAt;

            await _commandRepository.UpdateAsync(command);

            return ToCommandResponse(command);
        }

        // US16 – Oversigt over afventende kommandoer
        public async Task<List<WateringCommandResponse>>
            GetPendingCommandsAsync()
        {
            var commands = await _commandRepository.GetPendingAsync();

            return commands.Select(ToCommandResponse).ToList();
        }

        // US16 – Hent status for én kommando
        public async Task<WateringCommandResponse?>
            GetCommandAsync(int commandId)
        {
            var command = await _commandRepository
                .GetByIdAsync(commandId);

            return command == null
                ? null
                : ToCommandResponse(command);
        }

        private static WateringCommandResponse ToCommandResponse(
            WateringCommand command)
        {
            return new WateringCommandResponse
            {
                Id = command.Id,
                PlantId = command.PlantId,
                DurationSeconds = command.DurationSeconds,
                RequestedAt = command.RequestedAt,
                CompletedAt = command.CompletedAt,
                Status = command.Status
            };
        }

    }
}