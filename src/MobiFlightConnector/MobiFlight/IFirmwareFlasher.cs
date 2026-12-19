namespace MobiFlight
{
    /// <summary>
    /// One way to write firmware onto a board, e.g. avrdude or copying onto the board's USB drive.
    /// The board definition decides which one a board uses (D78).
    /// </summary>
    public interface IFirmwareFlasher
    {
        /// <summary>
        /// Whether the board definition has the settings this flasher needs.
        /// </summary>
        bool CanFlash(Board board);

        /// <summary>
        /// Writes the firmware onto the board. Throws if it fails.
        /// </summary>
        /// <param name="uploadPort">The COM port after the reset into the bootloader; empty if the board wasn't on a COM port.</param>
        void Flash(MobiFlightModule module, string uploadPort, string firmwarePath);
    }
}
