namespace Devpro.SalesPortal.BlazorWasmApp.PlaywrightTests.Support
{
    /// <summary>
    /// Settings of the end-to-end tests, all read from environment variables.
    /// </summary>
    public static class End2EndConfiguration
    {
        /// <summary>
        /// Main switch, off by default, so that <c>dotnet test</c> passes on a machine without the Playwright browser.
        /// </summary>
        public static bool Enabled => GetBool("E2E_ENABLED", false);

        public static bool Headless => GetBool("E2E_HEADLESS", true);

        public static float SlowMoMs => float.TryParse(Environment.GetEnvironmentVariable("E2E_SLOWMO_MS"), out var value) ? value : 0;

        private static bool GetBool(string name, bool defaultValue)
        {
            return bool.TryParse(Environment.GetEnvironmentVariable(name), out var value) ? value : defaultValue;
        }
    }
}
