using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Interactions;
using OpenQA.Selenium.Support.UI;

namespace SeleniumHerokuappTests
{
    /// <summary>
    /// Лабораторна робота 3. Варіант 2.
    /// Автоматизація тестування сторінок https://the-internet.herokuapp.com/
    /// </summary>
    [TestFixture]
    public class HerokuappTests
    {
        private const string BaseUrl = "https://the-internet.herokuapp.com";
        private IWebDriver driver;
        private WebDriverWait wait;
        private string DownloadDir;

        [SetUp]
        public void SetUp()
        {
            DownloadDir = Path.Combine(Path.GetTempPath(), "lab3_downloads");
            if (Directory.Exists(DownloadDir))
                Directory.Delete(DownloadDir, true);
            Directory.CreateDirectory(DownloadDir);

            var options = new ChromeOptions();
            options.AddUserProfilePreference("download.default_directory", DownloadDir);
            options.AddUserProfilePreference("download.prompt_for_download", false);
            options.AddArgument("--start-maximized");

            driver = new ChromeDriver(options);
            wait = new WebDriverWait(driver, TimeSpan.FromSeconds(10));
            wait.IgnoreExceptionTypes(typeof(NoSuchElementException),
                                      typeof(StaleElementReferenceException));
        }

        [TearDown]
        public void TearDown()
        {
            driver?.Quit();
            driver?.Dispose();
        }

        // 1. Forgot Password
        [Test]
        public void ForgotPassword_FormElementsAndInput()
        {
            driver.Navigate().GoToUrl(BaseUrl + "/forgot_password");

            var email = driver.FindElement(By.Id("email"));
            var submit = driver.FindElement(By.Id("form_submit"));
            Assert.That(email.Displayed && email.Enabled, Is.True);
            Assert.That(submit.Displayed, Is.True);

            email.SendKeys("test@example.com");
            Assert.That(email.GetAttribute("value"), Is.EqualTo("test@example.com"));

            submit.Click();
            wait.Until(d => !d.Url.EndsWith("/forgot_password"));
            Assert.That(driver.Url, Does.Not.EndWith("/forgot_password"));
        }

        // 2. Horizontal Slider
        [Test]
        public void HorizontalSlider_ChangesValueWithKeyboard()
        {
            driver.Navigate().GoToUrl(BaseUrl + "/horizontal_slider");

            var slider = driver.FindElement(By.CssSelector("input[type='range']"));
            var value = driver.FindElement(By.Id("range"));

            slider.SendKeys(Keys.Home);
            Assert.That(value.Text, Is.EqualTo("0"));

            slider.SendKeys(Keys.ArrowRight);
            slider.SendKeys(Keys.ArrowRight);
            Assert.That(value.Text, Is.EqualTo("1"));
        }

        // 3. Dropdown
        [Test]
        public void Dropdown_SelectOption()
        {
            driver.Navigate().GoToUrl(BaseUrl + "/dropdown");

            var select = new SelectElement(driver.FindElement(By.Id("dropdown")));
            Assert.That(select.SelectedOption.Text, Is.EqualTo("Please select an option"));
            Assert.That(select.Options.Count, Is.EqualTo(3));

            select.SelectByText("Option 1");
            Assert.That(select.SelectedOption.Text, Is.EqualTo("Option 1"));

            select.SelectByValue("2");
            Assert.That(select.SelectedOption.Text, Is.EqualTo("Option 2"));
        }

        // 4. Typos
        [Test]
        public void Typos_DetectRandomTypo()
        {
            driver.Navigate().GoToUrl(BaseUrl + "/typos");
            var paragraphs = driver.FindElements(By.CssSelector(".example p"));
            Assert.That(paragraphs.Count, Is.EqualTo(2));
            Assert.That(paragraphs[0].Text, Does.StartWith("This example demonstrates a typo"));

            bool typoFound = false;
            for (int i = 0; i < 10; i++)
            {
                string text = driver.FindElements(By.CssSelector(".example p"))[1].Text.Trim();
                Assert.That(text.EndsWith("won't.") || text.EndsWith("won,t."), Is.True,
                    "Неочікуваний текст: " + text);
                if (text.Contains("won,t"))
                {
                    typoFound = true;
                    TestContext.Out.WriteLine($"Помилку знайдено на завантаженні {i + 1}");
                }
                driver.Navigate().Refresh();
            }
            TestContext.Out.WriteLine($"Помилка траплялась: {typoFound}");
        }

        // 5. Entry Ad
        [Test]
        public void EntryAd_ModalAppearsAndCloses()
        {
            driver.Navigate().GoToUrl(BaseUrl + "/entry_ad");

            var modal = wait.Until(d =>
            {
                var m = d.FindElement(By.Id("modal"));
                return m.Displayed ? m : null;
            });
            var title = modal.FindElement(By.CssSelector(".modal-title h3"));
            Assert.That(title.Text, Is.EqualTo("THIS IS A MODAL WINDOW").IgnoreCase);

            modal.FindElement(By.CssSelector(".modal-footer p")).Click();
            wait.Until(d => !d.FindElement(By.Id("modal")).Displayed);
            Assert.That(driver.FindElement(By.Id("modal")).Displayed, Is.False);
        }

        // 6. File Download
        [Test]
        public void FileDownload_DownloadsFile()
        {
            driver.Navigate().GoToUrl(BaseUrl + "/download");

            var links = driver.FindElements(By.CssSelector(".example a"));
            Assert.That(links.Count, Is.GreaterThan(0));

            // беремо перший файл з простою назвою (без пробілів)
            var link = links.FirstOrDefault(l => !l.Text.Contains(' ') && l.Text.Contains('.'))
                       ?? links[0];
            Assert.That(link.GetAttribute("href"), Does.Contain("download/"));

            string fileName = link.Text.Trim();
            string path = Path.Combine(DownloadDir, fileName);
            link.Click();

            var longWait = new WebDriverWait(driver, TimeSpan.FromSeconds(20));
            longWait.Until(_ => File.Exists(path) && new FileInfo(path).Length > 0);
            Assert.That(File.Exists(path), Is.True);
            TestContext.Out.WriteLine("Завантажено: " + path);
        }

        // 7. Basic Auth
        [Test]
        public void BasicAuth_ValidCredentials()
        {
            driver.Navigate().GoToUrl("https://admin:admin@the-internet.herokuapp.com/basic_auth");

            Assert.That(driver.FindElement(By.TagName("h3")).Text, Is.EqualTo("Basic Auth"));
            Assert.That(driver.FindElement(By.CssSelector(".example p")).Text,
                Does.Contain("Congratulations! You must have the proper credentials."));
        }

        // 8. Dynamic Loading
        [Test]
        public void DynamicLoading_HiddenElementAppears()
        {
            driver.Navigate().GoToUrl(BaseUrl + "/dynamic_loading/1");

            Assert.That(driver.FindElement(By
