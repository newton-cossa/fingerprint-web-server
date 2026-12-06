using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using SuperSocket.SocketBase;

namespace BioWebServer
{
    /// <summary>
    /// Status window layout built in code (the designer file keeps the original controls):
    /// status lights for the reader and both ports, buttons to open the web app / restart / hide,
    /// a tray menu with the same actions, a language menu, and the timestamped log.
    /// </summary>
    public partial class Form1
    {
        private static readonly Color Green = Color.FromArgb(0x4C, 0xAF, 0x50);
        private static readonly Color Amber = Color.FromArgb(0xE0, 0xA8, 0x00);
        private static readonly Color Red = Color.FromArgb(0xD3, 0x2F, 0x2F);

        private Label mReaderDot, mReaderCaption, mReaderValue;
        private Label mWsDot, mWsCaption, mWsValue;
        private Label mWssDot, mWssCaption, mWssValue;
        private Button mBtnWebApp, mBtnRestart, mBtnHide;
        private ToolStripMenuItem mLanguageMenu, mLangPt, mLangEn;
        private ToolStripMenuItem mTrayShow, mTrayWebApp, mTrayRestart, mTrayExit;
        private Timer mStatusTimer;
        private bool mReaderPresent;
        private bool mHideTipShown;

        private void BuildUi()
        {
            SuspendLayout();
            AutoScaleMode = AutoScaleMode.None; // positions below are absolute
            Font = new Font("Segoe UI", 9F);
            ClientSize = new Size(440, 540);

            // The designer also sets the same image as BackgroundImage (tiled at 128 px): with the
            // smaller zoomed Image on top the two overlapped into a cropped, doubled fingerprint.
            pictureBox1.BackgroundImage = null;
            pictureBox1.SizeMode = PictureBoxSizeMode.Zoom;
            pictureBox1.Location = new Point(12, 36);
            pictureBox1.Size = new Size(96, 96);

            int x = 124, y = 40;
            MakeStatusRow(x, y, out mReaderDot, out mReaderCaption, out mReaderValue);
            MakeStatusRow(x, y + 30, out mWsDot, out mWsCaption, out mWsValue);
            MakeStatusRow(x, y + 60, out mWssDot, out mWssCaption, out mWssValue);

            mBtnWebApp = MakeButton(12, 146, 170, OpenWebApp);
            mBtnRestart = MakeButton(190, 146, 116, RestartApp);
            mBtnHide = MakeButton(314, 146, 114, HideToTray);
            if (String.IsNullOrEmpty(Branding.WebAppUrl))
            {
                // no web app configured: only Restart / Hide, sharing the row
                mBtnWebApp.Visible = false;
                mBtnRestart.SetBounds(12, 146, 204, 32);
                mBtnHide.SetBounds(224, 146, 204, 32);
            }

            textBox1.Location = new Point(12, 190);
            textBox1.Size = new Size(416, 318);
            textBox1.Font = new Font("Consolas", 8.5F);
            textBox1.ScrollBars = ScrollBars.Vertical;
            textBox1.WordWrap = true;
            textBox1.BackColor = Color.White;

            label1.Location = new Point(12, 514);
            label1.Size = new Size(416, 20);
            label1.ForeColor = Color.DimGray;

            // Language menu
            mLangPt = new ToolStripMenuItem("Português", null, (s, e) => ChangeLanguage("pt"));
            mLangEn = new ToolStripMenuItem("English", null, (s, e) => ChangeLanguage("en"));
            mLanguageMenu = new ToolStripMenuItem("", null, mLangPt, mLangEn);
            menuStrip1.Items.Add(mLanguageMenu);

            // Tray menu (right-click); left-click still shows / hides the window
            mTrayShow = new ToolStripMenuItem("", null, (s, e) => { Show(); Activate(); });
            mTrayWebApp = new ToolStripMenuItem("", null, OpenWebApp) { Visible = !String.IsNullOrEmpty(Branding.WebAppUrl) };
            mTrayRestart = new ToolStripMenuItem("", null, RestartApp);
            mTrayExit = new ToolStripMenuItem("", null, ExitApp);
            var tray = new ContextMenuStrip(components);
            tray.Items.AddRange(new ToolStripItem[] { mTrayShow, mTrayWebApp, new ToolStripSeparator(), mTrayRestart, mTrayExit });
            notifyIcon1.ContextMenuStrip = tray;

            mStatusTimer = new Timer(components) { Interval = 1000 };
            mStatusTimer.Tick += (s, e) => RefreshStatus();
            mStatusTimer.Start();

            ResumeLayout(false);
            ApplyLanguage();
        }

