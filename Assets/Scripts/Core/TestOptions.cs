namespace RockBottom.Core
{
    /// <summary>
    /// Test-only conveniences (NOT game design). Toggled with function keys on the host; remove or default
    /// them to off before real playtests.
    /// </summary>
    public static class TestOptions
    {
        /// <summary>F7 (host): spiders cannot enter the yellow lobby pad, so tests can start in peace.</summary>
        public static bool SafeLobby = true;
    }
}
