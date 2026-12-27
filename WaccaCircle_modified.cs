using LilyConsole;
using System;
using System.Linq;
using System.Threading;
using vJoyInterfaceWrap;
using SharpDX.DirectInput;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Drawing;
using System.Threading.Tasks;
using SpinWheelApp;
//using WaccaCircle;  // needed to use WaccaTable.cs

namespace WaccaCircle
{
    internal class WaccaCircle
    {
        static vJoy joystick = new vJoy();
        static bool vjoyAcquired = false;
        // Device ID (must be 1-16, based on vJoy configuration)
        static uint deviceId = 1;  // I compiled with this set to 1, 2, and 3
        static int LAG_DELAY = 10; // tweak between 0ms and 100ms to reduce CPU usage or increase responsiveness
        static long axis_max = 32767;
        static int canceled_value = 0;
        static sbyte intervalSet = 5;
        static double brightness = 100.0;
        static byte volume = 100;
        static Joystick ioboard = null;
        /* Tutorial: how to add a new app:
         * put the function name inside waccaCircleApps
         * write the displayed app name inside waccaCircleText
         * feel free to add a new axes ref inside WaccaTable, or a custom animation */
        static Func<int>[] waccaCircleApps = { WaccaCircleLauncher, WaccaCircle12, WaccaCircle24, WaccaCircle32,
                                                WaccaCircle96, WaccaCircleTaiko, WaccaCircleSDVX, WaccaCircleRPG, WaccaCircleLoveLive, WaccaCircleCemu, WaccaCircleMouse, WaccaCircleOsu, WaccaCircleKeyboard };
        static string[] waccaCircleText = { "Launching UI in 1 second...", "WaccaCircle12", "WaccaCircle24",
                                            "WaccaCircle32", "WaccaCircle96", "WaccaCircleTaiko",
                                            "WaccaCircleSDVX", "WaccaCircleRPG", "WaccaCircleLoveLive", "WaccaCircleCemu",
                                            "WaccaCircleMouse", "WaccaCircleOsu", "WaccaCircleKeyboard" };
        public static string exe_title = Path.Combine(Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location) ?? AppDomain.CurrentDomain.BaseDirectory, "WaccaCircleTitle.exe");
        static TouchController controller;
        static LightController lights;
        public static bool lights_have_been_sent_once = false;
        static byte arrowMode = 0; // 0 = app   1 = animation   2 = volume   3 = delay set   4 = brightness set  5 = anim speed
                                   // 6 = osu enter/esc   7 = buttons 14 and 15 Dinput    8 = interval set for 2, 3, 4, and 5

        private delegate bool ConsoleCtrlHandlerDelegate(int sig);

        [DllImport("Kernel32")]
        private static extern bool SetConsoleCtrlHandler(ConsoleCtrlHandlerDelegate handler, bool add);

        static ConsoleCtrlHandlerDelegate _consoleCtrlHandler;
        // ResetJoystickAndPoll static vars
        static int a;
        static bool pressed_on_loop;
        static bool rx_pressed_on_loop;
        static bool sl_pressed_on_loop;
        static int x_current;
        static int y_current;
        static int rx_current;
        static int ry_current;
        static int sl0_current;
        static int sl1_current;
        static byte inner_number_of_pressed_panels;
        static byte outer_number_of_pressed_panels;
        static bool do_not_change_app = false;

        [STAThread]
        public static void Main(string[] args)
        {
            try
            {
                //controller = new TouchController();
                //controller.Initialize();
                Console.CursorVisible = false;
                Console.WriteLine("Starting touch streams!");
                //controller.StartTouchStream();
                Console.WriteLine("Started!");
                lights = new LightController();
                if (!lights.Initialize())
                {
                    Console.WriteLine("Failed to load lights! Make sure USB2 is plugged correctly");
                }
            }
            catch (Exception e)
            {
                Console.WriteLine("The Port COM4 does not exist: " + e.Message);
            }

            WaccaTable.Initialize();
            WaccaColorStorage.LoadAllColors();

            // Initialize DirectInput
            var directInput = new DirectInput();
            var joystickGuid = Guid.Empty;

            foreach (var deviceInstance in directInput.GetDevices(DeviceType.Joystick, DeviceEnumerationFlags.AttachedOnly))
            {
                Console.WriteLine(deviceInstance.ProductName);
                joystickGuid = deviceInstance.InstanceGuid;
                if (deviceInstance.ProductName.StartsWith("I/O CONTROL BD"))
                {
                    break;
                }
            }

            if (joystickGuid == Guid.Empty)
            {
                Console.WriteLine("DInput IOBoard not connected. Please plug in USB1 if you want to use the volume and test buttons");
            }
            else
            {
                ioboard = new Joystick(directInput, joystickGuid);
                Console.WriteLine($"Found Joystick/Gamepad: {ioboard.Information.ProductName}");

                ioboard.Acquire();
                ioboard.Poll();
                var state = ioboard.GetCurrentState();
                var buttons = state.Buttons;
                if (buttons.Length < 10)
                {
                    Console.WriteLine("DInput IOBoard should have at least 10 buttons. Please plug in USB1");
                    ioboard.Unacquire();
                    ioboard.Dispose();
                    ioboard = null;
                    joystickGuid = Guid.Empty;
                }
                else
                {
                    Console.WriteLine("Press buttons to see their states. Press Ctrl+C to exit.");
                }
            }

            if (SetupJoystick() == -1)
            {
                Console.WriteLine("Continuing without vJoy.");
            }

            _consoleCtrlHandler += s =>
            {
                CleanUpBeforeExit();
                return false;
            };
            SetConsoleCtrlHandler(_consoleCtrlHandler, true);

            int current = 0;
            int return_val;
            while (true)
            {
                try
                {
                    if (File.Exists(exe_title))
                    {
                        RunExternalCommand(exe_title, waccaCircleText[current]);
                    }
                    lights_have_been_sent_once = false;
                    Console.WriteLine("Launching app");
                    return_val = waccaCircleApps[current]();
                    Console.WriteLine(return_val.ToString());
                    if (return_val == -2)
                    {
                        current += 1;
                    }
                    else
                    {
                        current += return_val;
                    }
                    if (current < 0) { current = waccaCircleApps.Length - 1; }
                    if (current >= waccaCircleApps.Length) { current = 0; }
                }
                catch (Exception e)
                {
                    if (vjoyAcquired)
                    {
                        joystick.RelinquishVJD(deviceId);
                        vjoyAcquired = false;
                    }
                    Thread.Sleep(1000 + canceled_value);
                    Console.WriteLine("vvv---------- Message -----------vvv");
                    Console.WriteLine(e.Message);
                    Console.WriteLine("vvv---------- StackTrace --------vvv");
                    Console.WriteLine(e.StackTrace);
                    if (e.InnerException != null)
                    {
                        Console.WriteLine("vvv---------- InnerException Message --------vvv");
                        Console.WriteLine(e.InnerException.Message);
                    }
                    Console.WriteLine("vvv---------- Source ------------vvv");
                    Console.WriteLine(e.Source);
                    Console.WriteLine("vvv---------- TargetSite --------vvv");
                    Console.WriteLine(e.TargetSite);
                    Console.WriteLine("vvv---------- HelpLink --------vvv");
                    Console.WriteLine(e.HelpLink);
                    Console.ReadLine();
                }
            }
        }

        public static void RunExternalCommand(string fileName, string arguments)
        {
            using (Process process = new Process())
            {
                process.StartInfo.FileName = fileName;
                process.StartInfo.Arguments = arguments;
                process.StartInfo.UseShellExecute = false;
                process.Start();
            }
        }

        static void CleanUpBeforeExit()
        {
            canceled_value = 2147480000;
            Console.WriteLine("ctrl+c detected!\ndisposing virtual Joystick....\ndone!\npress enter to exit...");
            if (vjoyAcquired)
            {
                joystick.RelinquishVJD(deviceId);
                vjoyAcquired = false;
            }
            if (lights != null)
            {
                lights.Close();
            }
            if (ioboard != null)
            {
                try { ioboard.Unacquire(); ioboard.Dispose(); } catch { }
                ioboard = null;
            }
        }

        static bool[] ioboard_buttons = Enumerable.Repeat(false, 10).ToArray();
        static int previous_a = 0;

