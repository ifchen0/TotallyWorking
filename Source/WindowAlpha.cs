using System;
using System.Runtime.InteropServices;
using Verse;

namespace TotallyWorking
{
    // Makes the whole game window see-through (Windows only) as an alternative to the dark shade:
    // the desktop and other windows show through the game. A layered window has one alpha for the
    // whole window, so the overlay text fades with it. Removing the layered style restores the window.
    public static class WindowAlpha
    {
        private const int GWL_EXSTYLE = -20;
        private const long WS_EX_LAYERED = 0x00080000;
        private const uint LWA_ALPHA = 0x2;

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int index);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] private static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int index, IntPtr value);
        [DllImport("user32.dll")] private static extern bool SetLayeredWindowAttributes(IntPtr hWnd, uint colorKey, byte alpha, uint flags);

        private static IntPtr window;
        private static int appliedAlpha = -1; // -1 = not layered by us
        private static bool addedLayered;
        private static bool failed;

        public static bool Applied => appliedAlpha >= 0;

        // visibility: 0 = invisible, 1 = opaque.
        public static void Apply(float visibility)
        {
            if (failed || Environment.OSVersion.Platform != PlatformID.Win32NT)
                return;
            int alpha = (int)Math.Round(Math.Max(0.05f, Math.Min(1f, visibility)) * 255f);
            if (alpha == appliedAlpha)
                return;
            try
            {
                if (!Applied)
                {
                    if (window == IntPtr.Zero)
                        window = WindowDisguise.FindGameWindow();
                    if (window == IntPtr.Zero)
                        return;
                    long style = GetWindowLongPtr(window, GWL_EXSTYLE).ToInt64();
                    addedLayered = (style & WS_EX_LAYERED) == 0;
                    if (addedLayered)
                        SetWindowLongPtr(window, GWL_EXSTYLE, new IntPtr(style | WS_EX_LAYERED));
                }
                if (!SetLayeredWindowAttributes(window, 0, (byte)alpha, LWA_ALPHA))
                    throw new Exception("SetLayeredWindowAttributes error " + Marshal.GetLastWin32Error());
                appliedAlpha = alpha;
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        public static void Restore()
        {
            if (!Applied)
                return;
            try
            {
                SetLayeredWindowAttributes(window, 0, 255, LWA_ALPHA);
                if (addedLayered)
                {
                    long style = GetWindowLongPtr(window, GWL_EXSTYLE).ToInt64();
                    SetWindowLongPtr(window, GWL_EXSTYLE, new IntPtr(style & ~WS_EX_LAYERED));
                }
            }
            catch (Exception e)
            {
                Fail(e);
            }
            appliedAlpha = -1;
        }

        private static void Fail(Exception e)
        {
            failed = true;
            Log.Warning("[TotallyWorking] See-through window disabled: " + e.Message);
        }
    }
}
