namespace RagDoll.GameFlow
{
    /// <summary>
    /// Marca que viaja entre escenas: el menu la enciende al pulsar Play y el nivel la consume.
    /// Al reiniciar el nivel (por ejemplo al morir) nadie la enciende, asi que la intro no se repite.
    /// </summary>
    public static class LevelIntroState
    {
        private static bool playNextIntro;

        public static void RequestIntro() => playNextIntro = true;

        /// <summary>Devuelve si hay que reproducir la intro y apaga la marca.</summary>
        public static bool Consume()
        {
            bool result = playNextIntro;
            playNextIntro = false;
            return result;
        }
    }
}