        /// <summary>
        /// Retrieves the value of the IO board once per press.
        /// -2: no ioboard, 0: none, 1: Vol-, 2: Vol+, 4: Service, 8: Test.
        /// Bits 4..7 mirror buttons that remain held across consecutive polls
        /// (e.g. 0x11: Vol- held, 0x1b: Vol- held + Vol+ and Test just pressed).
        /// </summary>
        static int IOBoardPoll()
        {
            if (ioboard == null) return -2;
            ioboard.Poll();
            var state = ioboard.GetCurrentState();
            var buttons = state.Buttons;
            int total = 0;

            if (buttons[0]) // Vol-
            {
                total += 1;
                if (ioboard_buttons[0]) total += (1 << 4);
                ioboard_buttons[0] = true;
            }

            if (buttons[1]) // Vol+
            {
                total += 2;
                if (ioboard_buttons[1]) total += (2 << 4);
                ioboard_buttons[1] = true;
            }

            if (buttons[6]) // Service
            {
                total += 4;
                if (ioboard_buttons[6]) total += (4 << 4);
                ioboard_buttons[6] = true;
            }

            if (buttons[9]) // Test
            {
                total += 8;
                if (ioboard_buttons[9])
                {
                    total += (8 << 4);
                }
                else
                {
                    string testPath = Path.Combine(ahk, "test.ahk");
                    if (File.Exists(testPath))
                    {
                        Process.Start(new ProcessStartInfo { FileName = testPath, UseShellExecute = true });
                    }
                    else
                    {
                        Console.WriteLine("failed to find " + testPath);
                    }
                }
                ioboard_buttons[9] = true;
            }

            for (int i = 0; i < ioboard_buttons.Length; i++)
            {
                if (!buttons[i] && ioboard_buttons[i])
                {
                    ioboard_buttons[i] = false;
                }
            }

            return total;
        }

        private static sbyte ScrollUpOrDownOnArrowMode(sbyte value)
        {
            // 0 = app   1 = animation   2 = volume   3 = delay set   4 = brightness set  5 = anim speed
            // 6 = osu enter/esc   7 = buttons 14 and 15 DInput    8 = interval set for 2, 3, 4, and 5
            string Vol = null;
            string text = null;
            switch (arrowMode)
            {
                case 0:
                    return value;
                case 1:
                    WaccaColorStorage.animIndex += value;
                    WaccaTable.UpdateMyAnimBasedOnList();
                    break;
                case 2:
                {
                    Vol = "VolSet.ahk";
                    // Fix underflow: arithmetic performed in int before clamping to byte [0..100]
                    int newVol = volume + (value * intervalSet);
                    if (newVol > 100) newVol = 100;
                    else if (newVol < 0) newVol = 0;
                    volume = (byte)newVol;
                    text = $"volume = {volume}";
                    break;
                }
                case 3:
                    // Fix negative sleep crash: clamp LAG_DELAY >= 0
                    LAG_DELAY += (value * intervalSet);
                    if (LAG_DELAY < 0) LAG_DELAY = 0;
                    if (LAG_DELAY > 1000) LAG_DELAY = 1000;
                    text = $"delay = {LAG_DELAY}";
                    break;
                case 4:
                    brightness += (value * intervalSet);
                    if (brightness > 100.0) brightness = 100.0;
                    else if (brightness < 0.0) brightness = 0.0;
                    text = $"brightness = {brightness}";
                    break;
                case 5: // anim speed (TODO)
                    break;
                case 6:
                    Vol = (value == 1) ? "Escape.ahk" : "Enter.ahk";
                    break;
                case 7:
                    break;
                case 8:
                {
                    int newInterval = intervalSet + value;
                    if (newInterval < 1) newInterval = 1;
                    else if (newInterval > 100) newInterval = 100;
                    intervalSet = (sbyte)newInterval;
                    text = $"interval set = {intervalSet}";
                    break;
                }
            }

            if (!string.IsNullOrEmpty(text))
            {
                Console.WriteLine(text);
                if (!string.IsNullOrEmpty(exe_title) && File.Exists(exe_title))
                {
                    RunExternalCommand(exe_title, text);
                }
            }

            if (!string.IsNullOrEmpty(Vol))
            {
                string volPath = Path.Combine(ahk, Vol);
                if (File.Exists(volPath))
                {
                    if (arrowMode == 2)
                    {
                        ProcessStartInfo startInfo = new ProcessStartInfo
                        {
                            FileName = volPath,
                            Arguments = $"{volume}",
                            UseShellExecute = true,
                            CreateNoWindow = true
                        };
                        Process.Start(startInfo);
                    }
                    else
                    {
                        // Fix: else if prevents VolSet.ahk from being launched twice
                        Process.Start(new ProcessStartInfo { FileName = volPath, UseShellExecute = true });
                    }
                }
                else
                {
                    Console.WriteLine($"Debug: Failed to find {volPath}");
                }
            }
            return 0;
        }

        private static sbyte return_val = 0;

        private static sbyte ResetJoystickAndPoll(int button_number, bool[] button_pressed, bool[] button_pressed_on_loop, bool use_joystick = true)
        {
            if (joystick == null)
                return -1;

            if (use_joystick && vjoyAcquired)
            {
                if (pressed_on_loop)
                {
                    int totalPanels = outer_number_of_pressed_panels + inner_number_of_pressed_panels;
                    if (totalPanels > 0)
                    {
                        x_current = (sl0_current + rx_current) / totalPanels;
                        y_current = (sl1_current + ry_current) / totalPanels;
                        joystick.SetAxis(x_current, deviceId, HID_USAGES.HID_USAGE_X);
                        joystick.SetAxis(y_current, deviceId, HID_USAGES.HID_USAGE_Y);
                    }

                    if (inner_number_of_pressed_panels > 0)
                    {
                        sl0_current /= inner_number_of_pressed_panels;
                        sl1_current /= inner_number_of_pressed_panels;
                        joystick.SetAxis(sl0_current, deviceId, HID_USAGES.HID_USAGE_SL0);
                        joystick.SetAxis(sl1_current, deviceId, HID_USAGES.HID_USAGE_SL1);
                    }
                    if (outer_number_of_pressed_panels > 0)
                    {
                        rx_current /= outer_number_of_pressed_panels;
                        ry_current /= outer_number_of_pressed_panels;
                        joystick.SetAxis(rx_current, deviceId, HID_USAGES.HID_USAGE_RX);
                        joystick.SetAxis(ry_current, deviceId, HID_USAGES.HID_USAGE_RY);
                    }
                }
                else
                {
                    joystick.SetAxis((int)x_mid, deviceId, HID_USAGES.HID_USAGE_X);
                    joystick.SetAxis((int)y_mid, deviceId, HID_USAGES.HID_USAGE_Y);
                    joystick.SetAxis((int)y_mid, deviceId, HID_USAGES.HID_USAGE_Z);
                }

                if (!rx_pressed_on_loop)
                {
                    joystick.SetAxis((int)rx_mid, deviceId, HID_USAGES.HID_USAGE_RX);
                    joystick.SetAxis((int)ry_mid, deviceId, HID_USAGES.HID_USAGE_RY);
                    joystick.SetAxis((int)ry_mid, deviceId, HID_USAGES.HID_USAGE_RZ);
                }
                if (!sl_pressed_on_loop)
                {
                    joystick.SetAxis((int)sl0_mid, deviceId, HID_USAGES.HID_USAGE_SL0);
                    joystick.SetAxis((int)sl1_mid, deviceId, HID_USAGES.HID_USAGE_SL1);
                }
            }

            for (uint i = 1; i < button_number; i++)
            {
                if (button_pressed[i] && !button_pressed_on_loop[i])
                {
                    if (vjoyAcquired) joystick.SetBtn(false, deviceId, i);
                    button_pressed[i] = false;
                }
                button_pressed_on_loop[i] = false;
            }

            if (lights != null)
            {
                if (WaccaTable.color_anim != 2 && WaccaTable.color_anim != 5)
                {
                    LightFrame gradientFrame = new LightFrame { layers = { [0] = WaccaTable.layer0 } };
                    lights.SendLightFrame(gradientFrame);
                }
                else if (!lights_have_been_sent_once)
                {
                    LightFrame gradientFrame = new LightFrame { layers = { [0] = WaccaTable.layer0 } };
                    lights.SendLightFrame(gradientFrame);
                    lights_have_been_sent_once = true;
                }
            }

            try
            {
                a = IOBoardPoll();
                if (arrowMode == 7 && vjoyAcquired && a != -2)
                {
                    joystick.SetBtn((a & 1) == 1, deviceId, 14); // Button 14
                    joystick.SetBtn((a & 2) == 2, deviceId, 15); // Button 15
                }

                if (a == -2)
                {
                    return 0;
                }
                else if (a == 0x33)
                {
                    do_not_change_app = true;
                }
                else if ((previous_a == 0x11 || previous_a == 1) && a == 0 && !do_not_change_app)
                {
                    return_val = ScrollUpOrDownOnArrowMode(-1);
                    previous_a = a;
                    if (return_val != 0) return return_val;
                }
                else if ((previous_a == 0x22 || previous_a == 2) && a == 0 && !do_not_change_app)
                {
                    return_val = ScrollUpOrDownOnArrowMode(1);
                    previous_a = a;
                    if (return_val != 0) return return_val;
                }
                else if (a == 3 || a == 0x13 || a == 0x23)
                {
                    string text = null;
                    arrowMode++;
                    if (arrowMode > 8) arrowMode = 0;
                    switch (arrowMode)
                    {
                        case 0: text = "App"; break;
                        case 1: text = "Anim"; break;
                        case 2: text = "Volume"; break;
                        case 3: text = "Delay"; break;
                        case 4: text = "Brightness"; break;
                        case 5: text = "Anim Speed"; break;
                        case 6: text = "Esc / Enter"; break;
                        case 7: text = "DInput 14 / 15"; break;
                        case 8: text = "Interval Set"; break;
                    }
                    Console.WriteLine($"exe_title: {exe_title}");
                    Console.WriteLine($"text: {text}");
                    if (File.Exists(exe_title) && text != null)
                    {
                        RunExternalCommand(exe_title, text);
                    }
                }
                else if (a == 0)
                {
                    do_not_change_app = false;
                }
                previous_a = a;
            }
            catch (Exception e)
            {
                Console.WriteLine($"IOBoard error (a={a} previous_a={previous_a} arrowMode={arrowMode}): {e.Message}");
                // Fix: cleanly detach disconnected IO board instead of unreachable assignment after throw
                try { ioboard?.Dispose(); } catch { }
                ioboard = null;
            }
            return 0;
        }

