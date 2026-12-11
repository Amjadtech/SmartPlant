
using System;
using System.Linq;

using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;

using Xunit;

namespace SmartPlant.SeleniumTests.Dashboard
{
    public class PlantApiAlertTests
    {
        private const string FrontendUrl =
            "http://127.0.0.1:5501/index.html";

        // ==========================================
        // US22 - Plante-API-advarsel
        // ==========================================
        [Fact]
        public void PlantApiAlert_ShouldAppearAndDisappear()
        {
            using var driver = new ChromeDriver();

            driver.Navigate().GoToUrl(FrontendUrl);

            var wait = new WebDriverWait(
                driver,
                TimeSpan.FromSeconds(30)
            );

            var javascript = (IJavaScriptExecutor)driver;

            // Vent på at Vue og statusApi er indlæst
            wait.Until(browser =>
            {
                bool apiReady = (bool)javascript.ExecuteScript(
                    @"return typeof statusApi !== 'undefined'
                        && typeof statusApi.getSystemStatus === 'function';"
                );

                bool alertElementExists =
                    browser.FindElements(
                        By.Id("plant-api-alert")
                    ).Any();

                return apiReady && alertElementExists;
            });

            // ==================================
            // TEST 1 - Perenual er utilgængeligt
            // ==================================

            // Simulér et API-svar med fejlstatus.
            // Vi ændrer kun dette Chrome-vindue,
            // ikke det rigtige C# API.
            javascript.ExecuteScript(@"
                statusApi.getSystemStatus = async function() {
                    return {
                        isSoilMoistureCritical: false,
                        isSensorConnectionLost: false,
                        isPlantApiAvailable: false,
                        isWaterTankEmpty: null,
                        checkedAt: new Date().toISOString()
                    };
                };
            ");

            // Vue opdaterer automatisk hvert 5. sekund
            bool alertVisible = wait.Until(browser =>
                browser.FindElements(
                    By.Id("plant-api-alert")
                ).Any(element => element.Displayed)
            );

            Assert.True(
                alertVisible,
                "US22-advarslen skal vises, når plante-API'et er utilgængeligt."
            );

            // ==================================
            // TEST 2 - Perenual virker igen
            // ==================================
            javascript.ExecuteScript(@"
                statusApi.getSystemStatus = async function() {
                    return {
                        isSoilMoistureCritical: false,
                        isSensorConnectionLost: false,
                        isPlantApiAvailable: true,
                        isWaterTankEmpty: null,
                        checkedAt: new Date().toISOString()
                    };
                };
            ");

            bool alertHidden = wait.Until(browser =>
                browser.FindElements(
                    By.Id("plant-api-alert")
                ).Any(element => !element.Displayed)
            );

            Assert.True(
                alertHidden,
                "US22-advarslen skal forsvinde, når plante-API'et virker igen."
            );
        }
    }
}
