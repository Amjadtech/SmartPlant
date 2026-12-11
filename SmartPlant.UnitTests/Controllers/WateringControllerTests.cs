using Xunit;

namespace SmartPlant.UnitTests.Controllers
{
    public class WateringControllerTests
    {
        [Fact(Skip = "Not implemented yet")]
        public void RegisterWateringAsync_ShouldReturn201()
        {
            throw new NotImplementedException();
        }

        [Fact(Skip = "Not implemented yet")]
        public void GetHistoryAsync_ShouldReturn200()
        {
            throw new NotImplementedException();
        }

        [Fact(Skip = "Not implemented yet")]
        public void RequestManualWateringAsync_ShouldReturn202()
        {
            throw new NotImplementedException();
        }

        [Fact(Skip = "Not implemented yet")]
        public void RequestManualWateringAsync_ShouldReturn409_WhenTankIsEmpty()
        {
            throw new NotImplementedException();
        }

        [Fact(Skip = "Not implemented yet")]
        public void ClaimNextCommandAsync_ShouldReturn204_WhenNoPendingCommands()
        {
            throw new NotImplementedException();
        }

        [Fact(Skip = "Not implemented yet")]
        public void CompleteCommandAsync_ShouldReturn200()
        {
            throw new NotImplementedException();
        }

        [Fact(Skip = "Not implemented yet")]
        public void GetCommandAsync_ShouldReturn404_WhenCommandNotFound()
        {
            throw new NotImplementedException();
        }
    }
}