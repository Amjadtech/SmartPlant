using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;

namespace SmartPlant.SeleniumTests
{
    public abstract class SeleniumTestBase : IDisposable
    {
        protected readonly IWebDriver _driver;
        protected readonly WebDriverWait _wait;

        protected static readonly string BaseUrl =
           Environment.GetEnvironmentVariable("SMARTPLANT_FRONTEND_URL")
             ?? "http://127.0.0.1:5501/index.html";
        protected SeleniumTestBase()
        {
            _driver = new ChromeDriver();

            _wait = new WebDriverWait(
                _driver,
                TimeSpan.FromSeconds(10));
        }

        public void Dispose()
        {
            _driver.Quit();
            _driver.Dispose();
        }
    }
}