        static int[][] axes = WaccaTable.axes;

        static double x_mid;
        static double y_mid;
        static double rx_mid;
        static double ry_mid;
        static double sl0_mid;
        static double sl1_mid;
        static string ahk = Path.Combine(Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location) ?? AppDomain.CurrentDomain.BaseDirectory, "ahk");

        private static int SetupJoystick()
        {
            if (!joystick.vJoyEnabled())
            {
                Console.WriteLine("vJoy driver not enabled: Failed to find vJoy.");
                return -1;
            }

            VjdStat status = joystick.GetVJDStatus(deviceId);
            if (status == VjdStat.VJD_STAT_FREE)
            {
                if (!joystick.AcquireVJD(deviceId))
                {
                    Console.WriteLine("Failed to acquire vJoy device.");
                    return -1;
                }
                vjoyAcquired = true;
                Console.WriteLine("vJoy device acquired successfully.");
            }
            else
            {
                Console.WriteLine("vJoy device is not free. Status: " + status.ToString());
                return -1;
            }

            if (joystick.GetVJDAxisExist(deviceId, HID_USAGES.HID_USAGE_X)) Console.WriteLine("Axis X available");
            if (joystick.GetVJDAxisExist(deviceId, HID_USAGES.HID_USAGE_Y)) Console.WriteLine("Axis Y available");
            if (joystick.GetVJDAxisExist(deviceId, HID_USAGES.HID_USAGE_Z)) Console.WriteLine("Axis Z available");
            if (joystick.GetVJDAxisExist(deviceId, HID_USAGES.HID_USAGE_RX)) Console.WriteLine("Axis RX available");
            if (joystick.GetVJDAxisExist(deviceId, HID_USAGES.HID_USAGE_RY)) Console.WriteLine("Axis RY available");
            if (joystick.GetVJDAxisExist(deviceId, HID_USAGES.HID_USAGE_RZ)) Console.WriteLine("Axis RZ available");
            if (joystick.GetVJDAxisExist(deviceId, HID_USAGES.HID_USAGE_SL0)) Console.WriteLine("Axis SL0 available");
            if (joystick.GetVJDAxisExist(deviceId, HID_USAGES.HID_USAGE_SL1)) Console.WriteLine("Axis SL1 available");

            long x_max = 0, x_min = 0, y_max = 0, y_min = 0;
            joystick.GetVJDAxisMax(deviceId, HID_USAGES.HID_USAGE_X, ref x_max);
            joystick.GetVJDAxisMin(deviceId, HID_USAGES.HID_USAGE_X, ref x_min);
            joystick.GetVJDAxisMax(deviceId, HID_USAGES.HID_USAGE_Y, ref y_max);
            joystick.GetVJDAxisMin(deviceId, HID_USAGES.HID_USAGE_Y, ref y_min);

            long rx_max = 0, rx_min = 0, ry_max = 0, ry_min = 0;
            joystick.GetVJDAxisMax(deviceId, HID_USAGES.HID_USAGE_RX, ref rx_max);
            joystick.GetVJDAxisMin(deviceId, HID_USAGES.HID_USAGE_RX, ref rx_min);
            joystick.GetVJDAxisMax(deviceId, HID_USAGES.HID_USAGE_RY, ref ry_max);
            joystick.GetVJDAxisMin(deviceId, HID_USAGES.HID_USAGE_RY, ref ry_min);

            // Fix copy-paste bug: query SL0 and SL1 instead of RX and RY
            long sl0_max = 0, sl0_min = 0, sl1_max = 0, sl1_min = 0;
            joystick.GetVJDAxisMax(deviceId, HID_USAGES.HID_USAGE_SL0, ref sl0_max);
            joystick.GetVJDAxisMin(deviceId, HID_USAGES.HID_USAGE_SL0, ref sl0_min);
            joystick.GetVJDAxisMax(deviceId, HID_USAGES.HID_USAGE_SL1, ref sl1_max);
            joystick.GetVJDAxisMin(deviceId, HID_USAGES.HID_USAGE_SL1, ref sl1_min);

            Console.WriteLine($"sl0_max: {sl0_max}   sl1_max: {sl1_max}");
            Console.WriteLine($"sl0_min: {sl0_min}   sl1_min: {sl1_min}");

            long[] maxes = { y_max, x_max, ry_max, rx_max, sl0_max, sl1_max };
            long[] mins = { y_min, x_min, ry_min, rx_min, sl0_min, sl1_min };
            for (int i = 0; i < maxes.Length; i++)
            {
                if (maxes[i] != axis_max)
                {
                    Console.WriteLine($"this program will not work as expected. maxes[{i}] is {maxes[i]}\nchanging axis max....");
                    axis_max = maxes[i];
                }
                if (mins[i] != 0)
                {
                    Console.WriteLine($"this program will not work as expected. mins[{i}] is {mins[i]}");
                }
            }

            x_mid = (x_max - x_min) / 2.0;
            y_mid = (y_max - y_min) / 2.0;
            rx_mid = (rx_max - rx_min) / 2.0;
            ry_mid = (ry_max - ry_min) / 2.0;
            sl0_mid = (sl0_max - sl0_min) / 2.0;
            sl1_mid = (sl1_max - sl1_min) / 2.0;
            return 0;
        }

        private static int WaccaCircle12()
        {
            sbyte poll;
            bool[] button_pressed = Enumerable.Repeat(false, 13).ToArray();
            bool[] button_pressed_on_loop = Enumerable.Repeat(false, 13).ToArray();
            while (true)
            {
                WaccaTable.PrepLight12(lights);
                Thread.Sleep(LAG_DELAY);
                if (controller != null)
                {
                    controller.GetTouchData();
                    for (byte i = 0; i < 4; i++)
                    {
                        for (byte j = 0; j < 60; j++)
                        {
                            if (controller.touchData[i, j]) // if the circle is touched
                            {
                                for (int k = 2; k < 3; k++) // buttons from 1 to 12
                                {
                                    button_pressed_on_loop[axes[j][k]] = true;
                                    for (byte m = 0; m < axes.Length; m++)
                                    {
                                        if (axes[m][2] == axes[j][k])
                                        {
                                            WaccaTable.layer0.SetSegmentColor(0, m, LightColor.White);
                                            WaccaTable.layer0.SetSegmentColor(1, m, LightColor.White);
                                            WaccaTable.layer0.SetSegmentColor(2, m, LightColor.White);
                                            WaccaTable.layer0.SetSegmentColor(3, m, LightColor.White);
                                        }
                                    }
                                    if (!button_pressed[axes[j][k]])
                                    {
                                        if (vjoyAcquired) joystick.SetBtn(true, deviceId, (uint)axes[j][k]);
                                        button_pressed[axes[j][k]] = true;
                                    }
                                }
                            }
                        }
                    }
                }
                poll = ResetJoystickAndPoll(13, button_pressed, button_pressed_on_loop, false);
                if (poll != 0) return poll;
            }
        }

        private static int WaccaCircle24()
        {
            sbyte poll;
            bool[] button_pressed = Enumerable.Repeat(false, 25).ToArray();
            bool[] button_pressed_on_loop = Enumerable.Repeat(false, 25).ToArray();
            while (true)
            {
                WaccaTable.PrepLight24(lights);
                Thread.Sleep(LAG_DELAY);
                if (controller != null)
                {
                    controller.GetTouchData();
                    for (int i = 0; i < 4; i++)
                    {
                        for (int j = 0; j < 60; j++)
                        {
                            if (controller.touchData[i, j]) // if the circle is touched
                            {
                                if (i > 1)
                                {
                                    for (byte m = 0; m < axes.Length; m++)
                                    {
                                        if (axes[m][2] == axes[j][2])
                                        {
                                            WaccaTable.layer0.SetSegmentColor(2, m, LightColor.White);
                                            WaccaTable.layer0.SetSegmentColor(3, m, LightColor.White);
                                        }
                                    }
                                    for (int k = 2; k < 3; k++)
                                    {
                                        int btn = axes[j][k] + 12;
                                        button_pressed_on_loop[btn] = true;
                                        if (!button_pressed[btn])
                                        {
                                            if (vjoyAcquired) joystick.SetBtn(true, deviceId, (uint)btn);
                                            button_pressed[btn] = true;
                                        }
                                    }
                                }
                                else
                                {
                                    for (byte m = 0; m < axes.Length; m++)
                                    {
                                        if (axes[m][2] == axes[j][2])
                                        {
                                            WaccaTable.layer0.SetSegmentColor(0, m, LightColor.White);
                                            WaccaTable.layer0.SetSegmentColor(1, m, LightColor.White);
                                        }
                                    }
                                    for (int k = 2; k < 3; k++)
                                    {
                                        int btn = axes[j][k];
                                        button_pressed_on_loop[btn] = true;
                                        if (!button_pressed[btn])
                                        {
                                            if (vjoyAcquired) joystick.SetBtn(true, deviceId, (uint)btn);
                                            button_pressed[btn] = true;
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
                poll = ResetJoystickAndPoll(25, button_pressed, button_pressed_on_loop, false);
                if (poll != 0) return poll;
            }
        }

        private static int WaccaCircle32()
        {
            sbyte poll;
            bool[] button_pressed = Enumerable.Repeat(false, 33).ToArray();
            bool[] button_pressed_on_loop = Enumerable.Repeat(false, 33).ToArray();

            while (true)
            {
                WaccaTable.PrepLight32(lights);
                Thread.Sleep(LAG_DELAY);
                pressed_on_loop = false;
                rx_pressed_on_loop = false;
                sl_pressed_on_loop = false;
                inner_number_of_pressed_panels = 0;
                outer_number_of_pressed_panels = 0;
                rx_current = 0;
                ry_current = 0;
                sl0_current = 0;
                sl1_current = 0;
                if (controller != null)
                {
                    controller.GetTouchData();
                    for (int i = 0; i < 4; i++)
                    {
                        for (int j = 0; j < 60; j++)
                        {
                            if (controller.touchData[i, j]) // if the circle is touched
                            {
                                pressed_on_loop = true;
                                if (i > 1)
                                {
                                    outer_number_of_pressed_panels++;
                                    rx_current += axes[j][0];
                                    ry_current += axes[j][1];
                                    for (int k = 4; k < 7; k++) // outer buttons 25 to 32 (offset +8)
                                    {
                                        int btn = axes[j][k] + 8;
                                        button_pressed_on_loop[btn] = true;
                                        if (!button_pressed[btn])
                                        {
                                            if (vjoyAcquired) joystick.SetBtn(true, deviceId, (uint)btn);
                                            button_pressed[btn] = true;
                                        }
                                    }
                                    rx_pressed_on_loop = true;
                                }
                                else
                                {
                                    inner_number_of_pressed_panels++;
                                    sl0_current += axes[j][0];
                                    sl1_current += axes[j][1];
                                    for (byte m = 0; m < axes.Length; m++)
                                    {
                                        if (axes[m][2] == axes[j][2])
                                        {
                                            WaccaTable.layer0.SetSegmentColor(0, m, LightColor.White);
                                            WaccaTable.layer0.SetSegmentColor(1, m, LightColor.White);
                                        }
                                    }
                                    for (int k = 2; k < 7; k++) // inner buttons 1 to 24
                                    {
                                        int btn = axes[j][k];
                                        button_pressed_on_loop[btn] = true;
                                        if (!button_pressed[btn])
                                        {
                                            if (vjoyAcquired) joystick.SetBtn(true, deviceId, (uint)btn);
                                            button_pressed[btn] = true;
                                        }
                                    }
                                    sl_pressed_on_loop = true;
                                }
                            }
                        }
                    }
                }
                poll = ResetJoystickAndPoll(33, button_pressed, button_pressed_on_loop);
                if (poll != 0) return poll;
            }
        }

        private static int WaccaCircle96()
        {
            sbyte poll;
            bool[] button_pressed = Enumerable.Repeat(false, 97).ToArray();
            bool[] button_pressed_on_loop = Enumerable.Repeat(false, 97).ToArray();
            byte n = 32;
            int n2 = 64;
            while (true)
            {
                WaccaTable.PrepLight32(lights);
                Thread.Sleep(LAG_DELAY);
                pressed_on_loop = false;
                rx_pressed_on_loop = false;
                sl_pressed_on_loop = false;
                inner_number_of_pressed_panels = 0;
                outer_number_of_pressed_panels = 0;
                rx_current = 0;
                ry_current = 0;
                sl0_current = 0;
                sl1_current = 0;
                if (controller != null)
                {
                    controller.GetTouchData();
                    for (int i = 0; i < 4; i++)
                    {
                        for (int j = 0; j < 60; j++)
                        {
                            if (controller.touchData[i, j]) // if the circle is touched
                            {
                                pressed_on_loop = true;
                                if (i > 1)
                                {
                                    outer_number_of_pressed_panels++;
                                    rx_current += axes[j][0];
                                    ry_current += axes[j][1];
                                    for (int k = 2; k < 8; k++) // offsets +32 and +64
                                    {
                                        int b2 = axes[j][k] + n2;
                                        button_pressed_on_loop[b2] = true;
                                        if (!button_pressed[b2])
                                        {
                                            if (vjoyAcquired) joystick.SetBtn(true, deviceId, (uint)b2);
                                            button_pressed[b2] = true;
                                        }

                                        int b1 = axes[j][k] + n;
                                        button_pressed_on_loop[b1] = true;
                                        if (!button_pressed[b1])
                                        {
                                            if (vjoyAcquired) joystick.SetBtn(true, deviceId, (uint)b1);
                                            button_pressed[b1] = true;
                                        }
                                    }
                                    rx_pressed_on_loop = true;
                                }
                                else
                                {
                                    inner_number_of_pressed_panels++;
                                    sl0_current += axes[j][0];
                                    sl1_current += axes[j][1];
                                    for (byte m = 0; m < axes.Length; m++)
                                    {
                                        if (axes[m][2] == axes[j][2])
                                        {
                                            WaccaTable.layer0.SetSegmentColor(0, m, LightColor.White);
                                            WaccaTable.layer0.SetSegmentColor(1, m, LightColor.White);
                                        }
                                    }
                                    for (int k = 2; k < 8; k++)
                                    {
                                        int b0 = axes[j][k];
                                        button_pressed_on_loop[b0] = true;
                                        if (!button_pressed[b0])
                                        {
                                            if (vjoyAcquired) joystick.SetBtn(true, deviceId, (uint)b0);
                                            button_pressed[b0] = true;
                                        }

                                        int b1 = axes[j][k] + n;
                                        button_pressed_on_loop[b1] = true;
                                        if (!button_pressed[b1])
                                        {
                                            if (vjoyAcquired) joystick.SetBtn(true, deviceId, (uint)b1);
                                            button_pressed[b1] = true;
                                        }
                                    }
                                    sl_pressed_on_loop = true;
                                }
                            }
                        }
                    }
                }
                poll = ResetJoystickAndPoll(97, button_pressed, button_pressed_on_loop);
                if (poll != 0) return poll;
            }
        }

        private static int WaccaCircleTaiko()
        {
            sbyte poll;
            bool[] button_pressed = Enumerable.Repeat(false, 17).ToArray();
            bool[] button_pressed_on_loop = Enumerable.Repeat(false, 17).ToArray();
            sbyte u = -11;
            sbyte s = -9;
            while (true)
            {
                WaccaTable.PrepLightTaiko(lights);
                Thread.Sleep(LAG_DELAY);
                if (controller != null)
                {
                    controller.GetTouchData();
                    for (int i = 0; i < 4; i++)
                    {
                        for (int j = 0; j < 60; j++)
                        {
                            if (controller.touchData[i, j]) // if the circle is touched
                            {
                                if (i > 1)
                                {
                                    for (byte m = 0; m < axes.Length; m++)
                                    {
                                        if (axes[m][6] == axes[j][6])
                                        {
                                            WaccaTable.layer0.SetSegmentColor(2, m, LightColor.White);
                                            WaccaTable.layer0.SetSegmentColor(3, m, LightColor.White);
                                        }
                                    }
                                    for (int k = 6; k < 7; k++)
                                    {
                                        int btn = axes[j][k] + u;
                                        button_pressed_on_loop[btn] = true;
                                        if (!button_pressed[btn])
                                        {
                                            if (vjoyAcquired) joystick.SetBtn(true, deviceId, (uint)btn);
                                            button_pressed[btn] = true;
                                        }
                                    }
                                }
                                else
                                {
                                    for (byte m = 0; m < axes.Length; m++)
                                    {
                                        if (axes[m][6] == axes[j][6])
                                        {
                                            WaccaTable.layer0.SetSegmentColor(0, m, LightColor.White);
                                            WaccaTable.layer0.SetSegmentColor(1, m, LightColor.White);
                                        }
                                    }
                                    for (int k = 6; k < 7; k++)
                                    {
                                        int btn = axes[j][k] + s;
                                        button_pressed_on_loop[btn] = true;
                                        if (!button_pressed[btn])
                                        {
                                            if (vjoyAcquired) joystick.SetBtn(true, deviceId, (uint)btn);
                                            button_pressed[btn] = true;
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
                poll = ResetJoystickAndPoll(17, button_pressed, button_pressed_on_loop, false);
                if (poll != 0) return poll;
            }
        }

        private static int WaccaCircleSDVX()
        {
            sbyte poll;
            int[][] localAxes = WaccaTable.SDVXaxesxy0125LoveLive017;
            int rx_cur;
            int ry_cur;
            byte outer_number_ry;
            byte outer_number_pressed;
            bool[] button_pressed = Enumerable.Repeat(false, 14).ToArray();
            bool[] button_pressed_on_loop = Enumerable.Repeat(false, 14).ToArray();
            byte state = 0; // 0 = full left, 1 = half left half right, 2 = full right
            while (true)
            {
                WaccaTable.PrepLightSDVX(lights, state);
                Thread.Sleep(LAG_DELAY);
                outer_number_pressed = 0;
                outer_number_ry = 0;
                rx_cur = 0;
                ry_cur = 0;
                if (controller != null)
                {
                    controller.GetTouchData();
                    for (int i = 0; i < 4; i++)
                    {
                        for (int j = 0; j < 60; j++)
                        {
                            if (controller.touchData[i, j]) // if the circle is touched
                            {
                                if (i > 1)
                                {
                                    if (state == 0)
                                    {
                                        outer_number_pressed++;
                                        rx_cur += localAxes[j][0];
                                        for (byte m = 0; m < localAxes.Length; m++)
                                        {
                                            WaccaTable.layer0.SetSegmentColor(2, m, LightColor.White);
                                            WaccaTable.layer0.SetSegmentColor(3, m, LightColor.White);
                                        }
                                    }
                                    else if (state == 2)
                                    {
                                        for (byte m = 0; m < localAxes.Length; m++)
                                        {
                                            WaccaTable.layer0.SetSegmentColor(2, m, LightColor.White);
                                            WaccaTable.layer0.SetSegmentColor(3, m, LightColor.White);
                                        }
                                        outer_number_ry++;
                                        ry_cur += localAxes[j][1];
                                    }
                                    // Fix: else if prevents state 0 and state 2 from falling into the else branch!
                                    else if (state == 1 && j < 30)
                                    {
                                        for (byte m = 0; m < localAxes.Length; m++)
                                        {
                                            if (localAxes[m][5] == localAxes[j][5])
                                            {
                                                WaccaTable.layer0.SetSegmentColor(2, m, LightColor.White);
                                                WaccaTable.layer0.SetSegmentColor(3, m, LightColor.White);
                                            }
                                        }
                                        ry_cur += localAxes[j][1];
                                        outer_number_ry++;
                                    }
                                    else if (state == 1) // j >= 30
                                    {
                                        for (byte m = 0; m < localAxes.Length; m++)
                                        {
                                            if (localAxes[m][5] == localAxes[j][5])
                                            {
                                                WaccaTable.layer0.SetSegmentColor(2, m, LightColor.White);
                                                WaccaTable.layer0.SetSegmentColor(3, m, LightColor.White);
                                            }
                                        }
                                        outer_number_pressed++;
                                        rx_cur += localAxes[j][1]; // kept as original mapping
                                    }
                                }
                                else
                                {
                                    for (byte m = 0; m < localAxes.Length; m++)
                                    {
                                        if (localAxes[m][2] == localAxes[j][2])
                                        {
                                            WaccaTable.layer0.SetSegmentColor(0, m, LightColor.White);
                                            WaccaTable.layer0.SetSegmentColor(1, m, LightColor.White);
                                        }
                                    }
                                    for (int k = 2; k < 3; k++)
                                    {
                                        int btn = localAxes[j][k];
                                        button_pressed_on_loop[btn] = true;
                                        if (!button_pressed[btn])
                                        {
                                            if (btn == 10)
                                            {
                                                state++;
                                                if (state == 3) state = 0;
                                            }
                                            if (vjoyAcquired) joystick.SetBtn(true, deviceId, (uint)btn);
                                            button_pressed[btn] = true;
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
                if (vjoyAcquired)
                {
                    if (outer_number_pressed > 0)
                    {
                        rx_cur /= outer_number_pressed;
                        joystick.SetAxis(rx_cur, deviceId, HID_USAGES.HID_USAGE_RX);
                    }
                    if (outer_number_ry > 0)
                    {
                        ry_cur /= outer_number_ry;
                        joystick.SetAxis(ry_cur, deviceId, HID_USAGES.HID_USAGE_RY);
                    }
                }
                poll = ResetJoystickAndPoll(14, button_pressed, button_pressed_on_loop, false);
                if (poll != 0) return poll;
            }
        }

        private static int WaccaCircleRPG()
        {
            sbyte poll;
            int[][] localAxes = WaccaTable.RPGaxes;
            bool[] button_pressed = Enumerable.Repeat(false, 17).ToArray();
            bool[] button_pressed_on_loop = Enumerable.Repeat(false, 17).ToArray();

            while (true)
            {
                WaccaTable.PrepLightRPG(lights);
                Thread.Sleep(LAG_DELAY);
                if (controller != null)
                {
                    controller.GetTouchData();
                    for (int i = 0; i < 4; i++)
                    {
                        for (int j = 0; j < 60; j++)
                        {
                            if (controller.touchData[i, j]) // if the circle is touched
                            {
                                if (i > 1)
                                {
                                    for (byte m = 0; m < localAxes.Length; m++)
                                    {
                                        if (localAxes[m][3] == localAxes[j][3])
                                        {
                                            WaccaTable.layer0.SetSegmentColor(2, m, LightColor.White);
                                            WaccaTable.layer0.SetSegmentColor(3, m, LightColor.White);
                                        }
                                    }
                                    for (int k = 4; k < 5; k++)
                                    {
                                        int btn = localAxes[j][k];
                                        button_pressed_on_loop[btn] = true;
                                        if (!button_pressed[btn])
                                        {
                                            if (vjoyAcquired) joystick.SetBtn(true, deviceId, (uint)btn);
                                            button_pressed[btn] = true;
                                        }
                                    }
                                }
                                else
                                {
                                    for (byte m = 0; m < localAxes.Length; m++)
                                    {
                                        if (localAxes[m][3] == localAxes[j][3])
                                        {
                                            WaccaTable.layer0.SetSegmentColor(0, m, LightColor.White);
                                            WaccaTable.layer0.SetSegmentColor(1, m, LightColor.White);
                                        }
                                    }
                                    for (int k = 3; k < 4; k++)
                                    {
                                        int btn = localAxes[j][k];
                                        button_pressed_on_loop[btn] = true;
                                        if (!button_pressed[btn])
                                        {
                                            if (vjoyAcquired) joystick.SetBtn(true, deviceId, (uint)btn);
                                            button_pressed[btn] = true;
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
                poll = ResetJoystickAndPoll(17, button_pressed, button_pressed_on_loop, false);
                if (poll != 0) return poll;
            }
        }

        private static int WaccaCircleOsu()
        {
            sbyte poll;
            bool[] button_pressed = Enumerable.Repeat(false, 33).ToArray();
            bool[] button_pressed_on_loop = Enumerable.Repeat(false, 33).ToArray();
            bool[] keydown = Enumerable.Repeat(false, 33).ToArray();
            sbyte n = -24;
            sbyte s = -20;
            sbyte u = -16;
            while (true)
            {
                WaccaTable.PrepLightOsu(lights);
                Thread.Sleep(LAG_DELAY);
                if (controller != null)
                {
                    controller.GetTouchData();
                    for (int i = 0; i < 4; i++)
                    {
                        for (int j = 0; j < 60; j++)
                        {
                            if (controller.touchData[i, j]) // if the circle is touched
                            {
                                if (i > 1)
                                {
                                    for (int k = 4; k < 5; k++)
                                    {
                                        int idx = axes[j][k] + u;
                                        if (!button_pressed[idx])
                                        {
                                            button_pressed[idx] = true;
                                            string script = Path.Combine(ahk, $"osu{idx}d.ahk");
                                            if (File.Exists(script))
                                            {
                                                Process.Start(new ProcessStartInfo { FileName = script, UseShellExecute = true });
                                                keydown[idx] = true;
                                            }
                                            else
                                            {
                                                Console.WriteLine("failed to find " + script);
                                            }
                                        }
                                        button_pressed_on_loop[idx] = true;
                                    }
                                }
                                for (byte m = 0; m < axes.Length; m++)
                                {
                                    if (axes[m][7] == axes[j][7])
                                    {
                                        WaccaTable.layer0.SetSegmentColor(0, m, LightColor.White);
                                        WaccaTable.layer0.SetSegmentColor(1, m, LightColor.White);
                                        WaccaTable.layer0.SetSegmentColor(2, m, LightColor.White);
                                        WaccaTable.layer0.SetSegmentColor(3, m, LightColor.White);
                                    }
                                }
                                for (int k = 7; k < 8; k++)
                                {
                                    int mapped = axes[j][k] + s;
                                    button_pressed_on_loop[mapped] = true;
                                    if (!button_pressed[mapped])
                                    {
                                        if (vjoyAcquired) joystick.SetBtn(true, deviceId, (uint)(axes[j][k] + n));
                                        button_pressed[mapped] = true;
                                    }
                                }
                            }
                        }
                    }
                }
                for (uint i = 1; i < 13; i++)
                {
                    if (button_pressed[i] && !button_pressed_on_loop[i])
                    {
                        button_pressed[i] = false;
                        if (i < 5)
                        {
                            if (keydown[i])
                            {
                                string script = Path.Combine(ahk, $"osu{i}u.ahk");
                                if (File.Exists(script))
                                    Process.Start(new ProcessStartInfo { FileName = script, UseShellExecute = true });
                                else
                                    Console.WriteLine("failed to find " + script);
                                keydown[i] = false;
                            }
                        }
                        else
                        {
                            // Fix: release strictly the mapped vJoy button (1..8) instead of releasing wrong button i
                            if (vjoyAcquired) joystick.SetBtn(false, deviceId, (uint)(i + n - s));
                        }
                    }
                    button_pressed_on_loop[i] = false;
                }
                poll = ResetJoystickAndPoll(1, button_pressed, button_pressed_on_loop, false);
                if (poll != 0) return poll;
            }
        }

        private static int WaccaCircleLoveLive()
        {
            sbyte poll;
            bool[] button_pressed = Enumerable.Repeat(false, 14).ToArray();
            bool[] button_pressed_on_loop = Enumerable.Repeat(false, 14).ToArray();
            // Fix: local variable instead of clobbering static WaccaCircle.axes for all other modes!
            int[][] localAxes = WaccaTable.SDVXaxesxy0125LoveLive017;
            while (true)
            {
                WaccaTable.PrepLightLoveLive(lights);
                Thread.Sleep(LAG_DELAY);
                if (controller != null)
                {
                    controller.GetTouchData();
                    for (byte i = 0; i < 4; i++)
                    {
                        for (byte j = 0; j < 60; j++)
                        {
                            if (controller.touchData[i, j]) // if the circle is touched
                            {
                                for (int k = 7; k < 8; k++)
                                {
                                    int btn = localAxes[j][k];
                                    button_pressed_on_loop[btn] = true;
                                    for (byte m = 0; m < localAxes.Length; m++)
                                    {
                                        if (localAxes[m][7] == btn)
                                        {
                                            WaccaTable.layer0.SetSegmentColor(0, m, LightColor.White);
                                            WaccaTable.layer0.SetSegmentColor(1, m, LightColor.White);
                                            WaccaTable.layer0.SetSegmentColor(2, m, LightColor.White);
                                            WaccaTable.layer0.SetSegmentColor(3, m, LightColor.White);
                                        }
                                    }
                                    if (!button_pressed[btn])
                                    {
                                        if (btn == 12)
                                        {
                                            string script = Path.Combine(ahk, "Ppressd.ahk");
                                            if (File.Exists(script))
                                                Process.Start(new ProcessStartInfo { FileName = script, UseShellExecute = true });
                                            else
                                                Console.WriteLine("failed to find " + script);
                                        }
                                        else
                                        {
                                            if (vjoyAcquired) joystick.SetBtn(true, deviceId, (uint)btn);
                                        }
                                        button_pressed[btn] = true;
                                    }
                                }
                            }
                        }
                    }
                }
                for (uint i = 1; i < 14; i++)
                {
                    if (button_pressed[i] && !button_pressed_on_loop[i])
                    {
                        if (i == 12)
                        {
                            string script = Path.Combine(ahk, "Ppressu.ahk");
                            if (File.Exists(script))
                                Process.Start(new ProcessStartInfo { FileName = script, UseShellExecute = true });
                            else
                                Console.WriteLine("failed to find " + script);
                        }
                        else
                        {
                            if (vjoyAcquired) joystick.SetBtn(false, deviceId, i);
                        }
                        button_pressed[i] = false;
                    }
                    button_pressed_on_loop[i] = false;
                }
                poll = ResetJoystickAndPoll(1, button_pressed, button_pressed_on_loop, false);
                if (poll != 0) return poll;
            }
        }

        private static int WaccaCircleCemu()
        {
            sbyte poll;
            bool outer_rx_pressed;
            int x_cur;
            int y_cur;
            byte outer_number_pressed;
            bool[] button_pressed = Enumerable.Repeat(false, 29).ToArray();
            bool[] button_pressed_on_loop = Enumerable.Repeat(false, 29).ToArray();

            while (true)
            {
                WaccaTable.PrepLight32(lights);
                Thread.Sleep(LAG_DELAY);
                outer_rx_pressed = false;
                outer_number_pressed = 0;
                x_cur = 0;
                y_cur = 0;
                if (controller != null)
                {
                    controller.GetTouchData();
                    for (int i = 0; i < 4; i++)
                    {
                        for (int j = 0; j < 60; j++)
                        {
                            if (controller.touchData[i, j]) // if the circle is touched
                            {
                                if (i > 1)
                                {
                                    outer_number_pressed++;
                                    x_cur += axes[j][0];
                                    y_cur += axes[j][1];
                                    for (int k = 4; k < 5; k++)
                                    {
                                        int btn = axes[j][k] + 8;
                                        button_pressed_on_loop[btn] = true;
                                        if (!button_pressed[btn]) button_pressed[btn] = true;
                                    }
                                    outer_rx_pressed = true;
                                }
                                else
                                {
                                    for (byte m = 0; m < axes.Length; m++)
                                    {
                                        if (axes[m][2] == axes[j][2])
                                        {
                                            WaccaTable.layer0.SetSegmentColor(0, m, LightColor.White);
                                            WaccaTable.layer0.SetSegmentColor(1, m, LightColor.White);
                                        }
                                    }
                                    for (int k = 2; k < 3; k++)
                                    {
                                        int btn = axes[j][k];
                                        button_pressed_on_loop[btn] = true;
                                        if (!button_pressed[btn])
                                        {
                                            if (btn != 1 && btn != 3 && btn != 9 && btn != 11)
                                            {
                                                if (vjoyAcquired) joystick.SetBtn(true, deviceId, (uint)btn);
                                            }
                                            button_pressed[btn] = true;
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
                if (outer_rx_pressed && outer_number_pressed > 0)
                {
                    if (button_pressed[1])
                    {
                        for (uint i = 25; i < 29; i++)
                        {
                            if (button_pressed[i])
                            {
                                if (vjoyAcquired) joystick.SetBtn(true, deviceId, i - 12);
                                button_pressed_on_loop[i - 12] = true;
                                button_pressed[i - 12] = true;
                            }
                        }
                    }
                    else if (button_pressed[3])
                    {
                        if (vjoyAcquired)
                        {
                            if (!button_pressed_on_loop[3])
                            {
                                joystick.SetAxis((int)rx_mid, deviceId, HID_USAGES.HID_USAGE_RX);
                                joystick.SetAxis((int)ry_mid, deviceId, HID_USAGES.HID_USAGE_RY);
                            }
                            else
                            {
                                x_cur /= outer_number_pressed;
                                y_cur /= outer_number_pressed;
                                joystick.SetAxis(x_cur, deviceId, HID_USAGES.HID_USAGE_RX);
                                joystick.SetAxis(y_cur, deviceId, HID_USAGES.HID_USAGE_RY);
                            }
                        }
                    }
                    else if (button_pressed[9])
                    {
                        for (uint i = 25; i < 29; i++)
                        {
                            if (button_pressed[i])
                            {
                                if (vjoyAcquired) joystick.SetBtn(true, deviceId, i - 8);
                                button_pressed_on_loop[i - 8] = true;
                                button_pressed[i - 8] = true;
                            }
                        }
                    }
                    else if (button_pressed[11])
                    {
                        for (uint i = 25; i < 29; i++)
                        {
                            if (button_pressed[i])
                            {
                                if (vjoyAcquired) joystick.SetBtn(true, deviceId, i - 4);
                                button_pressed_on_loop[i - 4] = true;
                                button_pressed[i - 4] = true;
                            }
                        }
                    }
                    else if (vjoyAcquired)
                    {
                        x_cur /= outer_number_pressed;
                        y_cur /= outer_number_pressed;
                        joystick.SetAxis(x_cur, deviceId, HID_USAGES.HID_USAGE_X);
                        joystick.SetAxis(y_cur, deviceId, HID_USAGES.HID_USAGE_Y);
                    }
                }
                else if (vjoyAcquired)
                {
                    joystick.SetAxis((int)x_mid, deviceId, HID_USAGES.HID_USAGE_X);
                    joystick.SetAxis((int)y_mid, deviceId, HID_USAGES.HID_USAGE_Y);
                    joystick.SetAxis((int)rx_mid, deviceId, HID_USAGES.HID_USAGE_RX);
                    joystick.SetAxis((int)ry_mid, deviceId, HID_USAGES.HID_USAGE_RY);
                }
                for (uint i = 1; i < 29; i++)
                {
                    if (button_pressed[i] && !button_pressed_on_loop[i])
                    {
                        if (i <= 24 && i != 1 && i != 3 && i != 9 && i != 11)
                        {
                            if (vjoyAcquired) joystick.SetBtn(false, deviceId, i);
                        }
                        button_pressed[i] = false;
                    }
                    button_pressed_on_loop[i] = false;
                }
                poll = ResetJoystickAndPoll(1, button_pressed, button_pressed_on_loop, false);
                if (poll != 0) return poll;
            }
        }

        static sbyte publicPoll = 1;

        private static int WaccaCircleKeyboard()
        {
            sbyte poll;
            bool[] button_pressed = Enumerable.Repeat(false, 49).ToArray();
            bool[] button_pressed_on_loop = Enumerable.Repeat(false, 49).ToArray();
            bool[] keydown = Enumerable.Repeat(false, 49).ToArray();
            const sbyte u = -16;
            const sbyte w = 28;
            const sbyte x = 32;
            TransparentOverlay mainWindow = new TransparentOverlay(new string[] { "Ctrl", "Del", "Esc", "F11", "Shift", "Win+D", "Alt", "Tab", "F4", "Enter", "F1", "Win" });
            CancellationTokenSource cts = new CancellationTokenSource();
            CancellationToken token = cts.Token;

            mainWindow.FormClosed += (s, e) => cts.Cancel();

            Task.Run(() =>
            {
                while (!token.IsCancellationRequested)
                {
                    WaccaTable.PrepLight12(lights, true);
                    WaccaTable.PrepLightArrowsOuter(lights);
                    Thread.Sleep(LAG_DELAY);
                    if (controller != null)
                    {
                        controller.GetTouchData();
                        for (int i = 0; i < 4; i++)
                        {
                            for (int j = 0; j < 60; j++)
                            {
                                if (controller.touchData[i, j]) // if the circle is touched
                                {
                                    if (i > 1)
                                    {
                                        for (byte m = 0; m < axes.Length; m++)
                                        {
                                            if (axes[m][4] == axes[j][4])
                                            {
                                                WaccaTable.layer0.SetSegmentColor(2, m, LightColor.White);
                                                WaccaTable.layer0.SetSegmentColor(3, m, LightColor.White);
                                            }
                                        }
                                        for (int k = 4; k < 5; k++)
                                        {
                                            int idx = axes[j][k] + w;
                                            if (!button_pressed[idx])
                                            {
                                                button_pressed[idx] = true;
                                                string script = Path.Combine(ahk, $"arrow{axes[j][k] + u}d.ahk");
                                                if (File.Exists(script))
                                                {
                                                    Process.Start(new ProcessStartInfo { FileName = script, UseShellExecute = true });
                                                    keydown[idx] = true;
                                                }
                                                else
                                                {
                                                    Console.WriteLine("failed to find " + script);
                                                }
                                            }
                                            button_pressed_on_loop[idx] = true;
                                        }
                                    }
                                    else
                                    {
                                        for (byte m = 0; m < axes.Length; m++)
                                        {
                                            if (axes[m][2] == axes[j][2])
                                            {
                                                WaccaTable.layer0.SetSegmentColor(0, m, LightColor.White);
                                                WaccaTable.layer0.SetSegmentColor(1, m, LightColor.White);
                                            }
                                        }
                                        for (int k = 2; k < 3; k++)
                                        {
                                            int idx = axes[j][k] + x;
                                            button_pressed_on_loop[idx] = true;
                                            if (!button_pressed[idx])
                                            {
                                                string script = Path.Combine(ahk, $"key{axes[j][k]}d.ahk");
                                                if (File.Exists(script))
                                                    Process.Start(new ProcessStartInfo { FileName = script, UseShellExecute = true });
                                                else
                                                    Console.WriteLine("failed to find " + script);
                                                button_pressed[idx] = true;
                                                keydown[idx] = true;
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                    for (uint i = 33; i < 49; i++)
                    {
                        if (button_pressed[i] && !button_pressed_on_loop[i])
                        {
                            if (keydown[i])
                            {
                                string script = (i > 44)
                                    ? Path.Combine(ahk, $"arrow{i - 44}u.ahk")
                                    : Path.Combine(ahk, $"key{i - 32}u.ahk");
                                if (File.Exists(script))
                                    Process.Start(new ProcessStartInfo { FileName = script, UseShellExecute = true });
                                else
                                    Console.WriteLine("failed to find " + script);
                                keydown[i] = false;
                            }
                            button_pressed[i] = false;
                        }
                        button_pressed_on_loop[i] = false;
                    }
                    poll = ResetJoystickAndPoll(1, button_pressed, button_pressed_on_loop, false);
                    if (poll != 0)
                    {
                        publicPoll = poll;
                        // Fix: avoid cross-thread WinForms UI call
                        if (mainWindow.IsHandleCreated && !mainWindow.IsDisposed)
                        {
                            mainWindow.BeginInvoke(new Action(() =>
                            {
                                mainWindow.Enabled = false;
                                mainWindow.Close();
                            }));
                        }
                        return;
                    }
                }
            }, token);

            Application.Run(mainWindow);
            cts.Cancel();
            return publicPoll;
        }

        private static double previous_angle = 1000.0;
        private static double angle = 1000.0;
        private static double diff = 0;
        private static System.Windows.Application app;

        private static int WaccaCircleLauncher()
        {
            sbyte poll = 0;
            int total = 0;
            bool[] button_pressed = Enumerable.Repeat(false, 13).ToArray();
            bool[] button_pressed_on_loop = Enumerable.Repeat(false, 13).ToArray();
            while (true)
            {
                Thread.Sleep(LAG_DELAY);
                total += LAG_DELAY;
                poll = ResetJoystickAndPoll(1, button_pressed, button_pressed_on_loop, false);
                if (poll != 0) return poll;

                if (total > 1000)
                {
                    if (app != null)
                    {
                        Console.WriteLine("App is not null! Restarting executable.");
                        string execPath = Process.GetCurrentProcess().MainModule.FileName;
                        Process.Start(execPath);
                        Environment.Exit(0);
                    }

                    SpinWheelApp.MainWindow mainWindow = new SpinWheelApp.MainWindow();
                    CancellationTokenSource cts = new CancellationTokenSource();
                    CancellationToken token = cts.Token;

                    Task.Run(() =>
                    {
                        int localTotal = 0;
                        previous_angle = 1000.0;

                        while (!token.IsCancellationRequested)
                        {
                            WaccaTable.PrepLight32(lights);
                            Thread.Sleep(LAG_DELAY);
                            localTotal += LAG_DELAY;

                            if (controller != null)
                            {
                                controller.GetTouchData();
                                bool wheelOpen = false;
                                bool wheelOpenQueried = false;

                                for (byte i = 0; i < 4; i++)
                                {
                                    for (byte j = 0; j < 60; j++) // each panel starting at top
                                    {
                                        if (controller.touchData[i, j]) // if the circle is touched
                                        {
                                            if (i > 1)
                                            {
                                                if (localTotal > 300)
                                                {
                                                    previous_angle = angle;
                                                    localTotal = 0;
                                                }
                                                // Full right is 0, full left is ±pi
                                                angle = Math.Atan2(axes[j][1] - y_mid, axes[j][0] - x_mid);
                                                if (previous_angle > 100.0)
                                                {
                                                    previous_angle = angle;
                                                }
                                                else
                                                {
                                                    // Fix: normalize angle difference across -pi/+pi seam
                                                    diff = angle - previous_angle;
                                                    while (diff > Math.PI) diff -= 2.0 * Math.PI;
                                                    while (diff < -Math.PI) diff += 2.0 * Math.PI;

                                                    if (Math.Abs(diff) > (Math.PI / 8.0) && Math.Abs(diff) < (Math.PI * 2.0 / 3.0))
                                                    {
                                                        if (!wheelOpenQueried)
                                                        {
                                                            wheelOpen = mainWindow.Dispatcher.Invoke(() => mainWindow.WheelIsOpen());
                                                            wheelOpenQueried = true;
                                                        }
                                                        if (wheelOpen)
                                                        {
                                                            int d = (diff > 0) ? -1 : 1;
                                                            mainWindow.Dispatcher.Invoke(() => mainWindow.WheelStep(d));
                                                        }
                                                        else if (diff > 0)
                                                        {
                                                            mainWindow.Dispatcher.Invoke(() => mainWindow.RotateLeft());
                                                            Console.WriteLine("Rotate left");
                                                        }
                                                        else
                                                        {
                                                            mainWindow.Dispatcher.Invoke(() => mainWindow.RotateRight());
                                                            Console.WriteLine("Rotate right");
                                                        }
                                                        previous_angle = angle;
                                                    }
                                                }
                                            }
                                            else
                                            {
                                                int btn = axes[j][2];
                                                button_pressed_on_loop[btn] = true;
                                                if (!button_pressed[btn]) button_pressed[btn] = true;
                                                for (byte m = 0; m < axes.Length; m++)
                                                {
                                                    if (axes[m][2] == btn)
                                                    {
                                                        WaccaTable.layer0.SetSegmentColor(0, m, LightColor.White);
                                                        WaccaTable.layer0.SetSegmentColor(1, m, LightColor.White);
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }

                            for (uint i = 1; i < 13; i++)
                            {
                                if (button_pressed[i] && !button_pressed_on_loop[i])
                                {
                                    button_pressed[i] = false;
                                    if (i == 7)
                                    {
                                        mainWindow.Dispatcher.Invoke(() =>
                                        {
                                            if (mainWindow.WheelIsOpen()) mainWindow.WheelStep(-1);
                                            else { mainWindow.RotateLeft(); Console.WriteLine("Rotate left"); }
                                        });
                                    }
                                    else if (i == 6)
                                    {
                                        bool closed = mainWindow.Dispatcher.Invoke(() =>
                                        {
                                            if (mainWindow.WheelIsOpen())
                                            {
                                                mainWindow.WheelConfirm();
                                                return false;
                                            }
                                            mainWindow.Launch();
                                            Console.WriteLine("Launch!!");
                                            mainWindow.CloseTheApp();
                                            return true;
                                        });
                                        if (closed)
                                        {
                                            cts.Cancel();
                                            return;
                                        }
                                    }
                                    else if (i == 5)
                                    {
                                        mainWindow.Dispatcher.Invoke(() =>
                                        {
                                            if (mainWindow.WheelIsOpen()) mainWindow.WheelStep(1);
                                            else { mainWindow.RotateRight(); Console.WriteLine("Rotate right"); }
                                        });
                                    }
                                    else if (i == 12) mainWindow.Dispatcher.Invoke(() => mainWindow.OpenWheel(1));
                                    else if (i == 3) mainWindow.Dispatcher.Invoke(() => mainWindow.OpenWheel(2));
                                    else if (i == 9) mainWindow.Dispatcher.Invoke(() => mainWindow.OpenWheel(3));
                                    else if (i == 1) mainWindow.Dispatcher.Invoke(() => mainWindow.OpenWheel(4));
                                    else if (i == 4) mainWindow.Dispatcher.Invoke(() => mainWindow.OpenWheel(0));
                                }
                                button_pressed_on_loop[i] = false;
                            }

                            poll = ResetJoystickAndPoll(1, button_pressed, button_pressed_on_loop, false);
                            if (poll != 0)
                            {
                                mainWindow.Dispatcher.Invoke(() => mainWindow.CloseTheApp());
                                cts.Cancel();
                                return;
                            }
                        }
                    }, token);

                    app = SpinWheelApp.WaccaCircleLauncher.Main(mainWindow, app);
                    cts.Cancel();
                    if (poll != 0) return poll;

                    if (SpinWheelApp.MainWindow.wheelAppNumber != null &&
                        SpinWheelApp.MainWindow.current >= 0 &&
                        SpinWheelApp.MainWindow.current < SpinWheelApp.MainWindow.wheelAppNumber.Count)
                    {
                        return SpinWheelApp.MainWindow.wheelAppNumber[SpinWheelApp.MainWindow.current];
                    }
                    return 0;
                }
            }
        }

        // Import SendInput from user32.dll
        [DllImport("user32.dll", SetLastError = true)]
        public static extern uint SendInput(uint nInputs, ref INPUT pInputs, int cbSize);

        public const int INPUT_MOUSE = 0;
        public const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
        public const uint MOUSEEVENTF_LEFTUP = 0x0004;
        public const uint MOUSEEVENTF_MOVE = 0x0001;
        public const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
        public const uint MOUSEEVENTF_RIGHTUP = 0x0010;
        public const uint MOUSEEVENTF_MIDDLEDOWN = 0x0020;
        public const uint MOUSEEVENTF_MIDDLEUP = 0x0040;

        /* =====================================================================
         * ATTENTION — FIN DE FICHIER TRONQUÉE LORS DE L'ENVOI
         * Le fichier WaccaCircle.cs fourni s'arrêtait exactement à l'attribut
         * [StructLayout(LayoutKind.Sequential)] ci-dessus.
         * Recolle ici la fin de ton WaccaCircle.cs original :
         *   - struct INPUT / MOUSEINPUT
         *   - méthode WaccaCircleMouse()
         *   - classe TransparentOverlay
         * ===================================================================== */
        [StructLayout(LayoutKind.Sequential)]
        public struct INPUT
        {
            public int type;
            // À compléter avec la fin originale de WaccaCircle.cs
        }
    }
}