        private void MakeStatusRow(int x, int y, out Label dot, out Label caption, out Label value)
        {
            dot = new Label { Location = new Point(x, y - 4), Size = new Size(22, 24), Text = "●", Font = new Font("Segoe UI", 13F), ForeColor = Color.Gray };
            caption = new Label { Location = new Point(x + 24, y), Size = new Size(118, 20) };
            value = new Label { Location = new Point(x + 142, y), Size = new Size(170, 20), Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
            Controls.AddRange(new Control[] { dot, caption, value });
        }

        private Button MakeButton(int x, int y, int width, EventHandler click)
        {
            var b = new Button { Location = new Point(x, y), Size = new Size(width, 32), UseVisualStyleBackColor = true };
            b.Click += click;
            Controls.Add(b);
            return b;
        }

        private void ApplyLanguage()
        {
            fileToolStripMenuItem.Text = L.T("MenuFile");
            autoRunToolStripMenuItem.Text = L.T("MenuAutoRun");
            exitToolStripMenuItem.Text = L.T("MenuExit");
            deviceToolStripMenuItem.Text = L.T("MenuDevice");
            reopenDeviceToolStripMenuItem.Text = L.T("MenuReopenDevice");
            closeDeviceToolStripMenuItem.Text = L.T("MenuCloseDevice");
            deviceImageConfigToolStripMenuItem.Text = L.T("MenuImageConfig");
            mLanguageMenu.Text = L.T("MenuLanguage");
            mLangPt.Checked = L.Lang == "pt";
            mLangEn.Checked = L.Lang == "en";

            mReaderCaption.Text = L.T("StatusReader");
            mWsCaption.Text = L.T("StatusWs", WebSocketPort);
            mWssCaption.Text = L.T("StatusWss", SecureWebSocketPort);

            mBtnWebApp.Text = L.T("BtnWebApp");
            mBtnRestart.Text = L.T("BtnRestart");
            mBtnHide.Text = L.T("BtnHide");
            mTrayShow.Text = L.T("TrayShow");
            mTrayWebApp.Text = L.T("BtnWebApp");
            mTrayRestart.Text = L.T("BtnRestart");
            mTrayExit.Text = L.T("BtnExit");

            RefreshStatus();
        }

        private void ChangeLanguage(string lang)
        {
            if (lang == L.Lang)
                return;
            L.Set(lang);
            ApplyLanguage();
            AppendStatus(L.T("LogLanguage"));
        }

        /// <summary>Updates the status lights and the tray tooltip (every second).</summary>
        private void RefreshStatus()
        {
            string reader;
            if (IsOpen)
                reader = SetLight(mReaderDot, mReaderValue, Green, L.T("ReaderReady"));
            else if (mReaderPresent)
                reader = SetLight(mReaderDot, mReaderValue, Amber, L.T("ReaderNotOpen"));
            else
                reader = SetLight(mReaderDot, mReaderValue, Red, L.T("ReaderAbsent"));

            bool wsOpen = mWebSocketServer != null && mWebSocketServer.State == ServerState.Running;
            bool wssOpen = wsOpen && mTlsForwarder != null;
            SetLight(mWsDot, mWsValue, wsOpen ? Green : Red, L.T(wsOpen ? "PortOpen" : "PortClosed"));
            SetLight(mWssDot, mWssValue, wssOpen ? Green : Red, L.T(wssOpen ? "PortOpen" : "PortClosed"));

            string tip = Branding.Product + "\n" + L.T("TipReader", reader) +
                         "\nws " + (wsOpen ? "✓" : "✗") + "  wss " + (wssOpen ? "✓" : "✗");
            notifyIcon1.Text = tip.Length > 63 ? tip.Substring(0, 63) : tip; // NotifyIcon limit
        }

        private static string SetLight(Label dot, Label value, Color color, string text)
        {
            dot.ForeColor = color;
            value.ForeColor = color;
            value.Text = text;
            return text;
        }

        private void OpenWebApp(object sender, EventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo(Branding.WebAppUrl) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                AppendStatus(L.T("LogWebAppFail", Branding.WebAppUrl, ex.Message));
            }
        }

        private void RestartApp(object sender, EventArgs e)
        {
            AppendStatus(L.T("LogRestarting"));
            // The new instance waits (/restart) until this one has exited and released ports and reader.
            // UseShellExecute = true: CreateProcess with UseShellExecute = false lets the child inherit this
            // process's socket handles, so the old listeners would stay open (unanswered) in the new
            // instance and it could not bind the ports ("port in use").
            Process.Start(new ProcessStartInfo(Application.ExecutablePath, "/restart") { UseShellExecute = true });
            isclose = true;
            Close();
        }

        /// <summary>
        /// Hides the window; the server keeps running in the tray with the reader and ports open
        /// (Hide button and the window's close box). Exiting is in the tray menu and File menu.
        /// </summary>
        private void HideToTray(object sender, EventArgs e)
        {
            Hide();
            if (!mHideTipShown)
            {
                // once per session, so it is clear the server did not stop and where Exit went
                mHideTipShown = true;
                notifyIcon1.ShowBalloonTip(5000, Branding.Product, L.T("TipHidden"), ToolTipIcon.Info);
            }
        }

        private void ExitApp(object sender, EventArgs e)
        {
            if (!Visible)
                Show();
            if (MessageBox.Show(this, L.T("ConfirmExit"), Branding.Product,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;
            isclose = true;
            Close();
        }
    }
}
