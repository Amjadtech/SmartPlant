using Xunit;

namespace SmartPlant.UnitTests.Services
{
    public class WateringServiceTests
    {
        [Fact(Skip = "Not implemented yet")]
        public void RegisterWateringAsync_ShouldSaveWateringEvent()
        {
            throw new NotImplementedException();
        }

        [Fact(Skip = "Not implemented yet")]
        public void GetWateringHistoryAsync_ShouldReturnPlantHistory()
        {
            throw new NotImplementedException();
        }

        [Fact(Skip = "Not implemented yet")]
        public void GetLatestWateringAsync_ShouldReturnLatestEvent()
        {
            throw new NotImplementedException();
        }

        [Fact(Skip = "Not implemented yet")]
        public void RequestManualWateringAsync_ShouldCreatePendingCommand()
        {
            throw new NotImplementedException();
        }

        [Fact(Skip = "Not implemented yet")]
        public void RequestManualWateringAsync_ShouldRejectEmptyWaterTank()
        {
            throw new NotImplementedException();
        }

        [Fact(Skip = "Not implemented yet")]
        public void ClaimNextCommandAsync_ShouldReturnPendingCommand()
        {
            throw new NotImplementedException();
        }

        [Fact(Skip = "Not implemented yet")]
        public void CompleteCommandAsync_ShouldRegisterSuccessfulWatering()
        {
            throw new NotImplementedException();
        }

        [Fact(Skip = "Not implemented yet")]
        public void CompleteCommandAsync_ShouldPreventDuplicateWateringEvents()
        {
            throw new NotImplementedException();
        }

        [Fact(Skip = "Not implemented yet")]
        public void CompleteCommandAsync_ShouldMarkFailedCommand()
        {
            throw new NotImplementedException();
        }
    }
}