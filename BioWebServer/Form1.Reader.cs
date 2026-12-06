using System;
using System.Configuration;
using System.Windows.Forms;

namespace BioWebServer
{
    /// <summary>
    /// Keeps the reader usable after idle periods, sleep and USB resets, without unplugging it:
    /// reopens it after any USB change and after resume, before a capture when it is closed or has
    /// been idle for a while, and when the SDK stops answering during an operation (watchdog, which
    /// then sends the client a timeout). All of it runs on the UI thread, like the SDK's messages.
    /// </summary>
    public partial class Form1
    {
        private const int WM_POWERBROADCAST = 0x0218;
        private const int PBT_APMRESUMESUSPEND = 0x0007;
        private const int PBT_APMRESUMEAUTOMATIC = 0x0012;

        /// <summary>Seconds without any SDK message during an enrol/capture before the watchdog acts (appSettings ReaderWatchdogSeconds, 0 = off).</summary>
        private readonly int mWatchdogSeconds = ReadSetting("ReaderWatchdogSeconds", 15);
        /// <summary>Minutes without an operation after which the reader is reopened before the next one (appSettings ReaderIdleReopenMinutes, 0 = off).</summary>
        private readonly int mIdleReopenMinutes = ReadSetting("ReaderIdleReopenMinutes", 10);

        private bool mBusy;                  // an enrol/capture is waiting for the SDK's result
        private DateTime mLastSdkActivity;   // last SDK message (or start) of the running operation
        private DateTime mLastOperation;     // last enrol/capture or (re)open
        private string mPendingReopen;       // log key of a reopen deferred until the operation ends
        private Timer mWatchdogTimer;
        private bool mResumePending;         // timer3 runs because the PC woke up (for the log)
        private DateTime mLastReopen;        // end of the last ReOpenDevice

        private bool JustReopened()
        {
            return (DateTime.Now - mLastReopen).TotalSeconds < 2;
        }

        private static int ReadSetting(string key, int fallback)
        {
            int value;
            try
            {
                if (Int32.TryParse(ConfigurationManager.AppSettings[key], out value) && value >= 0)
                    return value;
            }
            catch (ConfigurationErrorsException)
            {
            }
            return fallback;
        }

        private void StartReaderWatchdog()
        {
            mLastOperation = DateTime.Now;
            mWatchdogTimer = new Timer(components) { Interval = 1000 };
            mWatchdogTimer.Tick += (s, e) => CheckWatchdog();
            mWatchdogTimer.Start();
        }

        /// <summary>enrol / capture from a client (UI thread): make sure the reader is open first.</summary>
        private void StartOperation(bool enrol)
        {
            if (!IsOpen)
            {
                ReOpenDevice("LogReopenClosed");
            }
            else if (!mBusy && mIdleReopenMinutes > 0 &&
                     (DateTime.Now - mLastOperation).TotalMinutes >= mIdleReopenMinutes)
            {
                ReOpenDevice("LogReopenIdle", mIdleReopenMinutes);
            }

            if (!IsOpen)
            {
                // reader still not usable: say so at once instead of leaving the page waiting
                SendNetMessage(fpengine.FPM_DEVICE, 0, null, null, null);
                return;
            }

            mBusy = true;
            mLastSdkActivity = DateTime.Now;
            mLastOperation = DateTime.Now;
            if (enrol)
                fpengine.EnrolFpChar();
            else
                fpengine.GenFpChar();
        }

        /// <summary>Called for every SDK message (timer1): the operation is alive, or finished.</summary>
        private void OnSdkMessage(int workmsg)
        {
            mLastSdkActivity = DateTime.Now;
            mLastOperation = DateTime.Now;
            switch (workmsg)
            {
                case fpengine.FPM_DEVICE:
                case fpengine.FPM_ENROLL:
                case fpengine.FPM_GENCHAR:
                case fpengine.FPM_TIMEOUT:
                    EndOperation();
                    break;
            }
        }

        private void EndOperation()
        {
            mBusy = false;
            if (mPendingReopen != null)
            {
                string reason = mPendingReopen;
                mPendingReopen = null;
                ReOpenDevice(reason);
            }
        }

        private void CheckWatchdog()
        {
            if (!mBusy || mWatchdogSeconds <= 0 ||
                (DateTime.Now - mLastSdkActivity).TotalSeconds < mWatchdogSeconds)
                return;

            // The SDK went silent (typically an invalid handle after a USB reset or sleep):
            // reopen the reader and tell the client, which may retry.
            mBusy = false;
            mPendingReopen = null;
            ReOpenDevice("LogReopenWatchdog", mWatchdogSeconds);
            SendNetMessage(fpengine.FPM_TIMEOUT, 0, null, null, null);
        }

        /// <summary>
        /// Automatic reopen after a USB change or resume (timer3). Waits for a running operation to
        /// end (or for the watchdog) instead of closing the reader under it.
        /// </summary>
        private void ReopenWhenIdle(string reasonKey)
        {
            if (mBusy)
                mPendingReopen = reasonKey;
            else
                ReOpenDevice(reasonKey);
        }

        /// <summary>Handles WM_POWERBROADCAST; true if it was a resume (the reader is then checked again).</summary>
        private bool OnPowerBroadcast(ref Message m)
        {
            if (m.Msg != WM_POWERBROADCAST)
                return false;
            int ev = m.WParam.ToInt32();
            if (ev == PBT_APMRESUMESUSPEND || ev == PBT_APMRESUMEAUTOMATIC)
            {
                mResumePending = true;
                // the reader may take a moment to reappear; timer3 (2 s) checks and reopens it
                timer3.Stop();
                timer3.Start();
            }
            return true;
        }
    }
}
