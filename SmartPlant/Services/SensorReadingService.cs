
using SmartPlantApi.Dtos;
using SmartPlantApi.Interfaces;
using SmartPlantApi.Models;

namespace SmartPlantApi.Services
{
    public class SensorReadingService
    {
        private readonly ISensorReadingRepository _repository;

        public SensorReadingService(
            ISensorReadingRepository repository)
        {
            _repository = repository;
        }

        public async Task SaveReadingsAsync(
            SensorDataRequest request)
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request));

            if (request.RecordedAt == default)
                throw new ArgumentException(
                    "Målingens tidspunkt er ugyldigt.");

            if (request.SoilMoisturePercent == null &&
                request.LightLevelLux == null)
                throw new ArgumentException(
                    "Der skal være mindst én sensormåling.");

            var readings = new List<SensorReading>();

            if (request.SoilMoisturePercent.HasValue)
            {
                double moisture =
                    request.SoilMoisturePercent.Value;

                if (!double.IsFinite(moisture) ||
                    moisture < 0 || moisture > 100)
                    throw new ArgumentException(
                        "Jordfugtighed skal være mellem 0 og 100.");

                readings.Add(new SensorReading
                {
                    SensorType = SensorType.SoilMoisture,
                    Value = moisture,
                    RecordedAt = request.RecordedAt
                });
            }

            if (request.LightLevelLux.HasValue)
            {
                double light = request.LightLevelLux.Value;

                if (!double.IsFinite(light) || light < 0)
                    throw new ArgumentException(
                        "Lysniveau skal være et gyldigt tal.");

                readings.Add(new SensorReading
                {
                    SensorType = SensorType.Light,
                    Value = light,
                    RecordedAt = request.RecordedAt
                });
            }

            await _repository.AddRangeAsync(readings);
        }


        public async Task<LatestSensorReadingsResponse> GetLatestReadingsAsync()
        {
            var soil = await _repository.GetLatestAsync(
                SensorType.SoilMoisture);

            var light = await _repository.GetLatestAsync(
                SensorType.Light);

            return new LatestSensorReadingsResponse
            {
                SoilMoisturePercent = soil?.Value,
                SoilMoistureRecordedAt = soil?.RecordedAt,
                LightLevelLux = light?.Value,
                LightLevelRecordedAt = light?.RecordedAt
            };
        }



        public async Task<List<SensorHistoryResponse>> GetHistoryAsync(
            SensorType sensorType,
            DateTimeOffset from,
            DateTimeOffset to)
        {
            if (from > to)
            {
                throw new ArgumentException(
                    "Startdato må ikke være efter slutdato.");
            }

            var readings = await _repository.GetHistoryAsync(
                sensorType, from, to);

            return readings.Select(r => new SensorHistoryResponse
            {
                SensorType = r.SensorType,
                Value = r.Value,
                RecordedAt = r.RecordedAt
            }).ToList();
        }

    }
}
